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
private static long _lastModeSetTick;
public static float CurrentDisplayRefreshRateHz { get; private set; }
public static float MaxSupportedRefreshRateHz { get; private set; }
public static float GetMaxSupportedRefreshRateHz()
{
if (MaxSupportedRefreshRateHz >= 59f)
return MaxSupportedRefreshRateHz;
try
{
Activity? activity = MainActivity.Current;
Display? display = activity is null
? null
: (OperatingSystem.IsAndroidVersionAtLeast(30) ? activity.Display : activity.WindowManager?.DefaultDisplay);
if (display is not null)
{
Display.Mode? current = display.GetMode();
float maxHz = display.GetSupportedModes()?
.Where(m => current is null || (m.PhysicalWidth == current.PhysicalWidth && m.PhysicalHeight == current.PhysicalHeight))
.Select(m => m.RefreshRate)
.DefaultIfEmpty(current?.RefreshRate ?? 60f)
.Max() ?? 60f;
if (maxHz > 0f)
MaxSupportedRefreshRateHz = maxHz;
return maxHz;
}
}
catch { }
return MaxSupportedRefreshRateHz > 0f ? MaxSupportedRefreshRateHz : 60f;
}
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
if (!activity.RunOnUiThreadIfNeeded(() => RefreshActiveCore(activity)))
RefreshActiveCore(activity);
}
private static bool RunOnUiThreadIfNeeded(this Activity activity, Action action)
{
if (Looper.MyLooper() == Looper.MainLooper)
return false;
activity.RunOnUiThread(action);
return true;
}
private static void RefreshActiveCore(Activity activity)
{
if (Platform.BotControl.InBackground)
return;
try
{
bool lowest = Platform.BotControl.BotOnly || PerformanceGuard.Instance.IsPowerSaveMode;
int effective = PerformanceGuard.EffectiveTargetFps;
PreferRefreshRate(activity, lowest, effective);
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
if (Platform.BotControl.InBackground)
return;
try
{
PreferRefreshRate(activity, lowest: low || PerformanceGuard.Instance.IsPowerSaveMode, targetFps: PerformanceGuard.EffectiveTargetFps);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Perf] refresh rate: {ex.Message}");
}
}
private static void PreferRefreshRate(Activity activity, bool lowest, int targetFps = 0)
{
Display? display = OperatingSystem.IsAndroidVersionAtLeast(30) ? activity.Display : activity.WindowManager?.DefaultDisplay;
Window? window = activity.Window;
if (display is null || window is null)
return;
Display.Mode? current = display.GetMode();
if (current is not null)
CurrentDisplayRefreshRateHz = current.RefreshRate;
Display.Mode[]? modes = display.GetSupportedModes()?
.Where(m => current is null || (m.PhysicalWidth == current.PhysicalWidth && m.PhysicalHeight == current.PhysicalHeight))
.ToArray();
if (modes is null || modes.Length == 0)
return;
MaxSupportedRefreshRateHz = modes.Max(m => m.RefreshRate);
Display.Mode? FindNear(float hz) => modes
.Where(m => Math.Abs(m.RefreshRate - hz) <= 1.5f)
.OrderBy(m => Math.Abs(m.RefreshRate - hz))
.FirstOrDefault();
Display.Mode? best;
if (lowest)
{
best = modes.Where(m => m.RefreshRate >= 59f).OrderBy(m => m.RefreshRate).FirstOrDefault()
?? modes.OrderByDescending(m => m.RefreshRate).FirstOrDefault();
}
else if (targetFps == 30)
{
best = FindNear(60f) ?? FindNear(30f) ?? FindNear(120f)
?? modes.Where(m => m.RefreshRate >= 59f).OrderBy(m => m.RefreshRate).FirstOrDefault();
}
else if (targetFps == 45)
{
best = FindNear(90f) ?? FindNear(120f)
?? modes.Where(m => m.RefreshRate >= 59f).OrderByDescending(m => m.RefreshRate).FirstOrDefault();
}
else if (targetFps == 60)
{
best = FindNear(60f) ?? FindNear(120f)
?? modes.Where(m => m.RefreshRate >= 59f && Math.Abs(m.RefreshRate - 90f) > 1.5f).OrderByDescending(m => m.RefreshRate).FirstOrDefault()
?? modes.OrderByDescending(m => m.RefreshRate).FirstOrDefault();
}
else if (targetFps >= 90)
{
best = FindNear(90f) ?? FindNear(120f)
?? modes.Where(m => m.RefreshRate >= 89f).OrderBy(m => m.RefreshRate).FirstOrDefault()
?? modes.OrderByDescending(m => m.RefreshRate).FirstOrDefault();
}
else
{
best = modes.OrderByDescending(m => m.RefreshRate).FirstOrDefault();
}
if (best is null)
return;
CurrentDisplayRefreshRateHz = best.RefreshRate;
WindowManagerLayoutParams attrs = window.Attributes!;
if (attrs.PreferredDisplayModeId == best.ModeId && Math.Abs(attrs.PreferredRefreshRate - best.RefreshRate) < 0.5f)
return;
_lastModeSetTick = System.Environment.TickCount64;
attrs.PreferredDisplayModeId = best.ModeId;
attrs.PreferredRefreshRate = best.RefreshRate;
window.Attributes = attrs;
System.Diagnostics.Trace.WriteLine($"[Perf] display mode {best.ModeId}: {best.PhysicalWidth}x{best.PhysicalHeight} @ {best.RefreshRate:0} Hz (targetFps={targetFps})");
}
private sealed class DisplayListener : Java.Lang.Object, DisplayManager.IDisplayListener
{
public void OnDisplayAdded(int displayId) { }
public void OnDisplayChanged(int displayId)
{
if (System.Environment.TickCount64 - _lastModeSetTick < 500)
return;
Activity? activity = MainActivity.Current;
if (activity is null)
return;
activity.RunOnUiThread(() => RefreshActive(activity));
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
