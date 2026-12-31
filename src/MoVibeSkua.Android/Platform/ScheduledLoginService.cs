using System;
using System.Diagnostics;
using System.Threading;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Net.Wifi;
using Android.OS;
using AndroidX.Core.App;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
[Service(Name = "com.arglax.movibeskua.ScheduledLoginService", Exported = false, ForegroundServiceType = ForegroundService.TypeSpecialUse)]
public sealed class ScheduledLoginService : Service
{
public const string ExtraScheduledLogin = "com.arglax.movibeskua.extra.SCHEDULED_LOGIN";
public const string ExtraScheduledRunId = "com.arglax.movibeskua.extra.SCHEDULED_RUN_ID";
public const string ActionRunScheduled = "com.arglax.movibeskua.action.SCHEDULED_RUN";
public const string ActionRunManual = "com.arglax.movibeskua.action.SCHEDULED_RUN_MANUAL";
public const string ActionCancel = "com.arglax.movibeskua.action.SCHEDULED_CANCEL";
public const string ActionUpdateStatus = "com.arglax.movibeskua.action.SCHEDULED_STATUS";
private const string ExtraStatusText = "status";
private const string ChannelId = "movibeskua.scheduled";
private const int NotificationId = 4051;
private const int ResultNotificationId = 4052;
private PowerManager.WakeLock? _wakeLock;
private WifiManager.WifiLock? _wifiLock;
private Handler? _handler;
private string _currentText = "Preparing daily scheduled login...";
private string? _watchingRunId;
public static bool IsRunning { get; private set; }
public static void StartScheduled(Context context)
{
Intent intent = new(context, typeof(ScheduledLoginService));
intent.SetAction(ActionRunScheduled);
StartForegroundCompat(context, intent);
}
public static void StartManual(Context context, string statusText = "Running daily scheduled login test...")
{
Intent intent = new(context, typeof(ScheduledLoginService));
intent.SetAction(ActionRunManual);
intent.PutExtra(ExtraStatusText, statusText);
StartForegroundCompat(context, intent);
}
public static void UpdateStatus(Context context, string statusText)
{
if (!IsRunning)
return;
try
{
Intent intent = new(context, typeof(ScheduledLoginService));
intent.SetAction(ActionUpdateStatus);
intent.PutExtra(ExtraStatusText, statusText);
context.StartService(intent);
}
catch { }
}
public static void Stop(Context context)
{
try
{
context.StopService(new Intent(context, typeof(ScheduledLoginService)));
}
catch { }
}
public static void NotifyResult(Context context, string title, string details)
{
try
{
CreateChannelCompat(context);
Intent open = new(context, typeof(MainActivity));
open.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ReorderToFront | ActivityFlags.NewTask);
PendingIntent? tap = PendingIntent.GetActivity(context, ResultNotificationId, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
NotificationCompat.Builder builder = new NotificationCompat.Builder(context, ChannelId)
.SetContentTitle(title)
.SetContentText(details)
.SetStyle(new NotificationCompat.BigTextStyle().BigText(details))
.SetSmallIcon(Resource.Drawable.ic_notification)
.SetAutoCancel(true)
.SetContentIntent(tap)
.SetPriority(NotificationCompat.PriorityDefault);
NotificationManagerCompat.From(context).Notify(ResultNotificationId, builder.Build()!);
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] notify result failed: {ex.Message}");
}
}
private static void StartForegroundCompat(Context context, Intent intent)
{
if (MainActivity.Current is not null && !BotControl.InBackground)
{
try
{
context.StartService(intent);
return;
}
catch (Java.Lang.IllegalStateException ex)
{
Trace.WriteLine($"[ScheduledLogin] plain start refused: {ex.Message}");
}
}
if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
context.StartForegroundService(intent);
else
context.StartService(intent);
}
public override IBinder? OnBind(Intent? intent) => null;
public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
{
string action = intent?.Action ?? ActionRunScheduled;
if (action == ActionCancel)
{
Trace.WriteLine("[ScheduledLogin] cancelled from notification");
_watchingRunId = null;
ScheduledLoginRunner.CancelCurrent("Cancelled from notification");
StopForegroundSafe();
StopSelf(startId);
return StartCommandResult.NotSticky;
}
CreateChannelCompat(this);
if (action == ActionUpdateStatus)
{
_currentText = intent?.GetStringExtra(ExtraStatusText) ?? _currentText;
if (IsRunning)
UpdateNotification();
else
StopSelf(startId);
return StartCommandResult.NotSticky;
}
if (action == ActionRunManual)
_currentText = intent?.GetStringExtra(ExtraStatusText) ?? "Running daily scheduled login test...";
else
_currentText = "Checking schedule requirements...";
Notification notification = BuildNotification(_currentText, pendingLaunchIntent: null);
try
{
if (OperatingSystem.IsAndroidVersionAtLeast(34))
StartForeground(NotificationId, notification, ForegroundService.TypeSpecialUse);
else
StartForeground(NotificationId, notification);
}
catch (Exception ex) when (ex.GetType().Name is "ForegroundServiceStartNotAllowedException" or "ForegroundServiceTypeNotAllowedException" or "SecurityException")
{
Trace.WriteLine($"[ScheduledLogin] foreground start refused: {ex.Message}");
if (action != ActionRunManual)
ScheduledLoginStore.RecordRunResult("Skipped: Android refused the background start", this);
StopSelf(startId);
return StartCommandResult.NotSticky;
}
IsRunning = true;
AcquireLocks();
if (action == ActionRunManual)
return StartCommandResult.NotSticky;
ScheduledLoginConfig config = ScheduledLoginStore.Load(this);
if (!config.Enabled)
{
StopForegroundSafe();
StopSelf(startId);
return StartCommandResult.NotSticky;
}
ScheduledLoginScheduler.PreflightResult check = ScheduledLoginScheduler.PreflightCheck(this, config, ignoreEnvironmentConstraints: false);
if (!check.Ok)
{
Trace.WriteLine($"[ScheduledLogin] preflight skipped: {check.Reason}");
ScheduledLoginStore.RecordRunResult(check.Reason, this);
NotifyResult(this, "Scheduled Login skipped", check.Reason);
StopForegroundSafe();
StopSelf(startId);
return StartCommandResult.NotSticky;
}
if (ScheduledLoginRunner.InUseReason(this) is { } inUse)
{
string skipped = $"Skipped: {inUse}";
Trace.WriteLine($"[ScheduledLogin] {skipped}");
ScheduledLoginStore.RecordRunResult(skipped, this);
NotifyResult(this, "Scheduled Login skipped", skipped);
StopForegroundSafe();
StopSelf(startId);
return StartCommandResult.NotSticky;
}
string runId = Guid.NewGuid().ToString("N");
_watchingRunId = runId;
ScheduledLoginRunner.PrepareScheduledRun(runId);
Intent launch = new(this, typeof(MainActivity));
launch.PutExtra(ExtraScheduledLogin, true);
launch.PutExtra(ExtraScheduledRunId, runId);
launch.AddFlags(ActivityFlags.NewTask | ActivityFlags.ReorderToFront | ActivityFlags.SingleTop);
_currentText = $"Launching MVS for {check.Account!.Username} ({check.Server})...";
PendingIntent? launchPending = PendingIntent.GetActivity(this, 4053, launch, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
(GetSystemService(NotificationService) as NotificationManager)?.Notify(NotificationId, BuildNotification(_currentText, launchPending));
try
{
StartActivity(launch);
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] StartActivity failed: {ex.Message}");
}
_handler ??= new Handler(Looper.MainLooper!);
_handler.PostDelayed(() => CheckAttached(runId, launchPending, startId), 25_000);
return StartCommandResult.NotSticky;
}
private void CheckAttached(string runId, PendingIntent? launchPending, int startId)
{
if (!IsRunning || _watchingRunId != runId)
return;
if (ScheduledLoginRunner.HasAttachedRun(runId))
return;
const string msg = "Skipped: Background app launch was blocked by Android (allow Unrestricted battery / exact alarms)";
Trace.WriteLine($"[ScheduledLogin] {msg}");
ScheduledLoginRunner.ClearPendingRun(runId);
ScheduledLoginStore.RecordRunResult(msg, this);
NotifyResult(this, "Scheduled Login needs attention", "Android blocked background launch. Tap to open MVS or allow Unrestricted battery.");
StopForegroundSafe();
StopSelf(startId);
}
private Notification BuildNotification(string text, PendingIntent? pendingLaunchIntent)
{
Intent open = new(this, typeof(MainActivity));
open.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ReorderToFront);
PendingIntent? tap = pendingLaunchIntent ?? PendingIntent.GetActivity(this, 0, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
Intent cancel = new(this, typeof(ScheduledLoginService));
cancel.SetAction(ActionCancel);
PendingIntent? cancelPending = PendingIntent.GetService(this, 4054, cancel, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
return new NotificationCompat.Builder(this, ChannelId)
.SetContentTitle("MVS Scheduled Login")
.SetContentText(text)
.SetStyle(new NotificationCompat.BigTextStyle().BigText(text))
.SetSmallIcon(Resource.Drawable.ic_notification)
.SetOngoing(true)
.SetOnlyAlertOnce(true)
.SetContentIntent(tap)
.AddAction(0, "Cancel", cancelPending)
.SetPriority(NotificationCompat.PriorityDefault)
.Build()!;
}
private void UpdateNotification()
{
if (!IsRunning)
return;
(GetSystemService(NotificationService) as NotificationManager)?.Notify(NotificationId, BuildNotification(_currentText, null));
}
private void AcquireLocks()
{
try
{
if (_wakeLock is null && GetSystemService(PowerService) is PowerManager power)
{
_wakeLock = power.NewWakeLock(WakeLockFlags.Partial, "MoVibeSkua:scheduledLogin");
_wakeLock?.Acquire(5 * 60 * 1000L);
}
}
catch { }
try
{
if (_wifiLock is null && ApplicationContext?.GetSystemService(WifiService) is WifiManager wifi)
{
#pragma warning disable CA1422
_wifiLock = wifi.CreateWifiLock(global::Android.Net.WifiMode.FullHighPerf, "MoVibeSkua:scheduledNet");
#pragma warning restore CA1422
_wifiLock?.Acquire();
}
}
catch { }
}
private void ReleaseLocks()
{
try
{
if (_wakeLock is { IsHeld: true })
_wakeLock.Release();
}
catch { }
try
{
if (_wifiLock is { IsHeld: true })
_wifiLock.Release();
}
catch { }
_wakeLock = null;
_wifiLock = null;
}
private void StopForegroundSafe()
{
try
{
if (OperatingSystem.IsAndroidVersionAtLeast(24))
StopForeground(StopForegroundFlags.Remove);
else
#pragma warning disable CA1422
StopForeground(true);
#pragma warning restore CA1422
}
catch { }
}
private static void CreateChannelCompat(Context context)
{
if (Build.VERSION.SdkInt < BuildVersionCodes.O)
return;
NotificationChannel channel = new(ChannelId, "Scheduled Login", NotificationImportance.Default)
{
Description = "Daily scheduled login and AC gifting eligibility check."
};
(context.GetSystemService(NotificationService) as NotificationManager)?.CreateNotificationChannel(channel);
}
public override void OnDestroy()
{
IsRunning = false;
_watchingRunId = null;
_handler?.RemoveCallbacksAndMessages(null);
ReleaseLocks();
base.OnDestroy();
}
}
