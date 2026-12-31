using System;
using System.Collections.Generic;
using System.Globalization;
using Android.Content;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.ViewModels;
public partial class GraphicsViewModel : ObservableObject
{
public record Choice(string Label, string Value);
public static readonly IReadOnlyList<Choice> Resolutions = new[]
{
new Choice("Battery (1x)", "1"),
new Choice("Balanced (1.5x)", "1.5"),
new Choice("Sharp (2x)", "2"),
new Choice("Native screen", "0"),
new Choice("Ultra (supersampled)", "-1.2")
};
public static readonly IReadOnlyList<Choice> AntiAliasing = new[]
{
new Choice("Game setting", ""),
new Choice("Off (fastest)", "LOW"),
new Choice("2x", "MEDIUM"),
new Choice("4x", "HIGH"),
new Choice("8x (best)", "8X8")
};
public static readonly IReadOnlyList<Choice> ColourStyles = new[]
{
new Choice("Natural", "natural"),
new Choice("Vivid", "vivid"),
new Choice("Cinematic", "cinematic"),
new Choice("Bright", "bright")
};
public static IReadOnlyList<Choice> BuildTargetFpsOptions()
{
var list = new List<Choice>
{
new Choice("Game decides (AQW's Max FPS option)", "0"),
new Choice("30 FPS (power saver)", "30"),
new Choice("45 FPS (balanced)", "45"),
new Choice("60 FPS (smooth)", "60")
};
if (Services.PerformanceMode.GetMaxSupportedRefreshRateHz() >= 89f)
list.Add(new Choice("90 FPS (high refresh)", "90"));
return list;
}
public static readonly IReadOnlyList<Choice> TargetFpsOptions = new[]
{
new Choice("Game decides (AQW's Max FPS option)", "0"),
new Choice("30 FPS (power saver)", "30"),
new Choice("45 FPS (balanced)", "45"),
new Choice("60 FPS (smooth)", "60"),
new Choice("90 FPS (high refresh)", "90")
};
private readonly IReadOnlyList<Choice> _targetFpsChoices;
private const string PrefsName = "movibeskua.shell";
private readonly ISharedPreferences _prefs;
private bool _loading;
public GraphicsViewModel()
{
_prefs = global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private)!;
_loading = true;
Platform.DeviceProfile device = Platform.DeviceProfile.Current;
Resolution = Find(Resolutions, _prefs.GetString("gfx.dpr", device.DefaultResolution));
AntiAlias = Find(AntiAliasing, _prefs.GetString("gfx.quality", device.DefaultAntiAlias));
ColourStyle = Find(ColourStyles, _prefs.GetString("gfx.filter", "natural"));
ShowFps = _prefs.GetBoolean("gfx.fps", true);
AutoSmooth = _prefs.GetBoolean("gfx.auto", true);
HeatWarnings = _prefs.GetBoolean("gfx.heat", true);
SmoothMotion = _prefs.GetBoolean("gfx.smooth", device.DefaultSmoothMotion);
AllowPortrait = _prefs.GetBoolean("gfx.allowPortrait", false);
_targetFpsChoices = BuildTargetFpsOptions();
Services.PerformanceGuard guard = Services.PerformanceGuard.Instance;
EnablePerformanceGuard = guard.EnablePerformanceGuard;
int savedFps = guard.TargetFps == 48 ? 45 : guard.TargetFps;
if (savedFps >= 90 && Services.PerformanceMode.GetMaxSupportedRefreshRateHz() < 89f)
savedFps = 60;
TargetFps = Find(_targetFpsChoices, savedFps.ToString(CultureInfo.InvariantCulture));
AutoThrottleOnOverheat = guard.AutoThrottleOnOverheat;
ShowHardwareAlerts = guard.ShowHardwareAlerts;
AutoRamBoost = Services.RamBoost.AutoBoost;
_loading = false;
Platform.HibernationGuard.Changed += () => Dispatcher.UIThread.Post(RefreshHibernationStatus);
RefreshTelemetry();
RefreshHibernationStatus();
if (Ioc.Default.GetService<ShellViewModel>() is { } shell)
{
shell.PropertyChanged += (_, e) =>
{
if (e.PropertyName == nameof(ShellViewModel.CurrentPage) && shell.CurrentPage?.Key == "Graphics")
{
RefreshTelemetry();
RefreshHibernationStatus();
}
};
}
_telemetryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
_telemetryTimer.Tick += (_, _) =>
{
if (!Platform.BotControl.InBackground && Ioc.Default.GetService<ShellViewModel>()?.CurrentPage?.Key == "Graphics")
RefreshTelemetry();
};
_telemetryTimer.Start();
}
public IReadOnlyList<Choice> ResolutionChoices => Resolutions;
public IReadOnlyList<Choice> AntiAliasChoices => AntiAliasing;
public IReadOnlyList<Choice> ColourChoices => ColourStyles;
public IReadOnlyList<Choice> TargetFpsChoices => _targetFpsChoices;
[ObservableProperty]
private bool _enablePerformanceGuard;
[ObservableProperty]
private Choice _targetFps = TargetFpsOptions[0];
[ObservableProperty]
private bool _autoThrottleOnOverheat;
[ObservableProperty]
private bool _showHardwareAlerts;
[ObservableProperty]
private string _liveThermalStatus = "Normal";
[ObservableProperty]
private string _liveMemoryStatus = "Checking...";
[ObservableProperty]
private string _liveDataStatus = "Checking...";
private double _lastDataMb = -1;
private long _lastDataAt;
[ObservableProperty]
private string _livePacingStatus = "30 FPS locked";
[ObservableProperty]
private string _liveCacheStatus = "0.0 MB cached";
[ObservableProperty]
private string _cacheActionFeedback = string.Empty;
[ObservableProperty]
private string _hibernationStatus = "Checking...";
[ObservableProperty]
private bool _hibernationActionVisible;
private DispatcherTimer? _telemetryTimer;
[ObservableProperty]
private Choice _resolution;
[ObservableProperty]
private Choice _antiAlias;
[ObservableProperty]
private Choice _colourStyle;
[ObservableProperty]
private bool _showFps;
[ObservableProperty]
private bool _autoSmooth;
[ObservableProperty]
private bool _heatWarnings;
[ObservableProperty]
private bool _smoothMotion;
[ObservableProperty]
private bool _allowPortrait;
public IScriptOption Options => Ioc.Default.GetRequiredService<IScriptOption>();
partial void OnResolutionChanged(Choice value) => Changed("gfxResolution");
partial void OnAntiAliasChanged(Choice value) => Changed("gfxAntiAlias");
partial void OnColourStyleChanged(Choice value) => Changed("gfxColourStyle");
partial void OnShowFpsChanged(bool value) => Changed("gfxShowFps", value);
partial void OnAutoSmoothChanged(bool value) => Changed("gfxAutoSmooth", value);
partial void OnHeatWarningsChanged(bool value) => Changed("gfxHeatWarnings", value);
partial void OnSmoothMotionChanged(bool value) => Changed("gfxSmoothMotion", value);
partial void OnAllowPortraitChanged(bool value)
{
if (_loading)
return;
_prefs.Edit()!.PutBoolean("gfx.allowPortrait", value)!.Apply();
MainActivity.SetAllowPortrait(value);
}
partial void OnEnablePerformanceGuardChanged(bool value)
{
if (_loading) return;
Usage.UsageTracker.Toggle("gfxPerfGuard", value);
Services.PerformanceGuard.Instance.EnablePerformanceGuard = value;
RefreshTelemetry();
}
partial void OnTargetFpsChanged(Choice value)
{
if (_loading) return;
Usage.UsageTracker.Feature("gfxTargetFps");
if (int.TryParse(value.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int fps))
Services.PerformanceGuard.Instance.TargetFps = fps;
Platform.ArmyGlobal.GraphicsChanged(this);
RefreshTelemetry();
}
partial void OnAutoThrottleOnOverheatChanged(bool value)
{
if (_loading) return;
Usage.UsageTracker.Toggle("gfxAutoThrottle", value);
Services.PerformanceGuard.Instance.AutoThrottleOnOverheat = value;
RefreshTelemetry();
}
partial void OnShowHardwareAlertsChanged(bool value)
{
if (_loading) return;
Usage.UsageTracker.Toggle("gfxHardwareAlerts", value);
Services.PerformanceGuard.Instance.ShowHardwareAlerts = value;
}
[ObservableProperty]
private bool _autoRamBoost;
[ObservableProperty]
private string _ramBoostStatus = "Not run yet.";
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(BoostRamCommand))]
private bool _ramBoosting;
partial void OnAutoRamBoostChanged(bool value)
{
if (_loading) return;
Usage.UsageTracker.Toggle("gfxAutoRamBoost", value);
if (value && !_prefs.GetBoolean("ram.autoWarned", false))
{
Views.RamBoostDialogs.ShowAutoBoostWarning(keep => Dispatcher.UIThread.Post(() =>
{
_prefs.Edit()!.PutBoolean("ram.autoWarned", keep)!.Apply();
Services.RamBoost.AutoBoost = keep;
_loading = true;
AutoRamBoost = keep;
_loading = false;
}));
return;
}
Services.RamBoost.AutoBoost = value;
}
private bool CanBoostRam() => !RamBoosting;
[RelayCommand(CanExecute = nameof(CanBoostRam))]
private async System.Threading.Tasks.Task BoostRam()
{
Usage.UsageTracker.Feature("gfxRamBoost");
RamBoosting = true;
RamBoostStatus = "Freeing RAM...";
try
{
Services.RamBoostResult? result = await Services.RamBoost.BoostAsync();
if (result is { } r)
{
long gained = Math.Max(0, r.AvailAfterMb - r.AvailBeforeMb);
RamBoostStatus = string.Create(CultureInfo.InvariantCulture,
$"{r.AvailBeforeMb} MB free before → {r.AvailAfterMb} MB after (+{gained} MB) of {r.TotalMb} MB · {r.AppsTrimmed} apps {(r.UsedShizuku ? "force stopped" : "asked to close")}{(r.LowMemory ? " · phone still low on memory" : "")}");
Views.RamBoostDialogs.ShowResult(r, RamBoostStatus);
}
else
RamBoostStatus = "A boost is already running.";
}
catch (Exception e)
{
RamBoostStatus = "Boost failed: " + e.Message;
}
finally
{
RamBoosting = false;
RefreshTelemetry();
}
}
public void RefreshTelemetry()
{
Services.PerformanceGuard guard = Services.PerformanceGuard.Instance;
int effective = Services.PerformanceGuard.EffectiveTargetFps;
string extra = guard.IsPowerSaveMode ? " · Battery Saver" : guard.IsIdleBackground ? " · Idle BG" : "";
if (!guard.EnablePerformanceGuard)
LivePacingStatus = "Disabled (Unlimited)" + extra;
else if (guard.IsThermalThrottled)
LivePacingStatus = $"Throttled to {effective} FPS (Thermal Guard){extra}";
else if (guard.IsDynamicThrottled)
LivePacingStatus = $"Dynamic Stepped to {effective} FPS (Strain Guard){extra}";
else
LivePacingStatus = (effective > 0 ? $"Locked: {effective} FPS" : "Unlimited") + extra;
int status = guard.CurrentThermalStatus;
double battery = guard.CurrentBatteryTemp;
string statusStr = status switch
{
0 => "None (Cool)",
1 => "Light",
2 => "Moderate",
3 => "Severe",
4 => "Critical (Throttled)",
5 => "Emergency",
6 => "Shutdown",
_ => "Normal"
};
LiveThermalStatus = battery > 0 ? $"{statusStr} ({battery:0.0}°C)" : statusStr;
Services.MemoryMetrics mem = guard.GetMemoryMetrics();
string pressureTag = guard.MemoryPressure > Services.MemoryPressureLevel.Fine
? $" · Pressure: {guard.MemoryPressure}"
: string.Empty;
LiveMemoryStatus = $"{mem.UsedMb:0} MB used / {mem.AvailableMb:0} MB free (Total: {mem.TotalMb:0} MB){pressureTag}";
double cacheMb = (Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleHost>()?.GetGameCacheSizeBytes() ?? 0) / (1024.0 * 1024.0);
LiveCacheStatus = string.Create(CultureInfo.InvariantCulture, $"{cacheMb:0.0} MB cached");
double totalMb = Skua.Flash.Ruffle.NetMeter.TotalMb;
long now = System.Diagnostics.Stopwatch.GetTimestamp();
double seconds = _lastDataMb < 0 ? 0 : (now - _lastDataAt) / (double)System.Diagnostics.Stopwatch.Frequency;
double kbPerSecond = seconds > 0.5 ? Math.Max(0, totalMb - _lastDataMb) * 1024 / seconds : 0;
_lastDataMb = totalMb;
_lastDataAt = now;
string rate = kbPerSecond >= 1024
? (kbPerSecond / 1024).ToString("0.0", CultureInfo.InvariantCulture) + " MB/s"
: kbPerSecond.ToString("0", CultureInfo.InvariantCulture) + " KB/s";
LiveDataStatus = string.Create(CultureInfo.InvariantCulture,
$"{rate} now · {Skua.Flash.Ruffle.NetMeter.LastMinuteMb:0.0} MB last minute · {totalMb:0.0} MB since start");
}
private void RefreshHibernationStatus()
{
HibernationStatus = Platform.HibernationGuard.StatusSummary();
HibernationActionVisible = Platform.HibernationGuard.IsSupported;
}
[RelayCommand]
private void OpenHibernationSettings() => Platform.HibernationGuard.OpenSettings();
[RelayCommand]
private void ClearGameCache()
{
try
{
Skua.Flash.Ruffle.RuffleHost? host = Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleHost>();
long beforeBytes = host?.GetGameCacheSizeBytes() ?? 0;
int removed = host?.ClearGameCache() ?? 0;
Controls.GameView.ClearCache();
double clearedMb = beforeBytes / (1024.0 * 1024.0);
CacheActionFeedback = removed > 0
? string.Create(CultureInfo.InvariantCulture, $"Cleared {removed} files ({clearedMb:0.0} MB) + WebView cache")
: "Cleared WebView cache";
RefreshTelemetry();
}
catch (Exception ex)
{
CacheActionFeedback = $"Clear cache failed: {ex.Message}";
}
}
[RelayCommand]
private void ApplyPreset(string preset)
{
Usage.UsageTracker.Feature(preset switch
{
"battery" => "gfxPresetBattery",
"balanced" => "gfxPresetBalanced",
"ultra" => "gfxPresetUltra",
_ => "gfxPresetQuality"
});
_loading = true;
(string dpr, string quality, string filter) = preset switch
{
"battery" => ("1", "LOW", "natural"),
"balanced" => ("1.5", "MEDIUM", "natural"),
"ultra" => ("-1.2", "8X8", "vivid"),
_ => ("0", "HIGH", "natural")
};
Resolution = Find(Resolutions, dpr);
AntiAlias = Find(AntiAliasing, quality);
ColourStyle = Find(ColourStyles, filter);
_loading = false;
Changed();
}
[RelayCommand]
private void ResetGraphics()
{
System.Diagnostics.Trace.WriteLine("[Graphics] reset asked");
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand("{\"t\":\"resetGraphics\"}");
Platform.DeviceProfile device = Platform.DeviceProfile.Current;
_loading = true;
Resolution = Find(Resolutions, device.DefaultResolution);
AntiAlias = Find(AntiAliasing, device.DefaultAntiAlias);
_loading = false;
Changed();
_prefs.Edit()!.Remove("gfx.dpr")!.Remove("gfx.quality")!.Apply();
}
private void Changed(string feature, bool? on = null)
{
if (_loading)
return;
if (on is { } value)
Usage.UsageTracker.Toggle(feature, value);
else
Usage.UsageTracker.Feature(feature);
Changed();
}
private void Changed()
{
if (_loading)
return;
_prefs.Edit()!
.PutString("gfx.dpr", Resolution.Value)!
.PutString("gfx.quality", AntiAlias.Value)!
.PutString("gfx.filter", ColourStyle.Value)!
.PutBoolean("gfx.fps", ShowFps)!
.PutBoolean("gfx.auto", AutoSmooth)!
.PutBoolean("gfx.heat", HeatWarnings)!
.PutBoolean("gfx.smooth", SmoothMotion)!
.PutBoolean("gfx.allowPortrait", AllowPortrait)!
.Apply();
Apply();
Platform.ArmyGlobal.GraphicsChanged(this);
}
public void ApplyGlobal(Platform.ArmyGlobal.Settings g)
{
_loading = true;
if (g.Dpr is not null) Resolution = Find(Resolutions, g.Dpr);
if (g.Quality is not null) AntiAlias = Find(AntiAliasing, g.Quality);
if (g.Filter is not null) ColourStyle = Find(ColourStyles, g.Filter);
if (g.TargetFps is { } fps)
{
TargetFps = Find(TargetFpsOptions, fps.ToString(CultureInfo.InvariantCulture));
Services.PerformanceGuard.Instance.TargetFps = fps;
}
_loading = false;
Changed();
}
public void Apply()
{
if (Resolution is null || AntiAlias is null || ColourStyle is null)
return;
string json = string.Create(CultureInfo.InvariantCulture,
$"{{\"t\":\"graphics\",\"dpr\":{double.Parse(Resolution.Value, CultureInfo.InvariantCulture)},\"quality\":\"{AntiAlias.Value}\",\"filter\":\"{ColourStyle.Value}\",\"fps\":{B(ShowFps)},\"auto\":{B(AutoSmooth)},\"heat\":{B(HeatWarnings)},\"smooth\":{(SmoothMotion ? 60 : 0)},\"dev\":{B(Platform.DevMode.IsOn)}}}");
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand(json);
}
private static string B(bool value) => value ? "true" : "false";
public static double StartupPixelRatio()
{
ISharedPreferences? prefs = global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
Platform.DeviceProfile device = Platform.DeviceProfile.Current;
string value = prefs?.GetString("gfx.dpr", device.DefaultResolution) ?? device.DefaultResolution;
return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double ratio) && ratio > 0 ? ratio : device.StartupPixelRatio;
}
private static Choice Find(IReadOnlyList<Choice> choices, string? value)
{
foreach (Choice choice in choices)
{
if (choice.Value == value)
return choice;
}
return choices[0];
}
}
