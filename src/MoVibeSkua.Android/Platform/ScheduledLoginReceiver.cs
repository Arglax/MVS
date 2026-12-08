using System;
using System.Diagnostics;
using Android.App;
using Android.Content;
using Android.OS;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
[BroadcastReceiver(Name = "com.arglax.movibeskua.ScheduledLoginReceiver", Enabled = true, Exported = true)]
[IntentFilter(new[]
{
Intent.ActionBootCompleted,
Intent.ActionMyPackageReplaced,
Intent.ActionTimeChanged,
Intent.ActionTimezoneChanged,
"android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED"
})]
public sealed class ScheduledLoginReceiver : BroadcastReceiver
{
public override void OnReceive(Context? context, Intent? intent)
{
if (context is null || intent is null)
return;
string action = intent.Action ?? string.Empty;
Trace.WriteLine($"[ScheduledLogin] receiver: {action}");
if (action == ScheduledLoginScheduler.ActionTrigger)
{
ScheduledLoginConfig config = ScheduledLoginStore.Load(context);
if (!config.Enabled)
{
ScheduledLoginScheduler.Cancel(context);
return;
}
ScheduledLoginScheduler.ArmNext(context, config, DateTimeOffset.UtcNow.AddMinutes(2));
PowerManager.WakeLock? handoffLock = null;
try
{
if (context.GetSystemService(Context.PowerService) is PowerManager power)
{
handoffLock = power.NewWakeLock(WakeLockFlags.Partial, "MoVibeSkua:scheduledHandoff");
handoffLock?.Acquire(15_000);
}
ScheduledLoginService.StartScheduled(context);
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] failed to start service: {ex.Message}");
ScheduledLoginStore.RecordRunResult($"Failed to start service: {ex.Message}", context);
}
finally
{
try
{
if (handoffLock is { IsHeld: true })
handoffLock.Release();
}
catch { }
}
return;
}
if (action is Intent.ActionBootCompleted
or Intent.ActionMyPackageReplaced
or Intent.ActionTimeChanged
or Intent.ActionTimezoneChanged
or "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED")
{
ScheduledLoginScheduler.EnsureArmed(context);
}
}
}
