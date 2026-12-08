using System;
using System.Diagnostics;
using Android.App;
using Android.Content;
using Android.Net;
using Android.OS;
using Android.Provider;
using Activity = Android.App.Activity;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
public static class ScheduledLoginScheduler
{
public const string ActionTrigger = "com.arglax.movibeskua.action.SCHEDULED_LOGIN_TRIGGER";
private const int AlarmRequestCode = 4050;
private static PendingIntent? BuildAlarmPendingIntent(Context context, PendingIntentFlags flags)
{
Intent intent = new(context, typeof(ScheduledLoginReceiver));
intent.SetAction(ActionTrigger);
return PendingIntent.GetBroadcast(context, AlarmRequestCode, intent, PendingIntentFlags.Immutable | flags);
}
public static bool CanScheduleExactAlarms(Context? context = null)
{
if (!OperatingSystem.IsAndroidVersionAtLeast(31))
return true;
try
{
Context ctx = context ?? global::Android.App.Application.Context;
if (ctx.GetSystemService(Context.AlarmService) is AlarmManager alarms)
return alarms.CanScheduleExactAlarms();
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] CanScheduleExactAlarms check failed: {ex.Message}");
}
return false;
}
public static bool IsIgnoringBatteryOptimizations(Context? context = null)
{
try
{
Context ctx = context ?? global::Android.App.Application.Context;
return ctx.GetSystemService(Context.PowerService) is PowerManager power
&& power.IsIgnoringBatteryOptimizations(ctx.PackageName);
}
catch
{
return false;
}
}
public static void OpenExactAlarmSettings(Context? context = null)
{
Context ctx = MainActivity.Current ?? context ?? global::Android.App.Application.Context;
string pkg = ctx.PackageName ?? "com.arglax.movibeskua";
global::Android.Net.Uri? packageUri = global::Android.Net.Uri.FromParts("package", pkg, null);
if (OperatingSystem.IsAndroidVersionAtLeast(31))
{
try
{
Intent intent = new(Settings.ActionRequestScheduleExactAlarm, packageUri);
if (ctx is not Activity)
intent.AddFlags(ActivityFlags.NewTask);
ctx.StartActivity(intent);
return;
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] exact alarm settings failed: {ex.Message}");
}
}
OpenAppDetails(ctx, packageUri);
}
public static void OpenBatteryOptimizationSettings(Context? context = null)
{
Context ctx = MainActivity.Current ?? context ?? global::Android.App.Application.Context;
string pkg = ctx.PackageName ?? "com.arglax.movibeskua";
try
{
Intent ask = new(Settings.ActionRequestIgnoreBatteryOptimizations);
ask.SetData(global::Android.Net.Uri.Parse("package:" + pkg));
if (ctx is not Activity)
ask.AddFlags(ActivityFlags.NewTask);
ctx.StartActivity(ask);
return;
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] battery settings failed: {ex.Message}");
}
OpenAppDetails(ctx, global::Android.Net.Uri.FromParts("package", pkg, null));
}
private static void OpenAppDetails(Context ctx, global::Android.Net.Uri? packageUri)
{
try
{
Intent fallback = new(Settings.ActionApplicationDetailsSettings, packageUri);
if (ctx is not Activity)
fallback.AddFlags(ActivityFlags.NewTask);
ctx.StartActivity(fallback);
}
catch { }
}
public static void EnsureArmed(Context? context = null)
{
Context ctx = (context ?? global::Android.App.Application.Context).ApplicationContext ?? global::Android.App.Application.Context;
ScheduledLoginConfig config = ScheduledLoginStore.Load(ctx);
if (config.Enabled)
ArmNext(ctx, config);
else
Cancel(ctx);
}
public static long ArmNext(Context? context = null, ScheduledLoginConfig? configOverride = null, DateTimeOffset? referenceNow = null)
{
Context ctx = (context ?? global::Android.App.Application.Context).ApplicationContext ?? global::Android.App.Application.Context;
ScheduledLoginConfig config = configOverride ?? ScheduledLoginStore.Load(ctx);
if (!config.Enabled)
{
Cancel(ctx);
return 0;
}
if (ctx.GetSystemService(Context.AlarmService) is not AlarmManager alarms)
return 0;
PendingIntent? pending = BuildAlarmPendingIntent(ctx, PendingIntentFlags.UpdateCurrent);
if (pending is null)
return 0;
DateTimeOffset next = ScheduledLoginStore.ComputeNextTriggerLocal(config.Hour, config.Minute, referenceNow);
long triggerMs = next.ToUnixTimeMilliseconds();
bool exact = CanScheduleExactAlarms(ctx);
try
{
alarms.Cancel(pending);
if (exact)
alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMs, pending);
else
alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMs, pending);
}
catch (Java.Lang.SecurityException)
{
alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMs, pending);
exact = false;
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] arm alarm failed: {ex.Message}");
return 0;
}
ScheduledLoginStore.UpdateNextRun(triggerMs, ctx);
Trace.WriteLine($"[ScheduledLogin] armed {(exact ? "exact" : "inexact")} alarm for {next:yyyy-MM-dd HH:mm:ss zzz}");
return triggerMs;
}
public static void Cancel(Context? context = null)
{
Context ctx = (context ?? global::Android.App.Application.Context).ApplicationContext ?? global::Android.App.Application.Context;
try
{
if (ctx.GetSystemService(Context.AlarmService) is AlarmManager alarms)
{
PendingIntent? existing = BuildAlarmPendingIntent(ctx, PendingIntentFlags.NoCreate);
if (existing is not null)
{
alarms.Cancel(existing);
existing.Cancel();
}
}
}
catch (Exception ex)
{
Trace.WriteLine($"[ScheduledLogin] cancel alarm failed: {ex.Message}");
}
ScheduledLoginStore.UpdateNextRun(0, ctx);
}
public readonly record struct PreflightResult(bool Ok, string Reason, SavedAccount? Account, string Server);
public static PreflightResult PreflightCheck(Context context, ScheduledLoginConfig config, bool ignoreEnvironmentConstraints = false)
{
(SavedAccount? account, string server) = ScheduledLoginStore.ResolveAccountAndServer(config, context);
if (account is null || string.IsNullOrWhiteSpace(account.Username) || string.IsNullOrEmpty(account.Password))
return new PreflightResult(false, "Skipped: No saved account configured on Accounts page", null, server);
if (ignoreEnvironmentConstraints)
return new PreflightResult(true, string.Empty, account, server);
if (config.WifiOnly && !IsOnWifi(context))
return new PreflightResult(false, "Skipped: Wi-Fi connection required", account, server);
if (config.MinBatteryPercent > 0)
{
(int pct, bool charging) = ReadBattery(context);
if (!charging && pct >= 0 && pct < config.MinBatteryPercent)
return new PreflightResult(false, $"Skipped: Battery at {pct}% (minimum {config.MinBatteryPercent}%)", account, server);
}
return new PreflightResult(true, string.Empty, account, server);
}
private static bool IsOnWifi(Context context)
{
try
{
if (context.GetSystemService(Context.ConnectivityService) is not ConnectivityManager cm)
return false;
Network? net = cm.ActiveNetwork;
if (net is null)
return false;
NetworkCapabilities? caps = cm.GetNetworkCapabilities(net);
return caps is not null && caps.HasTransport(TransportType.Wifi);
}
catch
{
return false;
}
}
private static (int Percent, bool Charging) ReadBattery(Context context)
{
try
{
using Intent? battery = context.RegisterReceiver(null, new IntentFilter(Intent.ActionBatteryChanged));
if (battery is null)
return (-1, false);
int level = battery.GetIntExtra(BatteryManager.ExtraLevel, -1);
int scale = battery.GetIntExtra(BatteryManager.ExtraScale, 100);
int plugged = battery.GetIntExtra(BatteryManager.ExtraPlugged, 0);
int pct = level >= 0 && scale > 0 ? (int)Math.Round(level * 100.0 / scale) : -1;
return (pct, plugged != 0);
}
catch
{
return (-1, false);
}
}
}
