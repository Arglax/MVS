using System;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Hardware.Display;
using Android.OS;
using Android.Views;
namespace MoVibeSkua.Android.Services;
public static class PerformanceMode
{
public const double CoolDownAt = 47.0;
public const double FullSpeedBelow = 45.0;
private static bool _sustained;
private static DisplayManager? _displayManager;
private static DisplayListener? _displayListener;
public static float CurrentDisplayRefreshRateHz { get; private set; }
public static void Apply(Activity activity)
{
RefreshActive(activity);
RegisterDisplayListener(activity);
try
{
if (OperatingSystem.IsAndroidVersionAtLeast(33)
&& activity.GetSystemService(Context.GameService) is GameManager games)
{
games.SetGameState(new GameState(false, (int)GameStateMode.GameplayInterruptible));
System.Diagnostics.Trace.WriteLine($"[Perf] game mode {games.GameMode}");
}
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Perf] game state: {ex.Message}");
}
}
public static void RefreshActive(Activity? activity)
{
if (activity is null)
return;
try
{
bool lowest = Platform.BotControl.BotOnly || PerformanceGuard.Instance.IsPowerSaveMode;
PreferRefreshRate(activity, lowest);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Perf] refresh rate: {ex.Message}");
}
}
private static void RegisterDisplayListener(Activity activity)
{
if (_displayListener is not null)
return;
try
{
Context app = activity.ApplicationContext ?? activity;
if (app.GetSystemService(Context.DisplayService) is DisplayManager dm)
{
_displayManager = dm;
_displayListener = new DisplayListener();
dm.RegisterDisplayListener(_displayListener, new Handler(Looper.MainLooper!));
}
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Perf] display listener: {ex.Message}");
}
}
public static void SetLowRefresh(Activity activity, bool low)
{
try
{
PreferRefreshRate(activity, lowest: low || PerformanceGuard.Instance.IsPowerSaveMode);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Perf] refresh rate: {ex.Message}");
}
}
private static void PreferRefreshRate(Activity activity, bool lowest)
{
Display? display = OperatingSystem.IsAndroidVersionAtLeast(30) ? activity.Display : activity.WindowManager?.DefaultDisplay;
Window? window = activity.Window;
if (display is null || window is null)
return;
Display.Mode? current = display.GetMode();
if (current is not null)
CurrentDisplayRefreshRateHz = current.RefreshRate;
Display.Mode? best = display.GetSupportedModes()?
.Where(m => current is null || (m.PhysicalWidth == current.PhysicalWidth && m.PhysicalHeight == current.PhysicalHeight))
.Where(m => !lowest || m.RefreshRate >= 59f)
.OrderBy(m => lowest ? m.RefreshRate : -m.RefreshRate)
.FirstOrDefault();
if (best is null)
return;
CurrentDisplayRefreshRateHz = best.RefreshRate;
WindowManagerLayoutParams attrs = window.Attributes!;
attrs.PreferredDisplayModeId = best.ModeId;
attrs.PreferredRefreshRate = best.RefreshRate;
window.Attributes = attrs;
System.Diagnostics.Trace.WriteLine($"[Perf] display mode {best.ModeId}: {best.PhysicalWidth}x{best.PhysicalHeight} @ {best.RefreshRate:0} Hz");
}
private sealed class DisplayListener : Java.Lang.Object, DisplayManager.IDisplayListener
{
public void OnDisplayAdded(int displayId) { }
public void OnDisplayChanged(int displayId)
{
Activity? activity = MainActivity.Current;
if (activity is null)
return;
activity.RunOnUiThread(() =>
{
RefreshActive(activity);
FramePacingController.Instance.ApplyWindowRefreshRate();
});
}
public void OnDisplayRemoved(int displayId) { }
}
public static void OnTemperature(double batteryCelsius, int thermalStatus)
{
bool hot = batteryCelsius >= CoolDownAt || thermalStatus >= 3;
bool cool = batteryCelsius < FullSpeedBelow && thermalStatus < 3;
bool want = _sustained ? !cool : hot;
if (want == _sustained)
return;
Activity? activity = MainActivity.Current;
if (activity is null)
return;
activity.RunOnUiThread(() =>
{
try
{
if (activity.GetSystemService(global::Android.Content.Context.PowerService) is PowerManager power
&& power.IsSustainedPerformanceModeSupported)
{
activity.Window?.SetSustainedPerformanceMode(want);
}
_sustained = want;
System.Diagnostics.Trace.WriteLine($"[Perf] {(want ? "cool-down" : "full speed")} mode at {batteryCelsius:0.0} C (status {thermalStatus})");
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Perf] sustained mode: {ex.Message}");
}
});
}
}
