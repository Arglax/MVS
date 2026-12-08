using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Android.Content;
namespace MoVibeSkua.Android.Platform;
public sealed record ScheduledLoginConfig
{
public bool Enabled { get; init; }
public int Hour { get; init; } = 8;
public int Minute { get; init; }
public string AccountUsername { get; init; } = string.Empty;
public string Server { get; init; } = string.Empty;
public int RoomNumber { get; init; } = ScheduledLoginStore.DefaultRoomNumber;
public bool WifiOnly { get; init; }
public int MinBatteryPercent { get; init; } = 15;
public long NextRunAtUtcMs { get; init; }
public long LastRunAtUtcMs { get; init; }
public string LastStatus { get; init; } = string.Empty;
}
public static class ScheduledLoginStore
{
public const string PrefsName = "movibeskua.scheduled_login";
public const int DefaultRoomNumber = 69696;
private const string LoginPrefsName = "movibeskua.login";
private const string KeyEnabled = "enabled";
private const string KeyHour = "hour";
private const string KeyMinute = "minute";
private const string KeyAccount = "account";
private const string KeyServer = "server";
private const string KeyRoomNumber = "roomNumber";
private const string KeyWifiOnly = "wifiOnly";
private const string KeyMinBattery = "minBattery";
private const string KeyNextRunAt = "nextRunAt";
private const string KeyLastRunAt = "lastRunAt";
private const string KeyLastStatus = "lastStatus";
private static readonly object Gate = new();
public static event Action? Changed;
private static ISharedPreferences? Prefs(Context? context = null) =>
(context ?? global::Android.App.Application.Context).GetSharedPreferences(PrefsName, FileCreationMode.Private);
public static int NormalizeRoomNumber(int room) =>
room is >= 1 and <= 999999 ? room : DefaultRoomNumber;
public static int ParseRoomNumber(string? text)
{
if (string.IsNullOrWhiteSpace(text))
return DefaultRoomNumber;
string digits = new(text.Where(char.IsDigit).ToArray());
return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int n)
? NormalizeRoomNumber(n)
: DefaultRoomNumber;
}
public static ScheduledLoginConfig Load(Context? context = null)
{
lock (Gate)
{
ISharedPreferences? prefs = Prefs(context);
if (prefs is null)
return new ScheduledLoginConfig();
int hour = Math.Clamp(prefs.GetInt(KeyHour, 8), 0, 23);
int minute = Math.Clamp(prefs.GetInt(KeyMinute, 0), 0, 59);
int roomNumber = NormalizeRoomNumber(prefs.GetInt(KeyRoomNumber, DefaultRoomNumber));
int minBatt = Math.Clamp(prefs.GetInt(KeyMinBattery, 15), 0, 100);
return new ScheduledLoginConfig
{
Enabled = prefs.GetBoolean(KeyEnabled, false),
Hour = hour,
Minute = minute,
AccountUsername = prefs.GetString(KeyAccount, string.Empty) ?? string.Empty,
Server = prefs.GetString(KeyServer, string.Empty) ?? string.Empty,
RoomNumber = roomNumber,
WifiOnly = prefs.GetBoolean(KeyWifiOnly, false),
MinBatteryPercent = minBatt,
NextRunAtUtcMs = prefs.GetLong(KeyNextRunAt, 0),
LastRunAtUtcMs = prefs.GetLong(KeyLastRunAt, 0),
LastStatus = prefs.GetString(KeyLastStatus, string.Empty) ?? string.Empty
};
}
}
public static void Save(ScheduledLoginConfig config, Context? context = null)
{
lock (Gate)
{
ISharedPreferencesEditor? editor = Prefs(context)?.Edit();
if (editor is null)
return;
editor.PutBoolean(KeyEnabled, config.Enabled);
editor.PutInt(KeyHour, Math.Clamp(config.Hour, 0, 23));
editor.PutInt(KeyMinute, Math.Clamp(config.Minute, 0, 59));
editor.PutString(KeyAccount, config.AccountUsername ?? string.Empty);
editor.PutString(KeyServer, config.Server ?? string.Empty);
editor.PutInt(KeyRoomNumber, NormalizeRoomNumber(config.RoomNumber));
editor.PutBoolean(KeyWifiOnly, config.WifiOnly);
editor.PutInt(KeyMinBattery, Math.Clamp(config.MinBatteryPercent, 0, 100));
editor.PutLong(KeyNextRunAt, config.NextRunAtUtcMs);
editor.PutLong(KeyLastRunAt, config.LastRunAtUtcMs);
editor.PutString(KeyLastStatus, config.LastStatus ?? string.Empty);
editor.Commit();
}
NotifyChanged();
}
public static void UpdateNextRun(long nextRunAtUtcMs, Context? context = null)
{
lock (Gate)
{
Prefs(context)?.Edit()?.PutLong(KeyNextRunAt, nextRunAtUtcMs)?.Commit();
}
NotifyChanged();
}
public static void RecordRunResult(string status, Context? context = null)
{
long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
lock (Gate)
{
ISharedPreferencesEditor? editor = Prefs(context)?.Edit();
if (editor is null)
return;
editor.PutLong(KeyLastRunAt, nowMs);
editor.PutString(KeyLastStatus, status);
editor.Commit();
}
NotifyChanged();
}
public static void Flush(Context? context = null)
{
lock (Gate)
{
try
{
Prefs(context)?.Edit()?.Commit();
}
catch
{
}
}
}
private static void NotifyChanged()
{
try
{
Changed?.Invoke();
}
catch
{
}
}
public static (string Username, string Server) ReadDefaultLoginPrefs(Context? context = null)
{
try
{
ISharedPreferences? loginPrefs = (context ?? global::Android.App.Application.Context)
.GetSharedPreferences(LoginPrefsName, FileCreationMode.Private);
string user = loginPrefs?.GetString("user", string.Empty) ?? string.Empty;
string server = loginPrefs?.GetString("server", "Twilly") ?? "Twilly";
if (string.IsNullOrWhiteSpace(server))
server = "Twilly";
return (user.Trim(), server.Trim());
}
catch
{
return (string.Empty, "Twilly");
}
}
public static (SavedAccount? Account, string Server) ResolveAccountAndServer(ScheduledLoginConfig config, Context? context = null)
{
List<SavedAccount> accounts = SavedAccounts.Load();
(string defaultUser, string defaultServer) = ReadDefaultLoginPrefs(context);
SavedAccount? account = null;
if (!string.IsNullOrWhiteSpace(config.AccountUsername))
account = accounts.FirstOrDefault(a => a.Username.Equals(config.AccountUsername.Trim(), StringComparison.OrdinalIgnoreCase));
if (account is null && !string.IsNullOrWhiteSpace(defaultUser))
account = accounts.FirstOrDefault(a => a.Username.Equals(defaultUser, StringComparison.OrdinalIgnoreCase));
account ??= accounts.FirstOrDefault();
string server = !string.IsNullOrWhiteSpace(config.Server)
? config.Server.Trim()
: !string.IsNullOrWhiteSpace(account?.Server)
? account.Server.Trim()
: defaultServer;
if (string.IsNullOrWhiteSpace(server))
server = "Twilly";
return (account, server);
}
public static DateTimeOffset ComputeNextTriggerLocal(int hour, int minute, DateTimeOffset? now = null)
{
TimeZoneInfo tz = TimeZoneInfo.Local;
DateTimeOffset nowLocal = now.HasValue
? TimeZoneInfo.ConvertTime(now.Value, tz)
: TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
DateTime today = nowLocal.Date;
DateTimeOffset ResolveDay(DateTime date)
{
DateTime unspecified = new(date.Year, date.Month, date.Day, Math.Clamp(hour, 0, 23), Math.Clamp(minute, 0, 59), 0, DateTimeKind.Unspecified);
if (tz.IsInvalidTime(unspecified))
unspecified = unspecified.AddHours(1);
TimeSpan offset = tz.GetUtcOffset(unspecified);
return new DateTimeOffset(unspecified, offset);
}
DateTimeOffset candidate = ResolveDay(today);
if (candidate <= nowLocal.AddSeconds(5))
candidate = ResolveDay(today.AddDays(1));
return candidate;
}
public static string FormatTimestamp(long utcMs)
{
if (utcMs <= 0)
return "Never";
DateTimeOffset local = DateTimeOffset.FromUnixTimeMilliseconds(utcMs).ToLocalTime();
DateTime today = DateTimeOffset.Now.Date;
string day = local.Date == today ? "Today"
: local.Date == today.AddDays(1) ? "Tomorrow"
: local.Date == today.AddDays(-1) ? "Yesterday"
: local.ToString("ddd, MMM d", CultureInfo.CurrentCulture);
return $"{day} at {local:HH:mm}";
}
}
