using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using MoVibeSkua.Android.Usage;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.Platform;
public static class ArmyBatchLogin
{
private const long ReserveMb = 600;
private static readonly object Gate = new();
private static CancellationTokenSource? _cts;
private static volatile bool _isRunning;
private static string _statusText = string.Empty;
public static bool IsRunning => _isRunning;
public static string StatusText => Streamer.Mask(_statusText);
public static event Action? StateChanged;
private static Context Context => global::Android.App.Application.Context;
public static void Cancel()
{
lock (Gate)
{
if (!_isRunning || _cts is null)
return;
_cts.Cancel();
}
SetStatus("Cancelling background login...");
}
public static async Task StartAsync(
IReadOnlyList<SavedAccount> accounts,
IScriptInterface bot,
IDialogService? dialogs,
string? fallbackServer = null)
{
if (accounts is null || accounts.Count == 0)
{
SetStatus("Select at least one saved account.");
return;
}
if (MoVibeSkua.Android.ViewModels.ArmyViewModel.RunAllActive)
{
SetStatus("Wait for Run on all clients to finish first.");
return;
}
CancellationTokenSource cts;
lock (Gate)
{
if (_isRunning)
return;
_isRunning = true;
cts = new CancellationTokenSource();
_cts = cts;
}
NotifyChanged();
Stopwatch total = Stopwatch.StartNew();
int succeeded = 0;
List<string> failures = new();
string masterServer = "Twilly";
try
{
SetStatus("Checking master server and running clients...");
(string resolvedServer, string? masterUser) = await Task.Run(() =>
ResolveMasterContext(bot, fallbackServer, accounts), cts.Token);
masterServer = resolvedServer;
ArmyTeam.SetServer(masterServer);
List<SavedAccount> queue = new();
HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
int skippedMaster = 0;
foreach (SavedAccount acc in accounts)
{
if (string.IsNullOrWhiteSpace(acc.Username) || !seen.Add(acc.Username.Trim()))
continue;
if (!string.IsNullOrEmpty(masterUser) &&
acc.Username.Trim().Equals(masterUser, StringComparison.OrdinalIgnoreCase))
{
skippedMaster++;
continue;
}
queue.Add(acc);
}
if (queue.Count == 0)
{
SetStatus(skippedMaster > 0
? "Selected account is already logged in on this client."
: "No accounts to launch.");
return;
}
Dictionary<int, Army.ClientStatus> initialStatuses = ReadLiveStatuses();
int existingReusable = initialStatuses.Values.Count(st => st.Slot > 1 && !st.LoggedIn);
int alreadyLoggedInOthers = queue.Count(acc => initialStatuses.Values.Any(st =>
st.Slot != Army.Slot && st.LoggedIn &&
st.Name.Equals(acc.Username, StringComparison.OrdinalIgnoreCase)));
int needNew = Math.Max(0, queue.Count - alreadyLoggedInOthers - existingReusable);
int room = RoomForClients();
if (needNew > room && dialogs is not null)
{
int canRun = queue.Count - (needNew - room);
if (canRun <= 0)
{
dialogs.ShowMessageBox("Not enough free memory to open another client. Close some apps or clients and try again.", "Login all accounts");
SetStatus("Background login cancelled: not enough free memory.");
return;
}
string ask = room == 0
? $"Your phone is low on free memory ({AvailMb()} MB). Continue with {canRun} account(s) on already-open slots?"
: $"Room for {room} more client{(room == 1 ? "" : "s")}, {needNew} new needed. Continue with up to {Math.Max(1, canRun)}?";
if (dialogs.ShowMessageBox(ask, "Login all accounts", true) != true)
{
SetStatus("Background login cancelled.");
return;
}
if (canRun < queue.Count)
{
queue = queue
.OrderBy(acc => initialStatuses.Values.Any(st => st.Slot != Army.Slot && st.LoggedIn &&
st.Name.Equals(acc.Username, StringComparison.OrdinalIgnoreCase)) ? 0 : 1)
.Take(Math.Max(0, canRun))
.ToList();
}
}
UsageTracker.Feature("armyBatchLogin");
HashSet<int> claimedSlots = new() { Army.Slot };
for (int i = 0; i < queue.Count; i++)
{
cts.Token.ThrowIfCancellationRequested();
SavedAccount acc = queue[i];
string display = ArmyRunAll.LogName(acc.Username, 0);
string prefix = $"{i + 1}/{queue.Count}";
(bool ok, string? error) = await ProcessAccountAsync(
acc, display, prefix, masterServer, claimedSlots, cts.Token);
if (ok)
succeeded++;
else
failures.Add($"{display}: {error ?? "Failed"}");
if (i + 1 < queue.Count)
{
SetStatus($"{prefix}: {display} ready in house. Starting next account...");
await Task.Delay(TimeSpan.FromSeconds(3), cts.Token);
}
}
try { Army.OpenNoAnim(Context, Army.Slot); } catch { }
string summary = failures.Count == 0
? $"Done: {succeeded}/{queue.Count} logged in on {masterServer} (in house)."
: $"Done: {succeeded}/{queue.Count} on {masterServer}, {failures.Count} failed ({string.Join("; ", failures.Take(2))}).";
SetStatus(summary);
Trace.WriteLine($"[BatchLogin] done ms={(int)total.ElapsedMilliseconds} ok={succeeded}/{queue.Count} failed={failures.Count} server={masterServer}");
}
catch (OperationCanceledException)
{
try { Army.OpenNoAnim(Context, Army.Slot); } catch { }
SetStatus($"Cancelled ({succeeded} logged in on {masterServer}).");
Trace.WriteLine($"[BatchLogin] cancelled after {succeeded} ok");
}
catch (Exception ex)
{
SetStatus($"Background login error: {ex.Message}");
Trace.WriteLine($"[BatchLogin] error: {ex}");
}
finally
{
lock (Gate)
{
_isRunning = false;
_cts = null;
}
cts.Dispose();
NotifyChanged();
}
}
private static async Task<(bool Ok, string? Error)> ProcessAccountAsync(
SavedAccount acc,
string display,
string prefix,
string masterServer,
HashSet<int> claimedSlots,
CancellationToken token)
{
Dictionary<int, int> running = Army.RunningClients(Context);
Dictionary<int, Army.ClientStatus> statuses = ReadLiveStatuses();
int slot = statuses.Values
.FirstOrDefault(st => st.Slot != Army.Slot && !claimedSlots.Contains(st.Slot) && st.LoggedIn &&
st.Name.Equals(acc.Username, StringComparison.OrdinalIgnoreCase))?.Slot ?? 0;
bool openedNew = false;
if (slot == 0)
{
slot = statuses.Values
.Where(st => st.Slot > 1 && !claimedSlots.Contains(st.Slot) && !st.LoggedIn && running.ContainsKey(st.Slot))
.OrderBy(st => st.Slot)
.Select(st => st.Slot)
.FirstOrDefault();
}
if (slot == 0)
{
bool opened = false;
for (int attempt = 1; attempt <= 2 && !opened; attempt++)
{
int? free = Army.NextFreeSlot(Context);
if (free is null)
return (false, $"All {Army.MaxClients} client slots are in use");
if (RoomForClients() == 0)
{
ArmyRunAll.LogStep(free.Value, "batch-open", display, attempt, 2, "fail", "NoMemory", $"avail={AvailMb()}MB");
return (false, "Not enough memory to open another client");
}
slot = free.Value;
SetStatus($"{prefix}: Opening {Army.Label(slot)} in background for {display}" + (attempt > 1 ? " (retry)" : "..."));
ArmyRunAll.LogStep(slot, "batch-open", display, attempt, 2, "begin");
Army.ClearStatus(slot);
UsageTracker.Track(Signal.ARMY_ADD);
Army.OpenInBackground(Context, slot, Army.Slot);
opened = await WaitForAsync(() => Army.ReadStatus(slot) is not null, TimeSpan.FromSeconds(75), token);
if (opened)
{
openedNew = true;
ArmyRunAll.LogStep(slot, "batch-open", display, attempt, 2, "ok");
break;
}
ArmyRunAll.LogStep(slot, "batch-open", display, attempt, 2, attempt < 2 ? "retry" : "fail", "OpenTimeout");
Army.Close(Context, slot);
await Task.Delay(TimeSpan.FromSeconds(3), token);
}
if (!opened)
return (false, "Client did not start");
await Task.Delay(TimeSpan.FromSeconds(2.5), token);
}
claimedSlots.Add(slot);
string lastError = "Login did not complete";
for (int attempt = 1; attempt <= 2; attempt++)
{
SetStatus($"{prefix}: Logging in {display} on {Army.Label(slot)} ({masterServer})" + (attempt > 1 ? " (retry)..." : "..."));
Army.Command cmd = Army.SendCommand(Army.ActionLogin, string.Empty, acc.Username, new[] { slot }, masterServer, goToHouse: true);
Army.ClientStatus? status = null;
bool died = false;
string lastPhase = string.Empty;
bool answered = await WaitForAsync(() =>
{
if (!Army.RunningClients(Context).ContainsKey(slot))
{
died = true;
return true;
}
status = Army.ReadStatus(slot);
if (status?.RunAllId == cmd.Id && status.RunAll != lastPhase)
{
lastPhase = status.RunAll;
if (lastPhase == "going to house")
SetStatus($"{prefix}: {display} logged in on {masterServer} → going to house...");
else if (lastPhase.StartsWith("moving to ", StringComparison.Ordinal))
SetStatus($"{prefix}: Moving {display} to {masterServer}...");
}
return status?.RunAllId == cmd.Id && status.RunAll is "in game" or "failed";
}, TimeSpan.FromSeconds(300), token);
if (died)
{
ArmyRunAll.LogStep(slot, "batch-login", display, attempt, 2, "fail", "ProcessDied");
return (false, "Client closed by Android (low memory)");
}
if (answered && status?.RunAll == "in game")
{
ArmyRunAll.LogStep(slot, "batch-login", display, attempt, 2, "ok", openedNew ? "NewClient" : "ReusedClient");
return (true, null);
}
lastError = !answered
? "Login timed out"
: !string.IsNullOrWhiteSpace(status?.RunAllError) ? status!.RunAllError : "Login did not complete";
bool stillWorking = !answered && status?.RunAllId == cmd.Id;
bool nonRetryable = lastError.Contains("not saved", StringComparison.OrdinalIgnoreCase)
|| lastError.Contains("wrong password", StringComparison.OrdinalIgnoreCase)
|| lastError.Contains("banned", StringComparison.OrdinalIgnoreCase);
ArmyRunAll.LogStep(slot, "batch-login", display, attempt, 2, attempt == 2 || nonRetryable || stillWorking ? "fail" : "retry",
answered ? "Refused" : "Timeout", stillWorking ? $"{lastError} (client still at: {status!.RunAll})" : lastError);
if (attempt == 2 || nonRetryable || stillWorking)
break;
await Task.Delay(TimeSpan.FromSeconds(5), token);
}
return (false, lastError);
}
private static (string Server, string? MasterUser) ResolveMasterContext(
IScriptInterface bot,
string? fallbackServer,
IReadOnlyList<SavedAccount> accounts)
{
string? masterUser = null;
string? server = null;
try
{
if (bot.Player?.LoggedIn == true)
{
string user = bot.Player.Username ?? string.Empty;
if (!string.IsNullOrWhiteSpace(user) && user != "loginInfo.strUsername")
masterUser = user.Trim();
server = ArmyRunAll.LiveServerName(bot);
}
}
catch (Exception ex)
{
Trace.WriteLine($"[BatchLogin] master check failed: {ex.GetType().Name}: {ex.Message}");
}
if (string.IsNullOrWhiteSpace(server) && !string.IsNullOrEmpty(masterUser))
{
server = SavedAccounts.Load()
.FirstOrDefault(a => a.Username.Equals(masterUser, StringComparison.OrdinalIgnoreCase))
?.Server;
}
if (string.IsNullOrWhiteSpace(server))
server = fallbackServer;
if (string.IsNullOrWhiteSpace(server))
server = accounts.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a.Server))?.Server;
if (string.IsNullOrWhiteSpace(server))
server = "Twilly";
return (server.Trim(), masterUser);
}
private static Dictionary<int, Army.ClientStatus> ReadLiveStatuses()
{
Dictionary<int, Army.ClientStatus> statuses = new();
foreach (int slot in Army.RunningClients(Context).Keys.Append(Army.Slot).Distinct())
{
if (Army.ReadStatus(slot) is { } st)
statuses[slot] = st;
}
return statuses;
}
private static long AvailMb()
{
if (Context.GetSystemService(Context.ActivityService) is not ActivityManager am)
return 0;
ActivityManager.MemoryInfo info = new();
am.GetMemoryInfo(info);
return info.AvailMem / (1024 * 1024);
}
private static int RoomForClients()
{
Dictionary<int, int> running = Army.RunningClients(Context);
running[Army.Slot] = 0;
int free = Army.MaxClients - running.Count;
long perClient = DeviceProfile.Current.Tier == DeviceProfile.Tiers.Low ? 800 : 700;
long fit = Math.Max(0, (AvailMb() - ReserveMb) / perClient);
return (int)Math.Max(0, Math.Min(free, fit));
}
private static async Task<bool> WaitForAsync(Func<bool> done, TimeSpan timeout, CancellationToken token)
{
DateTime until = DateTime.UtcNow + timeout;
while (DateTime.UtcNow < until)
{
token.ThrowIfCancellationRequested();
if (await Task.Run(done, token))
return true;
await Task.Delay(1000, token);
}
return false;
}
private static void SetStatus(string text)
{
_statusText = text;
NotifyChanged();
}
private static void NotifyChanged()
{
try { StateChanged?.Invoke(); }
catch { }
}
}
