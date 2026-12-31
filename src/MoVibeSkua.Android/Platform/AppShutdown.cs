using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using Android.OS;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using MoVibeSkua.Android.Views;
using Skua.Core.Interfaces;
using Skua.Flash.Ruffle;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
public static class AppShutdown
{
private static int _promptShowing;
private static int _exiting;
public static void ConfirmAndExit()
{
if (Volatile.Read(ref _exiting) != 0)
return;
if (Interlocked.CompareExchange(ref _promptShowing, 1, 0) != 0)
return;
Dispatcher.UIThread.Post(() =>
{
if (MobileShellView.Instance is null)
{
Interlocked.Exchange(ref _promptShowing, 0);
ExitCleanly(preserveScheduledLogin: true);
return;
}
Modal.Show(close =>
{
TextBlock title = new()
{
Text = "Exit MVS?",
FontSize = 16,
FontWeight = FontWeight.SemiBold,
TextWrapping = TextWrapping.Wrap
};
ScheduledLoginConfig sched = ScheduledLoginStore.Load();
string schedNote = sched.Enabled
? "\n\nYour armed Scheduled Login alarm will stay active."
: string.Empty;
TextBlock body = new()
{
Text = "Any running script will be stopped and MVS will close cleanly." + schedNote,
FontSize = 13,
LineHeight = 19,
Opacity = 0.9,
TextWrapping = TextWrapping.Wrap
};
Button cancel = new() { Content = "Cancel", MinWidth = 84, Classes = { "skua-button" } };
cancel.Click += (_, _) => close(string.Empty);
Button exit = new() { Content = "Exit", MinWidth = 84, Classes = { "skua-button", "skua-primary" } };
exit.Click += (_, _) =>
{
close(string.Empty);
ExitCleanly(preserveScheduledLogin: true);
};
StackPanel buttons = new()
{
Orientation = Orientation.Horizontal,
HorizontalAlignment = HorizontalAlignment.Right,
Spacing = 8,
Margin = new Thickness(0, 6, 0, 0)
};
buttons.Children.Add(cancel);
buttons.Children.Add(exit);
StackPanel layout = new() { Spacing = 10, Margin = new Thickness(16), MaxWidth = 440 };
layout.Children.Add(title);
layout.Children.Add(body);
layout.Children.Add(buttons);
Border card = new() { Child = layout };
card.Classes.Add("mobile-dialog");
card.DetachedFromVisualTree += (_, _) => Interlocked.Exchange(ref _promptShowing, 0);
return card;
});
});
}
public static void ExitCleanly(bool preserveScheduledLogin = true)
{
if (Interlocked.Exchange(ref _exiting, 1) != 0)
return;
Trace.WriteLine("[Shutdown] clean exit requested");
Context context = global::Android.App.Application.Context;
_ = Task.Run(async () =>
{
try
{
if (preserveScheduledLogin)
ScheduledLoginScheduler.EnsureArmed(context);
}
catch (Exception ex)
{
Trace.WriteLine($"[Shutdown] alarm preservation: {ex.Message}");
}
try
{
if (Ioc.Default.GetService<IScriptManager>() is { ScriptRunning: true } scripts)
await scripts.StopScript().AsTask().WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
}
catch { }
try
{
if (Ioc.Default.GetService<IScriptAuto>() is { IsRunning: true } auto)
await auto.StopAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
}
catch { }
bool releasedArmy = false;
try
{
if (Army.IsFirst)
{
foreach (int slot in Army.RunningClients(context).Keys)
{
if (slot > 1)
{
Army.Close(context, slot);
releasedArmy = true;
}
}
}
else
{
KeepAliveService.Release(context, Army.Slot);
}
}
catch { }
if (releasedArmy)
{
await Task.Delay(500).ConfigureAwait(false);
KillArmyClients(context);
}
try
{
if (Army.IsFirst)
{
KeepAliveService.Stop(context);
ScheduledLoginService.Stop(context);
}
}
catch { }
try
{
Usage.UsageTracker.FlushForExit();
FlushSharedPrefs(context, "movibeskua.shell", "movibeskua.login", "movibeskua.usage", ScheduledLoginStore.PrefsName);
Diagnostics.AppLog.Flush();
}
catch { }
new Handler(Looper.MainLooper!).Post(() =>
{
try { WebSheet.Close(); } catch { }
try { Headless.Exit(); } catch { }
try { Controls.GameView.Shutdown(); } catch { }
try { Ioc.Default.GetService<RuffleHost>()?.Dispose(); } catch { }
try { MainActivity.Current?.FinishAndRemoveTask(); } catch { }
try { Diagnostics.AppLog.Flush(); } catch { }
new Handler(Looper.MainLooper!).PostDelayed(() =>
{
try { Diagnostics.AppLog.Flush(); } catch { }
KillArmyClients(context);
try { global::Android.OS.Process.KillProcess(global::Android.OS.Process.MyPid()); } catch { }
try { Java.Lang.JavaSystem.Exit(0); } catch { }
}, 300);
});
});
}
private static void KillArmyClients(Context context)
{
if (!Army.IsFirst)
return;
try
{
foreach ((int slot, int pid) in Army.RunningClients(context))
{
if (slot > 1)
global::Android.OS.Process.KillProcess(pid);
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Shutdown] ending army clients: {ex.Message}");
}
}
private static void FlushSharedPrefs(Context context, params string[] names)
{
foreach (string name in names)
{
try
{
context.GetSharedPreferences(name, FileCreationMode.Private)?.Edit()?.Commit();
}
catch { }
}
}
}
