using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Models.Monsters;
using Skua.Core.Models.Skills;
using Skua.Flash.Ruffle;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
public static class ScheduledLoginRunner
{
private const string TargetMapName = "battleontown";
private static readonly TimeSpan HardSafetyTimeout = TimeSpan.FromMinutes(4);
private static readonly SemaphoreSlim RunGate = new(1, 1);
private static readonly object StateLock = new();
private static string? _pendingRunId;
private static string? _attachedRunId;
private static CancellationTokenSource? _activeCts;
public static bool IsScheduledLaunch { get; private set; }
public static bool HasPendingRun => Volatile.Read(ref _pendingRunId) is not null;
public static bool IsRunning { get; private set; }
public static string CurrentStatus { get; private set; } = string.Empty;
public static event Action? StateChanged;
public static void PrepareScheduledRun(string runId)
{
lock (StateLock)
{
_pendingRunId = runId;
IsScheduledLaunch = true;
}
}
public static bool HasAttachedRun(string runId)
{
lock (StateLock)
return string.Equals(_attachedRunId, runId, StringComparison.Ordinal);
}
public static void ClearPendingRun(string runId)
{
lock (StateLock)
{
if (string.Equals(_pendingRunId, runId, StringComparison.Ordinal))
_pendingRunId = null;
if (!IsRunning && _attachedRunId is null)
IsScheduledLaunch = false;
}
}
public static void HandleIntent(Intent? intent, bool fromColdStart)
{
if (intent is null || !intent.GetBooleanExtra(ScheduledLoginService.ExtraScheduledLogin, false))
return;
string? runId = intent.GetStringExtra(ScheduledLoginService.ExtraScheduledRunId);
lock (StateLock)
{
if (string.IsNullOrWhiteSpace(runId))
runId = _pendingRunId ?? Guid.NewGuid().ToString("N");
_pendingRunId = runId;
if (fromColdStart || BotControl.InBackground)
IsScheduledLaunch = true;
}
if (Ioc.Default.GetService<RuffleFlashUtil>() is not null)
StartPendingIfAny();
}
public static void StartPendingIfAny()
{
string? runId;
bool autoExit;
lock (StateLock)
{
runId = _pendingRunId;
if (string.IsNullOrWhiteSpace(runId))
return;
if (string.Equals(_attachedRunId, runId, StringComparison.Ordinal))
return;
_attachedRunId = runId;
_pendingRunId = null;
autoExit = IsScheduledLaunch;
}
_ = Task.Run(() => ExecuteAsync(runId, manual: false, autoExit: autoExit));
}
public static bool StartManualTest()
{
if (IsRunning)
return false;
string runId = Guid.NewGuid().ToString("N");
lock (StateLock)
{
_attachedRunId = runId;
IsScheduledLaunch = false;
}
_ = Task.Run(() => ExecuteAsync(runId, manual: true, autoExit: false));
return true;
}
public static void CancelCurrent(string reason = "Cancelled")
{
lock (StateLock)
{
try
{
_activeCts?.Cancel();
}
catch { }
}
SetStatus(reason);
}
public static string? InUseReason(Context context)
{
bool open = MainActivity.Current is not null;
if (open && !BotControl.InBackground)
return "MVS is open on screen";
return BusyReason(context) ?? (open && Army.ReadStatus(1)?.LoggedIn == true ? "a character is already logged in" : null);
}
private static string? BusyReason(Context context)
{
try
{
if (Ioc.Default.GetService<IScriptManager>()?.ScriptRunning == true)
return "a script is running";
if (Ioc.Default.GetService<IScriptAuto>()?.IsRunning == true)
return "Auto Attack is running";
}
catch (InvalidOperationException ex)
{
Trace.WriteLine($"[ScheduledLogin] services not ready: {ex.Message}");
}
return Army.RunningClients(context).Keys.Any(slot => slot > 1) ? "army clients are running" : null;
}
private static void SetStatus(string text)
{
CurrentStatus = text;
Trace.WriteLine($"[ScheduledLogin] {text}");
try
{
ScheduledLoginService.UpdateStatus(global::Android.App.Application.Context, text);
StateChanged?.Invoke();
}
catch { }
}
private static async Task ExecuteAsync(string runId, bool manual, bool autoExit)
{
if (!await RunGate.WaitAsync(0).ConfigureAwait(false))
{
Trace.WriteLine("[ScheduledLogin] run already in progress; ignoring duplicate trigger");
return;
}
Context context = global::Android.App.Application.Context;
using CancellationTokenSource safetyCts = new(HardSafetyTimeout);
lock (StateLock)
_activeCts = safetyCts;
IsRunning = true;
StateChanged?.Invoke();
bool succeeded = false;
string finalStatus = "Scheduled login failed";
IScriptInterface? bot = null;
object killRecipient = new();
bool killRegistered = false;
try
{
CancellationToken ct = safetyCts.Token;
if (manual)
ScheduledLoginService.StartManual(context, "Starting scheduled login test...");
SetStatus("Loading game services...");
RuffleFlashUtil? flash = await WaitForServiceAsync<RuffleFlashUtil>(ct).ConfigureAwait(false);
bot = await WaitForServiceAsync<IScriptInterface>(ct).ConfigureAwait(false);
if (flash is null || bot is null)
{
finalStatus = "Failed: Game services did not initialize in time";
return;
}
if (!manual)
{
if (BusyReason(context) is { } busy)
{
finalStatus = $"Skipped: {busy}";
autoExit = false;
return;
}
}
ScheduledLoginConfig config = ScheduledLoginStore.Load(context);
ScheduledLoginScheduler.PreflightResult preflight = ScheduledLoginScheduler.PreflightCheck(
context, config, ignoreEnvironmentConstraints: manual);
if (!preflight.Ok || preflight.Account is null)
{
finalStatus = preflight.Reason;
return;
}
SavedAccount account = preflight.Account;
string server = preflight.Server;
Diagnostics.AppLog.RememberLogin(account.Username, account.Password);
SetStatus("Waiting for game engine (Ruffle)...");
if (!await WaitForGameReadyAsync(flash, bot, ct).ConfigureAwait(false))
{
finalStatus = "Failed: Game engine did not become ready in time";
return;
}
if (!manual && bot.Player.LoggedIn && bot.Player.Playing && !string.IsNullOrWhiteSpace(bot.Player.Username))
{
finalStatus = "Skipped: a character is already logged in";
autoExit = false;
return;
}
if (bot.Player.LoggedIn
&& !string.IsNullOrWhiteSpace(bot.Player.Username)
&& !bot.Player.Username.Equals(account.Username, StringComparison.OrdinalIgnoreCase))
{
SetStatus($"Logging out current character to switch to {account.Username}...");
bot.Servers.IsIntentionalLogout = true;
bot.Servers.Logout();
await WaitUntilAsync(() => !bot.Player.LoggedIn, TimeSpan.FromSeconds(12), ct).ConfigureAwait(false);
}
if (!bot.Player.LoggedIn)
{
SetStatus($"Logging in as {account.Username} ({server})...");
bot.Servers.SetLoginInfo(account.Username, account.Password);
bot.Servers.IsIntentionalLogout = false;
bool reloginOk = await bot.Servers.EnsureRelogin(server, ct).ConfigureAwait(false);
if (!reloginOk && bot.Servers.LastLoginError is { } refused)
{
finalStatus = $"Failed: AQW refused login ({refused})";
return;
}
bool loggedIn = await WaitUntilAsync(
() => bot.Player.LoggedIn && bot.Player.Playing && bot.Flash.IsWorldLoaded,
TimeSpan.FromSeconds(45),
ct).ConfigureAwait(false);
if (!loggedIn)
{
finalStatus = bot.Servers.LastLoginError is { } err
? $"Failed: AQW refused login ({err})"
: $"Failed: Timed out logging into {server}";
return;
}
}
else
{
await WaitUntilAsync(() => bot.Player.Playing && bot.Flash.IsWorldLoaded, TimeSpan.FromSeconds(25), ct).ConfigureAwait(false);
}
await Task.Delay(1500, ct).ConfigureAwait(false);
int roomNumber = ScheduledLoginStore.NormalizeRoomNumber(config.RoomNumber);
string targetMap = $"{TargetMapName}-{roomNumber}";
SetStatus($"Joining {targetMap}...");
if (!await JoinTargetMapAsync(bot, targetMap, roomNumber, ct).ConfigureAwait(false))
{
finalStatus = $"Failed: Could not join {targetMap}";
return;
}
SetStatus("Locating Frogzard...");
Monster? target = await WaitForTargetFrogzardAsync(bot, TimeSpan.FromSeconds(15), ct).ConfigureAwait(false);
if (target is null)
{
finalStatus = $"Failed: No Frogzard found in {targetMap}";
return;
}
SetStatus($"Found {target.Name} ({Math.Max(target.MaxHP, target.HP)} HP) in {target.Cell}. Moving & engaging...");
int killedMapId = -1;
int killsBefore = bot.Stats.Kills;
StrongReferenceMessenger.Default.Register<object, MonsterKilledMessage, int>(
killRecipient,
(int)MessageChannels.GameEvents,
(_, msg) => Volatile.Write(ref killedMapId, msg.MapID));
killRegistered = true;
StartCombatSkills(bot);
bool killed = await KillTargetFrogzardAsync(
bot,
target,
killsBefore,
() => Volatile.Read(ref killedMapId),
() => Volatile.Write(ref killedMapId, -1),
ct).ConfigureAwait(false);
if (!killed)
{
finalStatus = "Failed: Could not confirm Frogzard kill before timeout";
return;
}
succeeded = true;
finalStatus = $"Success: Killed {target.Name} in {targetMap} on {server}";
SetStatus(finalStatus);
}
catch (OperationCanceledException)
{
finalStatus = safetyCts.IsCancellationRequested
? "Timed out after 4 minutes"
: "Cancelled";
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] run error: {ex}");
finalStatus = $"Failed: {ex.Message}";
}
finally
{
try
{
if (killRegistered)
StrongReferenceMessenger.Default.Unregister<MonsterKilledMessage, int>(killRecipient, (int)MessageChannels.GameEvents);
}
catch { }
try
{
if (bot is not null)
{
bot.Skills.Stop();
bot.Combat.CancelAutoAttack();
bot.Combat.CancelTarget();
}
}
catch { }
ScheduledLoginStore.RecordRunResult(finalStatus, context);
ScheduledLoginScheduler.EnsureArmed(context);
ScheduledLoginService.NotifyResult(
context,
succeeded ? "MVS Scheduled Login Complete" : "MVS Scheduled Login",
finalStatus);
ScheduledLoginService.Stop(context);
lock (StateLock)
{
_activeCts = null;
_attachedRunId = null;
if (!autoExit)
IsScheduledLaunch = false;
}
IsRunning = false;
CurrentStatus = finalStatus;
StateChanged?.Invoke();
RunGate.Release();
if (autoExit)
AppShutdown.ExitCleanly(preserveScheduledLogin: true);
}
}
private static async Task<T?> WaitForServiceAsync<T>(CancellationToken ct) where T : class
{
for (int i = 0; i < 120 && !ct.IsCancellationRequested; i++)
{
if (Ioc.Default.GetService<T>() is { } svc)
return svc;
await Task.Delay(250, ct).ConfigureAwait(false);
}
return Ioc.Default.GetService<T>();
}
private static async Task<bool> WaitForGameReadyAsync(RuffleFlashUtil flash, IScriptInterface bot, CancellationToken ct)
{
int loadedFlag = 0;
void OnCall(string fn, object[] _)
{
if (fn == "loaded")
Volatile.Write(ref loadedFlag, 1);
}
flash.FlashCall += OnCall;
try
{
DateTime deadline = DateTime.UtcNow.AddSeconds(75);
while (!ct.IsCancellationRequested && DateTime.UtcNow < deadline)
{
if (flash.Host.Control.IsConnected)
{
try
{
if (Volatile.Read(ref loadedFlag) == 1 || bot.Player.LoggedIn || !bot.Flash.IsNull("mcLogin"))
return true;
}
catch { }
}
await Task.Delay(300, ct).ConfigureAwait(false);
}
return flash.Host.Control.IsConnected;
}
finally
{
flash.FlashCall -= OnCall;
}
}
private static async Task<bool> JoinTargetMapAsync(IScriptInterface bot, string targetMap, int targetRoomNumber, CancellationToken ct)
{
string roomText = targetRoomNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
bool IsInTargetRoom(IScriptInterface b)
{
try
{
return b.Map.Name.Equals(TargetMapName, StringComparison.OrdinalIgnoreCase)
&& b.Map.Loaded
&& (b.Map.RoomNumber == targetRoomNumber
|| b.Map.FullName.Contains(roomText, StringComparison.OrdinalIgnoreCase));
}
catch
{
return false;
}
}
for (int attempt = 1; attempt <= 3 && !ct.IsCancellationRequested; attempt++)
{
if (IsInTargetRoom(bot))
return true;
if (bot.Map.Name.Equals(TargetMapName, StringComparison.OrdinalIgnoreCase))
{
bot.Map.JoinPacket(targetMap);
if (await WaitUntilAsync(() => IsInTargetRoom(bot), TimeSpan.FromSeconds(12), ct).ConfigureAwait(false))
return true;
bot.Map.Join("battleon", ignoreCheck: true);
await WaitUntilAsync(() => bot.Map.Name.Equals("battleon", StringComparison.OrdinalIgnoreCase) && bot.Map.Loaded, TimeSpan.FromSeconds(10), ct).ConfigureAwait(false);
}
await Task.Run(() => bot.Map.Join(targetMap, ignoreCheck: true), ct).ConfigureAwait(false);
if (await WaitUntilAsync(() => IsInTargetRoom(bot), TimeSpan.FromSeconds(15), ct).ConfigureAwait(false))
{
await Task.Delay(800, ct).ConfigureAwait(false);
return true;
}
}
return IsInTargetRoom(bot);
}
private static bool IsLowHpFrogzard(Monster m)
=> (m.MaxHP > 0 && m.MaxHP < 500) || (m.HP > 0 && m.HP < 500);
private static bool MatchesTargetFrogzard(Monster m)
{
if (string.IsNullOrWhiteSpace(m.Name))
return false;
if (!m.Name.Contains("Frogzard", StringComparison.OrdinalIgnoreCase))
return false;
int effectiveHp = m.MaxHP > 0 ? m.MaxHP : m.HP;
return effectiveHp <= 0 || effectiveHp <= 2500;
}
private static Monster? PickTargetFrogzard(IScriptInterface bot)
{
try
{
List<Monster> candidates = bot.Monsters.MapMonsters.Where(MatchesTargetFrogzard).ToList();
if (candidates.Count == 0)
return null;
return candidates
.OrderByDescending(m => IsLowHpFrogzard(m) && m.Alive)
.ThenByDescending(IsLowHpFrogzard)
.ThenByDescending(m => m.Alive)
.ThenBy(m => m.MaxHP > 0 ? m.MaxHP : int.MaxValue)
.First();
}
catch
{
return null;
}
}
private static async Task<Monster?> WaitForTargetFrogzardAsync(IScriptInterface bot, TimeSpan timeout, CancellationToken ct)
{
DateTime deadline = DateTime.UtcNow + timeout;
while (!ct.IsCancellationRequested && DateTime.UtcNow < deadline)
{
if (PickTargetFrogzard(bot) is { } found)
return found;
await Task.Delay(350, ct).ConfigureAwait(false);
}
return PickTargetFrogzard(bot);
}
private static void StartCombatSkills(IScriptInterface bot)
{
try
{
string? equippedClass = bot.Player.CurrentClass?.Name;
if (!string.IsNullOrWhiteSpace(equippedClass))
bot.Skills.LoadAdvanced(equippedClass, autoEquip: false, ClassUseMode.Base);
else
bot.Skills.UseBaseProvider();
bot.Skills.Start();
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] StartCombatSkills fallback: {ex.Message}");
try
{
bot.Skills.UseBaseProvider();
bot.Skills.Start();
}
catch { }
}
}
private static async Task<bool> KillTargetFrogzardAsync(
IScriptInterface bot,
Monster initialTarget,
int killsBefore,
Func<int> readKilledMapId,
Action resetKilledMapId,
CancellationToken ct)
{
Monster target = initialTarget;
int attackFailures = 0;
while (!ct.IsCancellationRequested)
{
if (bot.Stats.Kills > killsBefore || readKilledMapId() > 0)
return true;
if (!bot.Player.Alive)
{
SetStatus("Respawning...");
await WaitUntilAsync(() => bot.Player.Alive, TimeSpan.FromSeconds(20), ct).ConfigureAwait(false);
await Task.Delay(500, ct).ConfigureAwait(false);
}
Monster? refreshed = bot.Monsters.MapMonsters.FirstOrDefault(m => m.MapID == target.MapID)
?? PickTargetFrogzard(bot);
if (refreshed is null || !MatchesTargetFrogzard(refreshed))
{
refreshed = await WaitForTargetFrogzardAsync(bot, TimeSpan.FromSeconds(10), ct).ConfigureAwait(false);
if (refreshed is null)
return false;
}
target = refreshed;
if (!target.Alive)
{
Monster? aliveOther = bot.Monsters.MapMonsters.FirstOrDefault(m => m.Alive && MatchesTargetFrogzard(m));
if (aliveOther is not null)
target = aliveOther;
}
if (!string.Equals(bot.Player.Cell, target.Cell, StringComparison.OrdinalIgnoreCase))
{
SetStatus($"Moving to cell {target.Cell}...");
bot.Map.Jump(target.Cell, "Left");
await WaitUntilAsync(() => bot.Player.Cell.Equals(target.Cell, StringComparison.OrdinalIgnoreCase), TimeSpan.FromSeconds(4), ct).ConfigureAwait(false);
if (!string.Equals(bot.Player.Cell, target.Cell, StringComparison.OrdinalIgnoreCase))
bot.Map.Jump(target.Cell, "Spawn");
}
if (!target.Alive)
{
SetStatus($"Waiting for {target.Name} to spawn in {target.Cell}...");
await WaitUntilAsync(
() => bot.Monsters.MapMonsters.Any(m => m.Alive && MatchesTargetFrogzard(m)),
TimeSpan.FromSeconds(20),
ct).ConfigureAwait(false);
continue;
}
resetKilledMapId();
bool attacked = bot.Combat.Attack(target.MapID);
if (!attacked)
{
if (++attackFailures >= 10)
{
attackFailures = 0;
bot.Map.Jump(target.Cell, "Left");
await Task.Delay(400, ct).ConfigureAwait(false);
}
await Task.Delay(250, ct).ConfigureAwait(false);
continue;
}
attackFailures = 0;
bool diedWithoutCredit = false;
DateTime attemptDeadline = DateTime.UtcNow.AddSeconds(35);
while (!ct.IsCancellationRequested && DateTime.UtcNow < attemptDeadline)
{
if (bot.Stats.Kills > killsBefore || readKilledMapId() == target.MapID || readKilledMapId() > 0)
{
await Task.Delay(400, ct).ConfigureAwait(false);
return true;
}
if (!bot.Player.Alive)
break;
Monster? live = bot.Monsters.CurrentMonsters.FirstOrDefault(m => m.MapID == target.MapID);
if (live is { Alive: false } || !bot.Player.HasTarget)
{
bool confirmed = await WaitUntilAsync(
() => bot.Stats.Kills > killsBefore || readKilledMapId() > 0,
TimeSpan.FromMilliseconds(1500),
ct).ConfigureAwait(false);
if (confirmed)
{
await Task.Delay(400, ct).ConfigureAwait(false);
return true;
}
if (live is { Alive: false })
{
diedWithoutCredit = true;
break;
}
bot.Combat.Attack(target.MapID);
}
await Task.Delay(250, ct).ConfigureAwait(false);
}
if (diedWithoutCredit)
await Task.Delay(400, ct).ConfigureAwait(false);
}
return false;
}
private static async Task<bool> WaitUntilAsync(Func<bool> predicate, TimeSpan timeout, CancellationToken ct)
{
DateTime deadline = DateTime.UtcNow + timeout;
while (!ct.IsCancellationRequested && DateTime.UtcNow < deadline)
{
try
{
if (predicate())
return true;
}
catch { }
await Task.Delay(250, ct).ConfigureAwait(false);
}
try { return predicate(); } catch { return false; }
}
}
