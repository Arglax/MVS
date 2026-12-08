using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using MoVibeSkua.Android.Platform;
using Skua.Core.Interfaces;
using Skua.Core.Models.Servers;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class ScheduledLoginViewModel : ObservableObject
{
public sealed record BatteryChoice(string Label, int Percent);
public static readonly IReadOnlyList<BatteryChoice> BatteryChoices = new[]
{
new BatteryChoice("Any battery level (off)", 0),
new BatteryChoice("At least 10%", 10),
new BatteryChoice("At least 15%", 15),
new BatteryChoice("At least 20%", 20),
new BatteryChoice("At least 30%", 30),
new BatteryChoice("At least 50%", 50)
};
private readonly IScriptInterface _bot;
private bool _loading;
private bool _saving;
public ScheduledLoginViewModel(IScriptInterface bot)
{
_bot = bot;
LoadFromStore();
ScheduledLoginStore.Changed += OnExternalStateChanged;
ScheduledLoginRunner.StateChanged += OnExternalStateChanged;
HibernationGuard.Changed += OnExternalStateChanged;
_ = LoadServersAsync();
}
public ObservableCollection<string> Accounts { get; } = new();
public ObservableCollection<string> Servers { get; } = new();
public IReadOnlyList<BatteryChoice> MinBatteryChoices => BatteryChoices;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(SummaryLine))]
private bool _isEnabled;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(SummaryLine))]
private TimeSpan? _scheduledTime = new(8, 0, 0);
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(SummaryLine))]
private string? _selectedAccount;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(SummaryLine))]
private string? _selectedServer;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(SummaryLine))]
private string _roomNumberText = ScheduledLoginStore.DefaultRoomNumber.ToString();
[ObservableProperty]
private bool _wifiOnly;
[ObservableProperty]
private BatteryChoice _selectedMinBattery = BatteryChoices[2];
[ObservableProperty]
private bool _hasSavedAccounts;
[ObservableProperty]
private string _nextRunText = "Off";
[ObservableProperty]
private string _lastRunTimeText = "Never";
[ObservableProperty]
private string _lastRunStatusText = "No runs yet";
[ObservableProperty]
private bool _isRunning;
[ObservableProperty]
private string _liveStatusText = string.Empty;
[ObservableProperty]
private bool _needsHibernationFix;
[ObservableProperty]
private string _hibernationStatusText = string.Empty;
[ObservableProperty]
private bool _needsExactAlarmPermission;
[ObservableProperty]
private bool _needsBatteryUnrestricted;
public string SummaryLine
{
get
{
int room = ScheduledLoginStore.ParseRoomNumber(RoomNumberText);
if (!IsEnabled)
return $"Off · Runs daily in battleontown-{room}";
TimeSpan time = ScheduledTime ?? new TimeSpan(8, 0, 0);
string who = string.IsNullOrWhiteSpace(SelectedAccount) ? "No account selected" : SelectedAccount;
string srv = string.IsNullOrWhiteSpace(SelectedServer) ? "Twilly" : SelectedServer;
return $"Daily at {time:hh\\:mm} · {who} ({srv}) · room {room}";
}
}
public void RefreshState()
{
LoadFromStore();
}
private void OnExternalStateChanged()
{
if (_saving)
return;
Dispatcher.UIThread.Post(LoadFromStore);
}
private void LoadFromStore()
{
_loading = true;
try
{
ScheduledLoginConfig config = ScheduledLoginStore.Load();
List<SavedAccount> saved = SavedAccounts.Load();
HasSavedAccounts = saved.Count > 0;
Accounts.Clear();
foreach (SavedAccount a in saved)
{
if (!string.IsNullOrWhiteSpace(a.Username))
Accounts.Add(a.Username);
}
(SavedAccount? resolvedAccount, string resolvedServer) = ScheduledLoginStore.ResolveAccountAndServer(config);
string? accountPick = !string.IsNullOrWhiteSpace(config.AccountUsername) && Accounts.Contains(config.AccountUsername)
? config.AccountUsername
: resolvedAccount?.Username;
if (!string.IsNullOrWhiteSpace(accountPick) && !Accounts.Contains(accountPick))
Accounts.Add(accountPick);
IsEnabled = config.Enabled;
ScheduledTime = new TimeSpan(config.Hour, config.Minute, 0);
SelectedAccount = accountPick;
if (!string.IsNullOrWhiteSpace(resolvedServer) && !Servers.Contains(resolvedServer))
Servers.Insert(0, resolvedServer);
SelectedServer = resolvedServer;
RoomNumberText = config.RoomNumber.ToString();
WifiOnly = config.WifiOnly;
SelectedMinBattery = BatteryChoices.FirstOrDefault(b => b.Percent == config.MinBatteryPercent)
?? BatteryChoices[2];
NextRunText = config.Enabled
? (config.NextRunAtUtcMs > 0 ? ScheduledLoginStore.FormatTimestamp(config.NextRunAtUtcMs) : "Pending schedule")
: "Off";
LastRunTimeText = ScheduledLoginStore.FormatTimestamp(config.LastRunAtUtcMs);
LastRunStatusText = string.IsNullOrWhiteSpace(config.LastStatus) ? "No runs yet" : config.LastStatus;
IsRunning = ScheduledLoginRunner.IsRunning;
LiveStatusText = ScheduledLoginRunner.CurrentStatus;
NeedsHibernationFix = HibernationGuard.IsSupported && !HibernationGuard.IsWhitelisted();
HibernationStatusText = HibernationGuard.StatusSummary();
NeedsExactAlarmPermission = !ScheduledLoginScheduler.CanScheduleExactAlarms();
NeedsBatteryUnrestricted = !ScheduledLoginScheduler.IsIgnoringBatteryOptimizations();
}
finally
{
_loading = false;
}
}
private async Task LoadServersAsync()
{
try
{
List<Server> list = await _bot.Servers.GetServers(false).ConfigureAwait(false);
List<string> names = list.Where(s => s.Online && !string.IsNullOrWhiteSpace(s.Name))
.Select(s => s.Name)
.Distinct(StringComparer.OrdinalIgnoreCase)
.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
.ToList();
if (names.Count == 0)
return;
Dispatcher.UIThread.Post(() =>
{
_loading = true;
try
{
string? current = SelectedServer;
Servers.Clear();
foreach (string name in names)
Servers.Add(name);
if (!string.IsNullOrWhiteSpace(current) && !Servers.Contains(current))
Servers.Insert(0, current);
SelectedServer = !string.IsNullOrWhiteSpace(current)
? current
: Servers.Contains("Twilly") ? "Twilly" : Servers.FirstOrDefault();
}
finally
{
_loading = false;
}
});
}
catch
{
}
}
partial void OnIsEnabledChanged(bool value) => PersistAndArm();
partial void OnScheduledTimeChanged(TimeSpan? value) => PersistAndArm();
partial void OnWifiOnlyChanged(bool value) => PersistAndArm();
partial void OnSelectedMinBatteryChanged(BatteryChoice value) => PersistAndArm();
partial void OnSelectedAccountChanged(string? value)
{
if (_loading)
return;
if (!string.IsNullOrWhiteSpace(value))
{
SavedAccount? match = SavedAccounts.Load()
.FirstOrDefault(a => a.Username.Equals(value, StringComparison.OrdinalIgnoreCase));
if (match is not null && !string.IsNullOrWhiteSpace(match.Server))
{
if (!Servers.Contains(match.Server))
Servers.Insert(0, match.Server);
SelectedServer = match.Server;
}
}
PersistAndArm();
}
partial void OnSelectedServerChanged(string? value) => PersistAndArm();
partial void OnRoomNumberTextChanged(string value) => PersistAndArm();
private void PersistAndArm()
{
if (_loading)
return;
TimeSpan t = ScheduledTime ?? new TimeSpan(8, 0, 0);
ScheduledLoginConfig prev = ScheduledLoginStore.Load();
ScheduledLoginConfig updated = prev with
{
Enabled = IsEnabled,
Hour = t.Hours,
Minute = t.Minutes,
AccountUsername = SelectedAccount?.Trim() ?? string.Empty,
Server = SelectedServer?.Trim() ?? string.Empty,
RoomNumber = ScheduledLoginStore.ParseRoomNumber(RoomNumberText),
WifiOnly = WifiOnly,
MinBatteryPercent = SelectedMinBattery?.Percent ?? 15
};
_saving = true;
try
{
ScheduledLoginStore.Save(updated);
if (updated.Enabled)
{
long nextMs = ScheduledLoginScheduler.ArmNext(global::Android.App.Application.Context, updated);
NextRunText = nextMs > 0 ? ScheduledLoginStore.FormatTimestamp(nextMs) : "Pending schedule";
}
else
{
ScheduledLoginScheduler.Cancel(global::Android.App.Application.Context);
NextRunText = "Off";
}
}
finally
{
_saving = false;
}
}
[RelayCommand]
private void RunNow()
{
if (IsRunning)
return;
PersistAndArm();
if (!HasSavedAccounts || string.IsNullOrWhiteSpace(SelectedAccount))
{
LiveStatusText = "Save an account on the Accounts page first.";
OpenAccounts();
return;
}
if (ScheduledLoginRunner.StartManualTest())
{
IsRunning = true;
LiveStatusText = "Starting Scheduled Login test...";
}
}
[RelayCommand]
private void CancelRun()
{
if (IsRunning)
ScheduledLoginRunner.CancelCurrent("Cancelled by user");
}
[RelayCommand]
private void OpenAccounts()
{
ShellViewModel? shell = Ioc.Default.GetService<ShellViewModel>();
LoginViewModel? login = Ioc.Default.GetService<LoginViewModel>();
if (shell is not null && login is not null)
shell.ShowPage("Login", "Accounts", login);
}
[RelayCommand]
private void FixHibernation() => HibernationGuard.OpenSettings();
[RelayCommand]
private void FixExactAlarm() => ScheduledLoginScheduler.OpenExactAlarmSettings();
[RelayCommand]
private void FixBatteryOptimization() => ScheduledLoginScheduler.OpenBatteryOptimizationSettings();
}
