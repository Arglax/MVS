using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Avalonia;
using Avalonia.Android;
namespace MoVibeSkua.Android;
[Activity(
Label = "MVS",
Theme = "@style/MyTheme.NoActionBar",
Icon = "@mipmap/ic_launcher",
RoundIcon = "@mipmap/ic_launcher_round",
MainLauncher = true,
LaunchMode = LaunchMode.SingleTask,
ScreenOrientation = ScreenOrientation.SensorLandscape,
WindowSoftInputMode = SoftInput.AdjustResize,
ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.Density)]
public class MainActivity : AvaloniaMainActivity
{
public static MainActivity? Current { get; private set; }
protected override void OnCreate(Bundle? savedInstanceState)
{
Current = this;
try
{
Platform.AndroidBootstrap.Prepare(this);
if (Platform.Army.IsFirst)
Platform.ScheduledLoginRunner.HandleIntent(Intent, fromColdStart: true);
}
catch (Exception ex)
{
global::Android.Util.Log.Error("MoVibeSkua", "OnCreate setup failed: " + ex);
}
base.OnCreate(savedInstanceState);
if (!Platform.Army.IsFirst && Intent?.GetBooleanExtra(Platform.Army.ExtraStartInBackground, false) == true)
SuppressTransition();
ApplyOrientation();
HideFromScreenReaders();
Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
Services.PerformanceMode.Apply(this);
Services.PerformanceGuard.Instance.Initialize(this);
Input.GamepadService.Instance.Initialize(this);
}
public static bool IsPortraitAllowed()
{
try
{
ISharedPreferences? prefs = global::Android.App.Application.Context.GetSharedPreferences("movibeskua.shell", FileCreationMode.Private);
return prefs?.GetBoolean("gfx.allowPortrait", false) ?? false;
}
catch
{
return false;
}
}
public static void SetAllowPortrait(bool allow)
{
Activity? activity = Current;
if (activity is null)
return;
activity.RunOnUiThread(() =>
{
try
{
activity.RequestedOrientation = allow ? ScreenOrientation.FullUser : ScreenOrientation.SensorLandscape;
}
catch { }
});
}
public void ApplyOrientation()
{
try
{
ScreenOrientation target = IsPortraitAllowed() ? ScreenOrientation.FullUser : ScreenOrientation.SensorLandscape;
if (RequestedOrientation != target)
RequestedOrientation = target;
}
catch { }
}
public double GetVisibleKeyboardHeightDip()
{
try
{
View? decor = Window?.DecorView;
if (decor is null || decor.Height <= 0)
return 0;
float density = Resources?.DisplayMetrics?.Density ?? 1f;
if (density <= 0)
density = 1f;
AndroidX.Core.View.WindowInsetsCompat? insets = AndroidX.Core.View.ViewCompat.GetRootWindowInsets(decor);
if (insets is not null)
{
bool imeVisible = insets.IsVisible(AndroidX.Core.View.WindowInsetsCompat.Type.Ime());
int imeBottom = insets.GetInsets(AndroidX.Core.View.WindowInsetsCompat.Type.Ime()).Bottom;
int navBottom = insets.GetInsets(AndroidX.Core.View.WindowInsetsCompat.Type.NavigationBars()).Bottom;
if (imeVisible && imeBottom > navBottom)
return (imeBottom - navBottom) / density;
if (!imeVisible && OperatingSystem.IsAndroidVersionAtLeast(30))
return 0;
}
global::Android.Graphics.Rect visible = new();
decor.GetWindowVisibleDisplayFrame(visible);
int obscuredPx = decor.Height - visible.Bottom;
return obscuredPx > decor.Height * 0.15 ? obscuredPx / density : 0;
}
catch
{
return 0;
}
}
private void HideFromScreenReaders()
{
DisarmToggleFault();
if (Platform.DevMode.IsOn)
{
System.Diagnostics.Trace.WriteLine("[Access] developer mode: pages stay readable by accessibility apps");
return;
}
void Apply()
{
try
{
if (FindViewById<ViewGroup>(global::Android.Resource.Id.Content) is { } content)
Strip(content);
}
catch (System.Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Access] {ex.Message}");
}
}
Apply();
global::Android.OS.Handler handler = new(global::Android.OS.Looper.MainLooper!);
handler.PostDelayed(Apply, 1500);
handler.PostDelayed(Apply, 6000);
}
private static bool _toggleFaultDisarmed;
private static void DisarmToggleFault()
{
if (_toggleFaultDisarmed)
return;
_toggleFaultDisarmed = true;
try
{
System.Reflection.FieldInfo? field = typeof(AvaloniaView).Assembly
.GetType("Avalonia.Android.Automation.ToggleNodeInfoProvider")
?.GetField("s_checkedProperty", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
if (field is null)
{
System.Diagnostics.Trace.WriteLine("[Access] switch fault not disarmed: Avalonia's field was not found");
return;
}
field.SetValue(null, typeof(System.Exception).GetProperty(nameof(System.Exception.Message)));
System.Diagnostics.Trace.WriteLine("[Access] switch fault disarmed");
}
catch (System.Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Access] switch fault not disarmed: {ex.Message}");
}
}
private static bool _accessLogged;
private static void Strip(View view)
{
if (view.Class?.Name?.Contains("AvaloniaView", System.StringComparison.Ordinal) == true)
{
AndroidX.Core.View.ViewCompat.SetAccessibilityDelegate(view, null);
view.ImportantForAccessibility = ImportantForAccessibility.NoHideDescendants;
if (!_accessLogged)
{
_accessLogged = true;
System.Diagnostics.Trace.WriteLine("[Access] MVS's pages are not offered to accessibility apps (Avalonia fault)");
}
return;
}
if (view is ViewGroup group)
{
for (int i = 0; i < group.ChildCount; i++)
{
if (group.GetChildAt(i) is { } child)
Strip(child);
}
}
}
public override void OnTrimMemory(global::Android.Content.TrimMemory level)
{
base.OnTrimMemory(level);
if (level is global::Android.Content.TrimMemory.RunningCritical or global::Android.Content.TrimMemory.Complete)
Usage.UsageTracker.OnLowMemory();
Services.PerformanceGuard.OnTrimMemory(level);
}
public override void OnLowMemory()
{
base.OnLowMemory();
Usage.UsageTracker.OnLowMemory();
Services.PerformanceGuard.OnLowMemory();
}
private bool _touchOnGame;
private Handler? _handler;
private readonly List<(View View, bool InTouchMode)> _suppressedFocus = new();
public override bool DispatchTouchEvent(MotionEvent? ev)
{
if (ev?.ActionMasked == MotionEventActions.Down)
_touchOnGame = Controls.GameView.Contains(ev.RawX, ev.RawY);
if (!_touchOnGame && ev?.ActionMasked == MotionEventActions.Up)
return DeferTouchUp(ev);
if (!_touchOnGame || Controls.GameView.WebView is not View game)
return base.DispatchTouchEvent(ev);
CollectSuppressedFocusViews(game);
if (_suppressedFocus.Count == 0)
return base.DispatchTouchEvent(ev);
for (int i = 0; i < _suppressedFocus.Count; i++)
_suppressedFocus[i].View.Focusable = false;
try
{
return base.DispatchTouchEvent(ev);
}
finally
{
for (int i = 0; i < _suppressedFocus.Count; i++)
{
(View v, bool inTouchMode) = _suppressedFocus[i];
v.Focusable = true;
v.FocusableInTouchMode = inTouchMode;
}
_suppressedFocus.Clear();
}
}
private void CollectSuppressedFocusViews(View game)
{
_suppressedFocus.Clear();
View? content = FindViewById<View>(global::Android.Resource.Id.Content);
View? host = null;
View? gameBranch = null;
View? cur = game;
while (cur?.Parent is View parent && !ReferenceEquals(parent, content))
{
if (parent.Class?.Name?.Contains("AvaloniaView", StringComparison.Ordinal) == true)
{
host = parent;
gameBranch = cur;
break;
}
if (host is null && parent.Focusable)
{
host = parent;
gameBranch = cur;
}
cur = parent;
}
if (host is null)
return;
if (host.Focusable)
_suppressedFocus.Add((host, host.FocusableInTouchMode));
if (host is ViewGroup group)
{
for (int i = 0; i < group.ChildCount; i++)
{
if (group.GetChildAt(i) is { Focusable: true } child && !ReferenceEquals(child, gameBranch))
_suppressedFocus.Add((child, child.FocusableInTouchMode));
}
}
}
private bool DeferTouchUp(MotionEvent ev)
{
MotionEvent up = MotionEvent.Obtain(ev);
(_handler ??= new Handler(Looper.MainLooper!)).PostAtFrontOfQueue(() =>
{
try
{
if (!IsDestroyed)
base.DispatchTouchEvent(up);
}
finally
{
up.Recycle();
}
});
return true;
}
public override bool DispatchKeyEvent(KeyEvent? e)
{
if (Input.GamepadService.Instance.HandleKeyEvent(e))
return true;
if (e is { IsSystem: false } && !Input.GamepadService.IsGamepadSourceEvent(e)
&& Controls.GameView.WebView is { HasFocus: true } game && game.DispatchKeyEvent(e))
return true;
return base.DispatchKeyEvent(e);
}
public override bool DispatchGenericMotionEvent(MotionEvent? ev)
{
if (Input.GamepadService.Instance.HandleGenericMotionEvent(ev))
return true;
return base.DispatchGenericMotionEvent(ev);
}
protected override void OnNewIntent(Intent? intent)
{
base.OnNewIntent(intent);
Intent = intent;
if (Platform.Army.IsFirst)
Platform.ScheduledLoginRunner.HandleIntent(intent, fromColdStart: false);
else
HandleBackgroundStartIntent(intent);
}
private void SuppressTransition()
{
try
{
#pragma warning disable CA1422
OverridePendingTransition(0, 0);
#pragma warning restore CA1422
}
catch { }
}
private void HandleBackgroundStartIntent(Intent? intent)
{
if (Platform.Army.IsFirst || intent?.GetBooleanExtra(Platform.Army.ExtraStartInBackground, false) != true)
return;
bool fresh = Platform.Army.IsFreshBackgroundStart(intent);
intent.RemoveExtra(Platform.Army.ExtraStartInBackground);
if (!fresh)
{
System.Diagnostics.Trace.WriteLine($"[Army] client {Platform.Army.Slot} old background start ignored");
return;
}
int returnToSlot = intent.GetIntExtra(Platform.Army.ExtraReturnToSlot, 1);
SuppressTransition();
Platform.ArmyRunAll.MarkStartingInBackground();
const long MaxWaitMs = 3000;
long startedAt = SystemClock.ElapsedRealtime();
Handler handler = _handler ??= new Handler(Looper.MainLooper!);
void ReturnWhenReady()
{
try
{
if (IsDestroyed || IsFinishing)
return;
bool ready = Controls.GameView.WebView is { IsAttachedToWindow: true };
long waited = SystemClock.ElapsedRealtime() - startedAt;
if (!ready && waited < MaxWaitMs)
{
handler.PostDelayed(ReturnWhenReady, 150);
return;
}
if (!ready)
System.Diagnostics.Trace.WriteLine($"[Army] client {Platform.Army.Slot} game view not attached after {waited} ms; returning to client {returnToSlot} anyway");
Platform.Army.OpenNoAnim(this, returnToSlot);
SuppressTransition();
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Army] return to client {returnToSlot} failed: {ex.Message}");
}
}
handler.PostDelayed(ReturnWhenReady, 400);
}
protected override void OnResume()
{
base.OnResume();
ApplyOrientation();
Controls.GameView.Resume();
Input.GamepadService.Instance.SetForeground(true);
Services.AudioFocusWatcher.OnForegroundChanged(true);
Usage.UsageTracker.OnForeground();
Diagnostics.RunNotifier.OnScreen();
Platform.HibernationGuard.Refresh();
try
{
if (Platform.Army.IsFirst)
{
Platform.ScheduledLoginScheduler.EnsureArmed(this);
if (Platform.KeepAliveService.StartupDone && !Platform.KeepAliveService.IsRunning)
Platform.KeepAliveService.Start(this);
}
else
{
Platform.KeepAliveService.Hold(this, Platform.Army.Slot);
HandleBackgroundStartIntent(Intent);
}
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[KeepAlive] OnResume re-arm failed: {ex.Message}");
}
}
protected override void OnStop()
{
Services.FramePacingController.Instance.Stop();
Platform.BotControl.SetInBackground(true);
Platform.ArmyMemory.OnBackground();
base.OnStop();
}
protected override void OnStart()
{
base.OnStart();
Platform.BotControl.SetInBackground(false);
Platform.ArmyMemory.OnForeground();
Services.PerformanceGuard.Instance.ApplyFramePacing();
Platform.Headless.Reassert();
Services.RamBoost.AutoBoostOnForeground();
}
protected override void OnPause()
{
Input.GamepadService.Instance.SetForeground(false);
Controls.GameView.ReleaseKeys();
Services.AudioFocusWatcher.OnForegroundChanged(false);
Usage.UsageTracker.OnBackground();
base.OnPause();
}
protected override void OnDestroy()
{
if (Current == this)
{
Input.GamepadService.Instance.Shutdown();
Current = null;
}
try
{
if (IsFinishing && !Platform.Army.IsFirst)
Platform.KeepAliveService.Release(this, Platform.Army.Slot);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[App] OnDestroy cleanup failed: {ex.Message}");
}
base.OnDestroy();
}
}
