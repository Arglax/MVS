using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Skua.Core.Interfaces;
using Skua.Core.Models.Auras;
using Skua.Core.Models.Items;
namespace Skua.Core.Skills;
public sealed class UltraPubAssistService : IDisposable
{
private readonly IScriptPlayer _player;
private readonly IScriptSkill _skills;
private readonly IScriptInventory _inventory;
private readonly IScriptTargetAuras _targetAuras;
private readonly IScriptSelfAuras _selfAuras;
private readonly IUltraBossHelper _ultraHelper;
private readonly IFlashUtil _flash;
private readonly ILogService _logger;
private readonly object _gate = new();
private readonly SemaphoreSlim _loopGate = new(1, 1);
private CancellationTokenSource? _cts;
private Task? _loopTask;
private long _runGeneration;
private bool _enabledCounterHandler;
private volatile bool _isRunning;
private volatile string _statusText = "Off";
private int _pausedByUs;
private int _preBuffing;
private const float UntimedFocusSeconds = 99f;
private const int ActiveTickMs = 150;
private const int IdleTickMs = 400;
private const int EquipWaitMs = 550;
private const int DrinkWaitMs = 650;
private const int WaitStepMs = 110;
public UltraPubAssistService(
IScriptPlayer player,
IScriptSkill skills,
IScriptInventory inventory,
IScriptTargetAuras targetAuras,
IScriptSelfAuras selfAuras,
IUltraBossHelper ultraHelper,
IFlashUtil flash,
ILogService logger)
{
_player = player;
_skills = skills;
_inventory = inventory;
_targetAuras = targetAuras;
_selfAuras = selfAuras;
_ultraHelper = ultraHelper;
_flash = flash;
_logger = logger;
}
public bool IsRunning => _isRunning;
public string StatusText => _statusText;
public event Action? StateChanged;
public IReadOnlyList<string> GetInventoryConsumables()
{
try
{
List<InventoryItem>? items = _inventory.Items;
if (items is null)
return Array.Empty<string>();
return items
.Where(i => i.Category == ItemCategory.Item && !string.IsNullOrWhiteSpace(i.Name) && IsLikelyConsumable(i.Name))
.Select(i => i.Name)
.Distinct(StringComparer.OrdinalIgnoreCase)
.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
.ToArray();
}
catch
{
return Array.Empty<string>();
}
}
private static bool IsLikelyConsumable(string name) =>
UltraPubData.TryGetConsumable(name, out _) || IsConsumableByName(name);
private static bool IsConsumableByName(string name) =>
name.Contains("Potion", StringComparison.OrdinalIgnoreCase)
|| name.Contains("Tonic", StringComparison.OrdinalIgnoreCase)
|| name.Contains("Elixir", StringComparison.OrdinalIgnoreCase)
|| name.Contains("Philtre", StringComparison.OrdinalIgnoreCase)
|| name.Contains("Scroll", StringComparison.OrdinalIgnoreCase)
|| name.Contains("Draught", StringComparison.OrdinalIgnoreCase);
private bool SkillsPaused => _skills is Skua.Core.Scripts.ScriptSkill { IsPaused: true };
private static bool IsChosen(string? item) => !string.IsNullOrWhiteSpace(item) && item != "(None)";
public async Task<string> DrinkPreBuffsAsync(string? tonic, string? elixir, string? combatItem, CancellationToken ct = default)
{
if (!_player.LoggedIn)
return "Log in first.";
if (Interlocked.CompareExchange(ref _preBuffing, 1, 0) != 0)
return "Pre-buff already running.";
bool pausedSkills = false;
if (_skills.TimerRunning && !SkillsPaused)
{
_skills.Pause();
pausedSkills = true;
}
string? originalSlotItem = null;
bool swappedSlot = false;
List<string> used = new();
try
{
originalSlotItem = _inventory.Items?
.FirstOrDefault(i => i is not null && i.Equipped && i.Category == ItemCategory.Item)?.Name;
foreach (string? buff in new[] { tonic, elixir })
{
if (ct.IsCancellationRequested || string.IsNullOrWhiteSpace(buff) || buff == "(None)")
continue;
if (!_inventory.Contains(buff))
continue;
SetStatus($"Equipping {buff}...");
if (!_inventory.IsEquipped(buff))
{
swappedSlot = true;
_inventory.EquipUsableItem(buff);
if (!await WaitUntilAsync(() => _inventory.IsEquipped(buff), EquipWaitMs, ct).ConfigureAwait(false))
{
_logger.ScriptLog($"[UltraAssist] Could not equip {buff}; skipped drinking it");
continue;
}
}
HashSet<string> aurasBefore = SelfAuraKeys();
_skills.UseSkill(5);
used.Add(buff);
_logger.ScriptLog($"[UltraAssist] Drank {buff}");
await WaitUntilAsync(() => SelfAuraKeys().Any(k => !aurasBefore.Contains(k)), DrinkWaitMs, ct).ConfigureAwait(false);
}
string? restored = RestoreSlotItem(combatItem, originalSlotItem, swappedSlot);
swappedSlot = false;
string summary = used.Count > 0
? $"Drank {string.Join(" + ", used)}" + (restored is not null ? $" · equipped {restored}" : "")
: "No selected Tonic/Elixir found in inventory.";
SetStatus(summary);
return summary;
}
catch (OperationCanceledException)
{
return "Cancelled.";
}
catch (Exception ex)
{
Trace.WriteLine($"[UltraAssist] pre-buff failed: {ex.Message}");
return $"Pre-buff failed: {ex.Message}";
}
finally
{
if (swappedSlot)
{
try
{
RestoreSlotItem(combatItem, originalSlotItem, swappedSlot: true);
}
catch (Exception ex)
{
Trace.WriteLine($"[UltraAssist] slot 5 restore failed: {ex.Message}");
}
}
if (pausedSkills && _skills.TimerRunning)
_skills.Resume();
Volatile.Write(ref _preBuffing, 0);
}
}
private HashSet<string> SelfAuraKeys()
{
HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);
foreach (Aura a in _selfAuras.Auras)
{
if (a is not null && !string.IsNullOrEmpty(a.Name))
keys.Add(a.Name + "|" + a.UnixTimeStamp);
}
return keys;
}
private static async Task<bool> WaitUntilAsync(Func<bool> condition, int maxMs, CancellationToken ct)
{
long until = Environment.TickCount64 + maxMs;
while (true)
{
if (condition())
return true;
long left = until - Environment.TickCount64;
if (left <= 0)
return false;
await Task.Delay((int)Math.Min(WaitStepMs, left), ct).ConfigureAwait(false);
}
}
private string? RestoreSlotItem(string? combatItem, string? originalSlotItem, bool swappedSlot)
{
string? target = IsChosen(combatItem) && _inventory.Contains(combatItem!)
? combatItem
: swappedSlot && IsChosen(originalSlotItem) && _inventory.Contains(originalSlotItem!) ? originalSlotItem : null;
if (target is null || _inventory.IsEquipped(target))
return null;
SetStatus($"Equipping {target}...");
_inventory.EquipUsableItem(target);
if (_inventory.IsEquipped(target))
return target;
_logger.ScriptLog($"[UltraAssist] Could not re-equip {target} in slot 5");
return null;
}
public void Start(PotionTauntConfig config, bool autoEquipEnrage, bool stopOnCounterAttack, string? combatPotionName = null)
{
lock (_gate)
{
long gen = Interlocked.Increment(ref _runGeneration);
StopInternal(clearStatus: false);
if (config.Preset == UltraTauntPreset.Off && !config.AutoUseCombatPotion && !stopOnCounterAttack)
{
_isRunning = false;
SetStatus("Off");
return;
}
CancellationTokenSource cts = new();
_cts = cts;
_isRunning = true;
if (stopOnCounterAttack || PotionTauntEngine.PresetHasCounterAttack(config.Preset))
{
if (!_ultraHelper.IsCounterAttackEnabled)
{
_ultraHelper.EnableCounterAttack();
_enabledCounterHandler = true;
}
}
SetStatus($"Starting ({config.Preset})...");
_loopTask = Task.Run(() => RunLoopAsync(gen, config, autoEquipEnrage, combatPotionName, cts), cts.Token);
}
}
public async Task StopAsync()
{
Task? task;
lock (_gate)
{
Interlocked.Increment(ref _runGeneration);
task = _loopTask;
StopInternal(clearStatus: true);
}
if (task is not null)
{
try { await task.ConfigureAwait(false); } catch { }
}
}
private void StopInternal(bool clearStatus = true)
{
CancellationTokenSource? cts = _cts;
_cts = null;
_loopTask = null;
try { cts?.Cancel(); } catch { }
DisableCounterHandlerIfOwned();
if (clearStatus)
{
_isRunning = false;
SetStatus("Off");
}
}
private void DisableCounterHandlerIfOwned()
{
if (!_enabledCounterHandler)
return;
try { _ultraHelper.DisableCounterAttack(); } catch { }
try
{
if (IScriptInterface.Instance?.Combat is { } combat)
combat.StopAttacking = false;
}
catch { }
_enabledCounterHandler = false;
}
private async Task RunLoopAsync(long gen, PotionTauntConfig config, bool autoEquipEnrage, string? combatPotionName, CancellationTokenSource cts)
{
CancellationToken ct = cts.Token;
PotionTauntEngine engine = new();
bool gateAcquired = false;
try
{
await _loopGate.WaitAsync(ct).ConfigureAwait(false);
gateAcquired = true;
if (config.Preset != UltraTauntPreset.Off && autoEquipEnrage && _player.LoggedIn && !_player.InCombat)
{
if (_inventory.Contains("Scroll of Enrage") && !_inventory.IsEquipped("Scroll of Enrage"))
{
_inventory.EquipUsableItem("Scroll of Enrage");
_logger.ScriptLog("[UltraAssist] Equipped Scroll of Enrage");
await Task.Delay(400, ct).ConfigureAwait(false);
}
}
else if (config.Preset == UltraTauntPreset.Off && config.AutoUseCombatPotion && !string.IsNullOrWhiteSpace(combatPotionName) && combatPotionName != "(None)" && _player.LoggedIn && !_player.InCombat)
{
if (_inventory.Contains(combatPotionName) && !_inventory.IsEquipped(combatPotionName))
{
_inventory.EquipUsableItem(combatPotionName);
_logger.ScriptLog($"[UltraAssist] Equipped {combatPotionName}");
await Task.Delay(400, ct).ConfigureAwait(false);
}
}
while (!ct.IsCancellationRequested)
{
if (Volatile.Read(ref _preBuffing) == 1)
{
await Task.Delay(150, ct).ConfigureAwait(false);
continue;
}
_flash.BeginReadCycle("ultrapub");
int state = ReadPlayerState();
if (state <= 0 && !_player.LoggedIn)
{
SetStatus("Not logged in");
await Task.Delay(500, ct).ConfigureAwait(false);
continue;
}
CombatSnapshot snap = CaptureSnapshot(engine, config, state);
EngineDecision decision = engine.Step(config, snap);
if (ct.IsCancellationRequested)
break;
if (decision.LogEvent is not null)
_logger.ScriptLog(decision.LogEvent);
SetStatus(decision.StatusLine);
if (decision.PauseClassSkills)
{
if (_skills.TimerRunning && !SkillsPaused)
{
Volatile.Write(ref _pausedByUs, 1);
_skills.Pause();
}
}
else if (Interlocked.Exchange(ref _pausedByUs, 0) == 1)
{
if (_skills.TimerRunning)
_skills.Resume();
}
if (decision.CastSlot5)
{
_skills.UseSkill(5);
if (Interlocked.Exchange(ref _pausedByUs, 0) == 1)
{
await Task.Delay(180, ct).ConfigureAwait(false);
if (_skills.TimerRunning)
_skills.Resume();
}
}
bool liveTarget = snap.HasTarget && snap.TargetHp > 0 && snap.TargetMaxHp > 0;
bool busy = snap.PlayerAlive && liveTarget && (state == 2 || decision.CastSlot5 || decision.PauseClassSkills);
await Task.Delay(busy ? ActiveTickMs : IdleTickMs, ct).ConfigureAwait(false);
}
}
catch (OperationCanceledException)
{
}
catch (Exception ex)
{
Trace.WriteLine($"[UltraAssist] loop error: {ex.Message}");
SetStatus($"Error: {ex.Message}");
}
finally
{
if (Interlocked.Exchange(ref _pausedByUs, 0) == 1 && _skills.TimerRunning)
{
try { _skills.Resume(); } catch { }
}
if (gateAcquired)
_loopGate.Release();
lock (_gate)
{
if (gen == Volatile.Read(ref _runGeneration))
{
DisableCounterHandlerIfOwned();
_isRunning = false;
}
else if (!_isRunning && _statusText != "Off")
{
_statusText = "Off";
}
}
try { cts.Dispose(); } catch { }
StateChanged?.Invoke();
}
}
private int ReadPlayerState()
{
try
{
return _player.State;
}
catch (Exception ex)
{
TraceCaptureError(ex);
return 0;
}
}
private CombatSnapshot CaptureSnapshot(PotionTauntEngine engine, PotionTauntConfig config, int state)
{
bool alive = state > 0;
bool hasTarget = false;
string targetName = string.Empty;
int hp = 0;
int maxHp = 0;
long now = Environment.TickCount64;
if (!alive)
return new CombatSnapshot(false, false, targetName, 0, 0, false, 0f, false, now);
try
{
var target = _player.Target;
hasTarget = target is not null;
if (target is not null)
{
targetName = target.Name ?? string.Empty;
hp = target.HP;
maxHp = target.MaxHP;
}
CombatSnapshot hpOnly = new(true, hasTarget, targetName, hp, maxHp, false, 0f, false, now);
bool needFocus = engine.NeedsFocusState(config, hpOnly);
if (!needFocus && !engine.NeedsSlot5State(config, hpOnly))
return hpOnly;
bool slot5Ready = _skills.CanUseSkill(5);
bool hasFocus = false;
float focusSec = 0f;
if (needFocus)
{
AuraSnapshot? focus = _targetAuras.GetAuraSnapshot("Focus");
if (focus is not null)
{
hasFocus = true;
focusSec = focus.Persistent || focus.Duration <= 0 ? UntimedFocusSeconds : (float)focus.RemainingTime;
}
}
return new CombatSnapshot(true, hasTarget, targetName, hp, maxHp, hasFocus, focusSec, slot5Ready, now);
}
catch (Exception ex)
{
TraceCaptureError(ex);
return new CombatSnapshot(true, hasTarget, targetName, hp, maxHp, false, 0f, false, now);
}
}
private long _lastCaptureErrorMs;
private void TraceCaptureError(Exception ex)
{
long now = Environment.TickCount64;
if (now - Interlocked.Read(ref _lastCaptureErrorMs) < 30_000)
return;
Interlocked.Exchange(ref _lastCaptureErrorMs, now);
Trace.WriteLine($"[UltraAssist] combat read failed: {ex.Message}");
}
private void SetStatus(string text)
{
if (_statusText == text)
return;
_statusText = text;
StateChanged?.Invoke();
}
public void Dispose()
{
lock (_gate)
StopInternal();
}
}
