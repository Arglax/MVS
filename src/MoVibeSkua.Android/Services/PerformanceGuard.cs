using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.OS;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using MoVibeSkua.Android.ViewModels;
using MoVibeSkua.Android.Views;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Models;
using Skua.Flash.Ruffle;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Services;
public enum MemoryPressureLevel
{
Fine = 0,
Tight = 1,
Full = 2,
Shed = 3
}
public enum HardwareAlertSeverity
{
Info,
Warning,
Critical
}
public sealed record HardwareAlertInfo(
string Message,
HardwareAlertSeverity Severity,
Material.Icons.MaterialIconKind Icon,
string BrushHex);
public sealed record MemoryMetrics(
long UsedBytes,
long AvailableBytes,
long TotalBytes,
bool IsLowMemory)
{
public double UsedMb => UsedBytes / (1024.0 * 1024.0);
public double AvailableMb => AvailableBytes / (1024.0 * 1024.0);
public double TotalMb => TotalBytes / (1024.0 * 1024.0);
public string FormattedStatus => $"{UsedMb:0} MB used / {AvailableMb:0} MB avail (Total: {TotalMb:0} MB)";
}
public sealed class PerformanceGuard
{
public static PerformanceGuard Instance { get; } = new();
private const string PrefsName = "movibeskua.shell";
private const string KeyEnabled = "perf.guard.enabled";
private const string KeyTargetFps = "perf.guard.target_fps";
private const string KeyAutoThrottle = "perf.guard.auto_throttle";
private const string KeyHardwareAlerts = "perf.guard.hardware_alerts";
private ISharedPreferences? _prefs;
private PowerManager? _powerManager;
private ActivityManager? _activityManager;
private Handler? _mainHandler;
private bool _enablePerformanceGuard = true;
private int _targetFps = 30;
private bool _paceWritten;
private bool _autoThrottleOnOverheat = true;
private bool _showHardwareAlerts = true;
private int _dynamicPacedFps;
private bool _isDynamicThrottled;
private DateTime _lastDynamicThrottleTime = DateTime.MinValue;
private DateTime _lastDynamicStrainTime = DateTime.MinValue;
private int _currentThermalStatus = -1;
private double _currentHeadroom = -1;
private double _currentBatteryTemp = -1;
private bool _isThermalThrottled;
private int _isTrimMemoryRunning;
private MemoryPressureLevel _memoryPressure = MemoryPressureLevel.Fine;
private DateTime _memoryHoldUntilUtc = DateTime.MinValue;
private DateTime _lastGcUtc = DateTime.MinValue;
private DateTime _lastPurgeUtc = DateTime.MinValue;
private DateTime _lastPressureCommandUtc = DateTime.MinValue;
private DateTime _lastMemoryAlertUtc = DateTime.MinValue;
private DateTime _lastSlowPollUtc = DateTime.MinValue;
private int _memoryPollRunning;
private bool _initialized;
private bool _isPowerSaveMode;
private bool _isIdleBackground;
private PowerSaveReceiver? _powerSaveReceiver;
private CancellationTokenSource? _mapShedCts;
private bool _messengerRegistered;
public event Action<HardwareAlertInfo>? HardwareAlertTriggered;
public event Action<int>? TargetFpsChanged;
public event Action? MemoryPressurePurged;
public static int EffectiveTargetFps => Instance.ComputeEffectiveTargetFps();
public static bool IsDynamicThrottleEligible =>
Instance._enablePerformanceGuard && Instance._targetFps > 30 && !Instance._isThermalThrottled;
public bool EnablePerformanceGuard
{
get => _enablePerformanceGuard;
set
{
if (_enablePerformanceGuard == value)
return;
_enablePerformanceGuard = value;
SavePreferences();
SyncSettingsService();
ApplyFramePacing();
}
}
public int TargetFps
{
get => _targetFps;
set
{
if (_targetFps == value)
return;
_targetFps = value;
_isDynamicThrottled = false;
SavePreferences();
SyncSettingsService();
ApplyFramePacing();
}
}
public bool AutoThrottleOnOverheat
{
get => _autoThrottleOnOverheat;
set
{
if (_autoThrottleOnOverheat == value)
return;
_autoThrottleOnOverheat = value;
SavePreferences();
SyncSettingsService();
EvaluateThermalThrottle();
}
}
public bool ShowHardwareAlerts
{
get => _showHardwareAlerts;
set
{
if (_showHardwareAlerts == value)
return;
_showHardwareAlerts = value;
SavePreferences();
SyncSettingsService();
}
}
public int CurrentThermalStatus => _currentThermalStatus;
public double CurrentHeadroom => _currentHeadroom;
public double CurrentBatteryTemp => _currentBatteryTemp;
public bool IsThermalThrottled => _isThermalThrottled;
public bool IsDynamicThrottled => _isDynamicThrottled;
public MemoryPressureLevel MemoryPressure => _memoryPressure;
public bool IsPowerSaveMode => _isPowerSaveMode;
public bool IsIdleBackground => _isIdleBackground;
public static bool PacingDisabled { get; private set; }
public void Initialize(Context context)
{
try
{
string? dir = context.GetExternalFilesDir(null)?.AbsolutePath;
PacingDisabled = dir is not null && System.IO.File.Exists(System.IO.Path.Combine(dir, "ab-nopacing"));
Skua.Core.Scripts.ScriptInterface.SuppressLagKiller =
dir is not null && System.IO.File.Exists(System.IO.Path.Combine(dir, "ab-nolagkiller"));
}
catch
{
PacingDisabled = false;
}
Trace.WriteLine($"[PerfGuard] A/B frame pacing: {(PacingDisabled ? "OFF" : "on")}");
_prefs = context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
_powerManager = context.GetSystemService(Context.PowerService) as PowerManager;
_activityManager = context.GetSystemService(Context.ActivityService) as ActivityManager;
_mainHandler = new Handler(Looper.MainLooper!);
if (_initialized)
{
ApplyFramePacing();
return;
}
_initialized = true;
LoadPreferences();
SyncSettingsService();
_isPowerSaveMode = _powerManager?.IsPowerSaveMode ?? false;
if (_powerSaveReceiver is null)
{
try
{
Context app = context.ApplicationContext ?? context;
_powerSaveReceiver = new PowerSaveReceiver(this);
IntentFilter psFilter = new(PowerManager.ActionPowerSaveModeChanged);
if (OperatingSystem.IsAndroidVersionAtLeast(33))
app.RegisterReceiver(_powerSaveReceiver, psFilter, ReceiverFlags.NotExported);
else
app.RegisterReceiver(_powerSaveReceiver, psFilter);
}
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] PowerSaveReceiver registration failed: {ex.Message}");
}
}
if (!_messengerRegistered)
{
_messengerRegistered = true;
StrongReferenceMessenger.Default.Register<PerformanceGuard, MapChangedMessage, int>(
this, (int)MessageChannels.GameEvents, (r, _) => r.OnMapChanged());
}
_mainHandler.PostDelayed(PeriodicCheck, 5000);
ApplyFramePacing();
}
private void LoadPreferences()
{
if (_prefs is null)
return;
_enablePerformanceGuard = _prefs.GetBoolean(KeyEnabled, true);
_targetFps = _prefs.GetInt(KeyTargetFps, 0);
if (_targetFps == 48)
_targetFps = 45;
if (_targetFps >= 90 && PerformanceMode.GetMaxSupportedRefreshRateHz() < 89f)
_targetFps = 60;
_autoThrottleOnOverheat = _prefs.GetBoolean(KeyAutoThrottle, true);
_showHardwareAlerts = _prefs.GetBoolean(KeyHardwareAlerts, true);
}
private void SavePreferences()
{
_prefs?.Edit()?
.PutBoolean(KeyEnabled, _enablePerformanceGuard)?
.PutInt(KeyTargetFps, _targetFps)?
.PutBoolean(KeyAutoThrottle, _autoThrottleOnOverheat)?
.PutBoolean(KeyHardwareAlerts, _showHardwareAlerts)?
.Apply();
}
private void SyncSettingsService()
{
try
{
ISettingsService? settings = Ioc.Default.GetService<ISettingsService>();
if (settings is null)
return;
settings.Set("EnablePerformanceGuard", _enablePerformanceGuard);
settings.Set("TargetFPS", _targetFps);
settings.Set("AutoThrottleOnOverheat", _autoThrottleOnOverheat);
settings.Set("ShowHardwareAlerts", _showHardwareAlerts);
}
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] SettingsService sync error: {ex.Message}");
}
}
private const int IdleBackgroundFps = 4;
private const int ScriptBackgroundFps = 10;
private volatile bool _isScriptBackground;
private int ComputeEffectiveTargetFps()
{
if (!_enablePerformanceGuard)
return 0;
if (_isIdleBackground)
return IdleBackgroundFps;
if (_isScriptBackground)
return ScriptBackgroundFps;
int fps;
if (_isThermalThrottled)
fps = 30;
else if (_isDynamicThrottled && _dynamicPacedFps > 0)
fps = _dynamicPacedFps;
else
fps = _targetFps;
if (_isPowerSaveMode && (fps == 0 || fps > 30))
return 30;
return fps;
}
public void UpdateIdleBackground()
{
bool scriptRunning = false;
try
{
scriptRunning = Ioc.Default.GetService<IScriptManager>()?.ScriptRunning == true
|| Ioc.Default.GetService<IScriptAuto>()?.IsRunning == true
|| Platform.ArmyRunAll.IsBusy;
}
catch { }
bool bgBase = _enablePerformanceGuard
&& Platform.BotControl.InBackground
&& !Platform.BotControl.BotOnly
&& !Platform.Headless.Active
&& !Platform.FollowerSaver.Active;
bool idleBg = bgBase && !scriptRunning;
bool scriptBg = bgBase && scriptRunning;
if (idleBg == _isIdleBackground && scriptBg == _isScriptBackground)
return;
_isIdleBackground = idleBg;
_isScriptBackground = scriptBg;
Trace.WriteLine($"[PerfGuard] Background FPS mode: {(idleBg ? $"IDLE ({IdleBackgroundFps} FPS)" : scriptBg ? $"SCRIPT ({ScriptBackgroundFps} FPS)" : "OFF")}");
ApplyFramePacing();
}
public void SyncPageState()
{
try
{
RuffleFlashUtil? util = Ioc.Default.GetService<RuffleFlashUtil>();
util?.PostCommand($"{{\"t\":\"powerSave\",\"on\":{(_isPowerSaveMode ? "true" : "false")}}}");
util?.PostCommand($"{{\"t\":\"memoryPressure\",\"level\":{(int)_memoryPressure}}}");
}
catch { }
}
private int _lowMeasuredFpsStreak;
public void ReportMeasuredGameFps(double fps)
{
FramePacingController.Instance.RecordMeasuredFps(fps);
if (!IsDynamicThrottleEligible || Platform.BotControl.InBackground || _isIdleBackground || _isScriptBackground || Platform.FollowerSaver.Active)
{
_lowMeasuredFpsStreak = 0;
return;
}
int effective = ComputeEffectiveTargetFps();
if (effective <= 30 || fps <= 0)
{
_lowMeasuredFpsStreak = 0;
return;
}
if (fps < effective * 0.75)
{
RecordFrameStrain();
if (++_lowMeasuredFpsStreak >= 5)
{
_lowMeasuredFpsStreak = 0;
HandleFrameDropStrain();
}
}
else if (_lowMeasuredFpsStreak > 0)
{
_lowMeasuredFpsStreak--;
}
}
public static void NotifyFrameDropStrain() => Instance.HandleFrameDropStrain();
public static void NotifyFrameStrain() => Instance.RecordFrameStrain();
public void RecordFrameStrain()
{
_lastDynamicStrainTime = DateTime.UtcNow;
}
private void HandleFrameDropStrain()
{
if (!_enablePerformanceGuard || _isThermalThrottled || _targetFps <= 30)
return;
int currentPace = _isDynamicThrottled ? _dynamicPacedFps : _targetFps;
int nextPace = currentPace switch
{
> 60 => 60,
> 45 => 45,
> 30 => 30,
_ => 30
};
if (nextPace < currentPace)
{
_isDynamicThrottled = true;
_dynamicPacedFps = nextPace;
_lastDynamicThrottleTime = DateTime.UtcNow;
_lastDynamicStrainTime = DateTime.UtcNow;
Trace.WriteLine($"[PerfGuard] Frame drop detected ({FramePacingController.SlowFrameThrottleThreshold} consecutive slow frames). Dynamic throttle stepped FPS down to {_dynamicPacedFps}");
ApplyFramePacing();
if (_showHardwareAlerts)
{
PostAlert(new HardwareAlertInfo(
$"Slowed to {_dynamicPacedFps} FPS to keep the game smooth.",
HardwareAlertSeverity.Warning,
Material.Icons.MaterialIconKind.SpeedometerSlow,
"#D97706"));
}
}
else
{
_lastDynamicStrainTime = DateTime.UtcNow;
}
}
private void PeriodicCheck()
{
try
{
DateTime now = DateTime.UtcNow;
if (_isDynamicThrottled && !_isThermalThrottled)
{
if ((now - _lastDynamicStrainTime).TotalSeconds >= FramePacingController.RecoveryStabilizationSeconds &&
(now - _lastDynamicThrottleTime).TotalSeconds >= FramePacingController.RecoveryStabilizationSeconds &&
FramePacingController.Instance.IsRecoveryStabilized())
{
int currentPace = _dynamicPacedFps;
int nextPace = currentPace switch
{
<= 30 when _targetFps >= 45 => 45,
<= 45 when _targetFps >= 60 => 60,
<= 60 when _targetFps >= 90 => 90,
_ => _targetFps
};
if (nextPace > currentPace)
{
_dynamicPacedFps = nextPace;
_lastDynamicThrottleTime = now;
_lastDynamicStrainTime = now;
if (_dynamicPacedFps >= _targetFps)
_isDynamicThrottled = false;
Trace.WriteLine($"[PerfGuard] Frame pacing recovered after {FramePacingController.RecoveryStabilizationSeconds:0}s stabilization: Stepped FPS up to {_dynamicPacedFps}");
ApplyFramePacing();
if (_showHardwareAlerts)
{
PostAlert(new HardwareAlertInfo(
$"Frame Pace Restored: Stepped up to {_dynamicPacedFps} FPS",
HardwareAlertSeverity.Info,
Material.Icons.MaterialIconKind.Speedometer,
"#2563EB"));
}
}
}
}
int slowPollSec = Platform.BotControl.InBackground ? 30 : 10;
if ((now - _lastSlowPollUtc).TotalSeconds >= slowPollSec)
{
_lastSlowPollUtc = now;
UpdateIdleBackground();
PollPowerSaveAndMemory();
}
}
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] PeriodicCheck error: {ex.Message}");
}
int nextDelayMs = Platform.BotControl.InBackground ? 15000 : (_isDynamicThrottled ? 1000 : 5000);
_mainHandler?.PostDelayed(PeriodicCheck, nextDelayMs);
}
private int _thermalLevel;
public void OnThermalStatusChanged(int status)
{
_currentThermalStatus = status;
if (_powerManager is not null && OperatingSystem.IsAndroidVersionAtLeast(30))
{
float h = _powerManager.GetThermalHeadroom(10);
if (!float.IsNaN(h))
_currentHeadroom = h;
}
_currentBatteryTemp = ReadBatteryCelsius();
EvaluateThermalThrottle();
}
public void UpdateThermalMetrics(int status, double headroom, double batteryCelsius)
{
_currentThermalStatus = status;
_currentHeadroom = headroom;
_currentBatteryTemp = batteryCelsius;
EvaluateThermalThrottle();
}
private void EvaluateThermalThrottle()
{
int status = _currentThermalStatus;
double battery = _currentBatteryTemp;
bool isCritical = status >= 4 || battery >= 47.0;
bool isModerate = !isCritical && (status >= 2 || battery >= 44.0);
int level = isCritical ? 2 : isModerate ? 1 : (status <= 1 && battery < 42.0) ? 0 : _thermalLevel;
if (level == _thermalLevel)
return;
_thermalLevel = level;
if (isCritical)
{
Trace.WriteLine($"[PerfGuard] CRITICAL Thermal Pressure: status {status}, battery {battery:0.0}°C");
if (_enablePerformanceGuard && _autoThrottleOnOverheat && !_isThermalThrottled)
{
_isThermalThrottled = true;
ApplyFramePacing();
Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand("{\"t\":\"powerSave\",\"on\":true}");
if (_showHardwareAlerts)
{
PostAlert(new HardwareAlertInfo(
$"Phone is hot ({battery:0.0}°C). Slowed down to cool off.",
HardwareAlertSeverity.Critical,
Material.Icons.MaterialIconKind.Fire,
"#DC2626"));
}
}
}
else if (isModerate)
{
Trace.WriteLine($"[PerfGuard] Moderate Thermal Pressure: status {status}, battery {battery:0.0}°C");
if (_showHardwareAlerts && !_isThermalThrottled)
{
PostAlert(new HardwareAlertInfo(
$"Device Warming Up ({battery:0.0}°C) - Moderate Thermal Status",
HardwareAlertSeverity.Warning,
Material.Icons.MaterialIconKind.ThermometerAlert,
"#D97706"));
}
}
else if (status <= 1 && battery < 42.0)
{
if (_isThermalThrottled)
{
_isThermalThrottled = false;
Trace.WriteLine($"[PerfGuard] Thermal pressure subsided ({battery:0.0}°C). Restoring normal pace.");
Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand($"{{\"t\":\"powerSave\",\"on\":{(_isPowerSaveMode ? "true" : "false")}}}");
ApplyFramePacing();
if (_showHardwareAlerts)
{
PostAlert(new HardwareAlertInfo(
$"Device Cooled Down ({battery:0.0}°C). Normal render pacing restored",
HardwareAlertSeverity.Info,
Material.Icons.MaterialIconKind.ThermometerCheck,
"#16A34A"));
}
}
}
}
private void PollPowerSaveAndMemory()
{
bool powerSave = _powerManager?.IsPowerSaveMode ?? _isPowerSaveMode;
if (powerSave != _isPowerSaveMode)
OnPowerSaveModeChanged(powerSave);
if (_activityManager is null || Interlocked.CompareExchange(ref _memoryPollRunning, 1, 0) != 0)
return;
_ = Task.Run(() =>
{
try
{
ActivityManager.MemoryInfo info = new();
_activityManager.GetMemoryInfo(info);
if (info.LowMemory)
{
RaiseMemoryPressure(MemoryPressureLevel.Shed, "LowMemory");
}
else if (info.Threshold > 0 && info.AvailMem < (long)(info.Threshold * 1.15))
{
RaiseMemoryPressure(MemoryPressureLevel.Tight, "LowAvailMem");
}
else if (_memoryPressure > MemoryPressureLevel.Fine
&& DateTime.UtcNow >= _memoryHoldUntilUtc
&& (info.Threshold <= 0 || info.AvailMem >= (long)(info.Threshold * 1.75)))
{
_memoryPressure = (MemoryPressureLevel)((int)_memoryPressure - 1);
_memoryHoldUntilUtc = _memoryPressure > MemoryPressureLevel.Fine
? DateTime.UtcNow.AddSeconds(10)
: DateTime.MinValue;
Trace.WriteLine($"[PerfGuard] Memory pressure eased to {_memoryPressure}");
Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand($"{{\"t\":\"memoryPressure\",\"level\":{(int)_memoryPressure}}}");
}
}
catch { }
finally
{
Interlocked.Exchange(ref _memoryPollRunning, 0);
}
});
}
private void OnPowerSaveModeChanged(bool enabled)
{
if (enabled == _isPowerSaveMode)
return;
_isPowerSaveMode = enabled;
Trace.WriteLine($"[PerfGuard] Battery Saver {(enabled ? "ON" : "OFF")}");
Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand($"{{\"t\":\"powerSave\",\"on\":{(enabled ? "true" : "false")}}}");
global::Android.App.Activity? activity = MainActivity.Current;
activity?.RunOnUiThread(() => PerformanceMode.RefreshActive(activity));
ApplyFramePacing();
}
private void OnMapChanged()
{
CancellationTokenSource nextCts = new();
CancellationTokenSource? prev = Interlocked.Exchange(ref _mapShedCts, nextCts);
try { prev?.Cancel(); prev?.Dispose(); } catch { }
CancellationToken ct = nextCts.Token;
_ = Task.Run(async () =>
{
try
{
await Task.Delay(900, ct).ConfigureAwait(false);
RuffleFlashUtil? util = Ioc.Default.GetService<RuffleFlashUtil>();
util?.PostCommand("{\"t\":\"mapShed\"}");
if (_memoryPressure >= MemoryPressureLevel.Full && (DateTime.UtcNow - _lastGcUtc).TotalSeconds >= 45)
{
_lastGcUtc = DateTime.UtcNow;
util?.TrimCaches();
GC.Collect(1, GCCollectionMode.Optimized, blocking: false);
}
}
catch (global::System.OperationCanceledException) { }
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] Map shed error: {ex.Message}");
}
});
}
public static void OnTrimMemory(TrimMemory level) => Instance.HandleTrimMemory(level);
public static void OnLowMemory() => Instance.RaiseMemoryPressure(MemoryPressureLevel.Shed, "OnLowMemory");
public void HandleTrimMemory(TrimMemory level)
{
Trace.WriteLine($"[PerfGuard] OnTrimMemory received: {level} ({(int)level})");
MemoryPressureLevel? mapped = level switch
{
TrimMemory.RunningModerate or TrimMemory.Background => MemoryPressureLevel.Tight,
TrimMemory.RunningLow or TrimMemory.Moderate => MemoryPressureLevel.Full,
TrimMemory.RunningCritical or TrimMemory.Complete => MemoryPressureLevel.Shed,
_ => null
};
if (mapped is { } incoming)
RaiseMemoryPressure(incoming, level.ToString());
}
public void RaiseMemoryPressure(MemoryPressureLevel incoming, string source)
{
DateTime now = DateTime.UtcNow;
_memoryHoldUntilUtc = now.AddSeconds(30);
bool escalated = incoming > _memoryPressure;
if (escalated)
_memoryPressure = incoming;
if (escalated || (now - _lastPressureCommandUtc).TotalSeconds >= 45)
{
_lastPressureCommandUtc = now;
RuffleFlashUtil? util = Ioc.Default.GetService<RuffleFlashUtil>();
util?.PostCommand($"{{\"t\":\"memoryPressure\",\"level\":{(int)_memoryPressure}}}");
if (_memoryPressure >= MemoryPressureLevel.Full)
util?.TrimCaches();
}
if (_memoryPressure < MemoryPressureLevel.Full)
return;
if (!escalated && (now - _lastPurgeUtc).TotalSeconds < 45)
return;
if (Interlocked.CompareExchange(ref _isTrimMemoryRunning, 1, 0) != 0)
return;
_lastPurgeUtc = now;
bool aggressive = _memoryPressure == MemoryPressureLevel.Shed;
_ = Task.Run(async () =>
{
try
{
Trace.WriteLine($"[PerfGuard] Memory pressure {_memoryPressure} ({source}): shedding caches & triggering async GC");
if (MobileShellView.Instance is { } shell)
{
await Dispatcher.UIThread.InvokeAsync(shell.PurgeTransientViews, DispatcherPriority.Background);
}
if ((DateTime.UtcNow - _lastGcUtc).TotalSeconds >= 45)
{
_lastGcUtc = DateTime.UtcNow;
GC.Collect(aggressive ? 2 : 1, GCCollectionMode.Optimized, blocking: false);
}
}
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] Async GC collect error: {ex.Message}");
}
finally
{
Interlocked.Exchange(ref _isTrimMemoryRunning, 0);
}
MemoryPressurePurged?.Invoke();
if (_showHardwareAlerts && (escalated || (DateTime.UtcNow - _lastMemoryAlertUtc).TotalSeconds >= 45))
{
_lastMemoryAlertUtc = DateTime.UtcNow;
PostAlert(new HardwareAlertInfo(
$"Low Memory Pressure ({source}): Purged caches & freed RAM",
aggressive ? HardwareAlertSeverity.Critical : HardwareAlertSeverity.Warning,
Material.Icons.MaterialIconKind.Memory,
aggressive ? "#DC2626" : "#D97706"));
}
});
}
public MemoryMetrics GetMemoryMetrics()
{
long availBytes = 0;
long totalBytes = 0;
bool lowMem = false;
if (_activityManager is not null)
{
try
{
ActivityManager.MemoryInfo info = new();
_activityManager.GetMemoryInfo(info);
availBytes = info.AvailMem;
totalBytes = info.TotalMem;
lowMem = info.LowMemory;
}
catch { }
}
long managedBytes = GC.GetTotalMemory(false);
long javaHeapBytes = 0;
try
{
Java.Lang.Runtime runtime = Java.Lang.Runtime.GetRuntime();
javaHeapBytes = runtime.TotalMemory() - runtime.FreeMemory();
}
catch { }
long usedBytes = Math.Max(managedBytes + javaHeapBytes, totalBytes - availBytes);
return new MemoryMetrics(usedBytes, availBytes, totalBytes, lowMem);
}
public void ApplyFramePacing()
{
if (PacingDisabled || Platform.FollowerSaver.Active)
return;
int effective = ComputeEffectiveTargetFps();
if (effective <= 0)
{
PerformanceMode.RefreshActive(MainActivity.Current);
FramePacingController.Instance.Stop();
TargetFpsChanged?.Invoke(0);
if (_paceWritten)
{
_paceWritten = false;
try { Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand("{\"t\":\"targetFps\",\"fps\":0}"); }
catch (Exception ex) { Trace.WriteLine($"[PerfGuard] restore frame rate error: {ex.Message}"); }
}
return;
}
_paceWritten = true;
if (Platform.BotControl.InBackground || _isIdleBackground || _isScriptBackground)
FramePacingController.Instance.Stop();
else
FramePacingController.Instance.Start();
TargetFpsChanged?.Invoke(effective);
PerformanceMode.RefreshActive(MainActivity.Current);
try
{
string json = string.Create(CultureInfo.InvariantCulture, $"{{\"t\":\"targetFps\",\"fps\":{effective}}}");
Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand(json);
Trace.WriteLine($"[PerfGuard] Frame pacing applied: effective={effective} (Target={_targetFps}, Guard={_enablePerformanceGuard}, HeatThrottled={_isThermalThrottled}, DynThrottled={_isDynamicThrottled})");
}
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] ApplyFramePacing error: {ex.Message}");
}
}
private void PostAlert(HardwareAlertInfo alert)
{
HardwareAlertTriggered?.Invoke(alert);
try
{
Ioc.Default.GetService<ShellViewModel>()?.PostHardwareAlert(
alert.Message,
alert.Icon,
alert.BrushHex);
}
catch (Exception ex)
{
Trace.WriteLine($"[PerfGuard] PostAlert error: {ex.Message}");
}
}
private static double ReadBatteryCelsius()
{
try
{
using Intent? battery = global::Android.App.Application.Context.RegisterReceiver(null, new IntentFilter(Intent.ActionBatteryChanged));
int tenths = battery?.GetIntExtra(BatteryManager.ExtraTemperature, -1) ?? -1;
return tenths > 0 ? tenths / 10.0 : -1;
}
catch
{
return -1;
}
}
private sealed class ThermalStatusListener : Java.Lang.Object, PowerManager.IOnThermalStatusChangedListener
{
private readonly PerformanceGuard _guard;
public ThermalStatusListener(PerformanceGuard guard) => _guard = guard;
public void OnThermalStatusChanged(ThermalStatus status)
{
_guard.OnThermalStatusChanged((int)status);
}
}
private sealed class PowerSaveReceiver : BroadcastReceiver
{
private readonly PerformanceGuard _guard;
public PowerSaveReceiver(PerformanceGuard guard) => _guard = guard;
public override void OnReceive(Context? context, Intent? intent)
{
bool on = _guard._powerManager?.IsPowerSaveMode ?? false;
_guard.OnPowerSaveModeChanged(on);
}
}
}
