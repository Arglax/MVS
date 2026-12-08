using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.Runtime;
using Avalonia.Controls;
using Avalonia.Threading;
using MoVibeSkua.Android.Views;
namespace MoVibeSkua.Android.Platform;
internal static class Modal
{
private static IntPtr _loopClass;
private static IntPtr _runMethod;
private static IntPtr _quitMethod;
private static readonly Dictionary<Control, Action> DismissActions = new(ReferenceEqualityComparer.Instance);
public static bool TryDismissTop()
{
MobileShellView? shell = MobileShellView.Instance;
if (shell is null)
return false;
Control? top = shell.TopDialog;
if (top is not null && DismissActions.TryGetValue(top, out Action? dismiss))
{
dismiss();
return true;
}
return false;
}
public static T Run<T>(Func<Action<T>, Control> build, T fallback)
{
if (Dispatcher.UIThread.CheckAccess())
{
MobileShellView? shell = ArmyShell.Shell();
if (shell is null)
return fallback;
T result = fallback;
bool closed = false;
Control? card = null;
void Close(T value)
{
if (closed)
return;
closed = true;
result = value;
if (card is not null)
DismissActions.Remove(card);
shell.RemoveDialog(card!);
QuitLoop();
}
card = build(Close);
DismissActions[card] = () => Close(fallback);
shell.PushDialog(card);
if (!closed)
RunLoop();
return result;
}
TaskCompletionSource<T> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
Dispatcher.UIThread.Post(() =>
{
MobileShellView? shell = ArmyShell.Shell();
if (shell is null)
{
tcs.TrySetResult(fallback);
return;
}
bool closed = false;
Control? card = null;
void Close(T value)
{
if (closed)
return;
closed = true;
if (card is not null)
DismissActions.Remove(card);
shell.RemoveDialog(card!);
tcs.TrySetResult(value);
}
card = build(Close);
DismissActions[card] = () => Close(fallback);
shell.PushDialog(card);
});
return tcs.Task.GetAwaiter().GetResult();
}
public static void Show(Func<Action<string>, Control> build, bool allowBackDismiss = true)
{
Dispatcher.UIThread.Post(() =>
{
MobileShellView? shell = ArmyShell.Shell();
if (shell is null)
return;
Control? card = null;
void Close(string _ = "")
{
if (card is null)
return;
DismissActions.Remove(card);
shell.RemoveDialog(card);
}
card = build(Close);
if (allowBackDismiss)
DismissActions[card] = () => Close();
shell.PushDialog(card);
});
}
public static T? Await<T>(Func<Task<T?>> work)
{
if (!Dispatcher.UIThread.CheckAccess())
return Dispatcher.UIThread.InvokeAsync(work).GetAwaiter().GetResult();
Task<T?> task = work();
if (!task.IsCompleted)
{
task.ContinueWith(_ => Dispatcher.UIThread.Post(QuitLoop), TaskScheduler.Default);
RunLoop();
}
return task.IsCompletedSuccessfully ? task.Result : default;
}
private static void EnsureJni()
{
if (_loopClass != IntPtr.Zero)
return;
_loopClass = JNIEnv.FindClass("com/arglax/movibeskua/ModalLoop");
_runMethod = JNIEnv.GetStaticMethodID(_loopClass, "run", "()V");
_quitMethod = JNIEnv.GetStaticMethodID(_loopClass, "quit", "()V");
}
private static void RunLoop()
{
EnsureJni();
JNIEnv.CallStaticVoidMethod(_loopClass, _runMethod);
}
private static void QuitLoop()
{
EnsureJni();
JNIEnv.CallStaticVoidMethod(_loopClass, _quitMethod);
}
}
