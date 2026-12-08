using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using MoVibeSkua.Android.Views;
using Activity = Android.App.Activity;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
public static class HibernationGuard
{
private const string PrefsName = "movibeskua.shell";
private const string KeyDismissed = "hibernation.dismissed";
private static int _promptedThisSession;
private static int _showingPrompt;
public static event Action? Changed;
public static bool IsSupported => OperatingSystem.IsAndroidVersionAtLeast(30);
public static bool IsDismissed
{
get
{
try
{
return global::Android.App.Application.Context
.GetSharedPreferences(PrefsName, FileCreationMode.Private)
?.GetBoolean(KeyDismissed, false) ?? false;
}
catch
{
return false;
}
}
set
{
try
{
global::Android.App.Application.Context
.GetSharedPreferences(PrefsName, FileCreationMode.Private)
?.Edit()?.PutBoolean(KeyDismissed, value)?.Commit();
Changed?.Invoke();
}
catch
{
}
}
}
public static bool IsWhitelisted(Context? context = null)
{
if (!OperatingSystem.IsAndroidVersionAtLeast(30))
return true;
try
{
Context ctx = context ?? global::Android.App.Application.Context;
return ctx.PackageManager?.IsAutoRevokeWhitelisted ?? true;
}
catch (Exception ex)
{
Trace.WriteLine($"[Hibernation] status check failed: {ex.Message}");
return true;
}
}
public static string StatusSummary(Context? context = null)
{
if (!IsSupported)
return "Not required on Android 10 or older";
return IsWhitelisted(context)
? "Disabled (MVS stays awake in background)"
: "Enabled — Android may hibernate MVS & halt Scheduled Login or background scripts";
}
public static void Refresh()
{
try
{
Changed?.Invoke();
}
catch
{
}
}
public static void OpenSettings(Context? context = null)
{
Context ctx = MainActivity.Current ?? context ?? global::Android.App.Application.Context;
string pkg = ctx.PackageName ?? "com.arglax.movibeskua";
global::Android.Net.Uri? packageUri = global::Android.Net.Uri.FromParts("package", pkg, null);
if (OperatingSystem.IsAndroidVersionAtLeast(30))
{
try
{
Intent autoRevoke = new(Intent.ActionAutoRevokePermissions, packageUri);
if (ctx is not Activity)
autoRevoke.AddFlags(ActivityFlags.NewTask);
if (autoRevoke.ResolveActivity(ctx.PackageManager!) is not null)
{
ctx.StartActivity(autoRevoke);
return;
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Hibernation] auto-revoke intent failed, falling back to app details: {ex.Message}");
}
}
try
{
Intent appDetails = new(global::Android.Provider.Settings.ActionApplicationDetailsSettings, packageUri);
if (ctx is not Activity)
appDetails.AddFlags(ActivityFlags.NewTask);
ctx.StartActivity(appDetails);
}
catch (Exception ex)
{
Trace.WriteLine($"[Hibernation] app details intent failed: {ex.Message}");
}
}
public static void PromptIfNeededWhenReady()
{
if (!Army.IsFirst || !IsSupported || IsDismissed || IsWhitelisted() || ScheduledLoginRunner.IsScheduledLaunch)
return;
if (Interlocked.CompareExchange(ref _promptedThisSession, 1, 0) != 0)
return;
_ = Task.Run(async () =>
{
try
{
for (int i = 0; i < 120; i++)
{
await Task.Delay(1000).ConfigureAwait(false);
if (ScheduledLoginRunner.IsScheduledLaunch || IsWhitelisted() || IsDismissed)
return;
if (MobileShellView.Instance is not null && !Diagnostics.CrashPrompt.IsShowing && i >= 4)
break;
}
if (MobileShellView.Instance is null || Diagnostics.CrashPrompt.IsShowing || ScheduledLoginRunner.IsScheduledLaunch || IsWhitelisted() || IsDismissed)
return;
ShowPromptCard();
}
catch (Exception ex)
{
Trace.WriteLine($"[Hibernation] startup prompt failed: {ex.Message}");
}
});
}
public static void ShowPromptCard()
{
if (Interlocked.CompareExchange(ref _showingPrompt, 1, 0) != 0)
return;
Dispatcher.UIThread.Post(() =>
{
if (MobileShellView.Instance is null)
{
Interlocked.Exchange(ref _showingPrompt, 0);
return;
}
Modal.Show(close =>
{
void Finish(bool openSettings, bool dismissForever)
{
Interlocked.Exchange(ref _showingPrompt, 0);
if (dismissForever)
IsDismissed = true;
close(string.Empty);
if (openSettings)
OpenSettings();
}
TextBlock title = new()
{
Text = "Disable \"Pause app activity if unused\"",
FontSize = 16,
FontWeight = FontWeight.SemiBold,
TextWrapping = TextWrapping.Wrap
};
TextBlock body = new()
{
Text = "Android currently has \"Pause app activity if unused\" turned ON for MVS.\n\n" +
"If Android puts MVS into hibernation after inactivity, it can freeze background scripting and prevent daily Scheduled Login alarms from running.\n\n" +
"Tap Open Settings and disable \"Pause app activity if unused\" (or \"Manage app if unused\") under App Info / Unused app settings.",
FontSize = 13,
LineHeight = 19,
Opacity = 0.9,
TextWrapping = TextWrapping.Wrap
};
Button dontAsk = new() { Content = "Don't ask again", Classes = { "skua-button" } };
dontAsk.Click += (_, _) => Finish(openSettings: false, dismissForever: true);
Button later = new() { Content = "Later", Classes = { "skua-button" } };
later.Click += (_, _) => Finish(openSettings: false, dismissForever: false);
Button open = new() { Content = "Open Settings", Classes = { "skua-button", "skua-primary" } };
open.Click += (_, _) => Finish(openSettings: true, dismissForever: false);
StackPanel buttons = new()
{
Orientation = Orientation.Horizontal,
HorizontalAlignment = HorizontalAlignment.Right,
Spacing = 8,
Margin = new Thickness(0, 4, 0, 0)
};
buttons.Children.Add(dontAsk);
buttons.Children.Add(later);
buttons.Children.Add(open);
StackPanel layout = new() { Spacing = 10, Margin = new Thickness(16), MaxWidth = 560 };
layout.Children.Add(title);
layout.Children.Add(body);
layout.Children.Add(buttons);
Border card = new() { Child = layout };
card.Classes.Add("mobile-dialog");
card.DetachedFromVisualTree += (_, _) => Interlocked.Exchange(ref _showingPrompt, 0);
return card;
});
});
}
}
