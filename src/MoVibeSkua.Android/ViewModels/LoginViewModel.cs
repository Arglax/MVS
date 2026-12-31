using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MoVibeSkua.Android.Platform;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Models;
using Skua.Core.Models.Servers;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class LoginViewModel : ObservableObject
{
private const string PrefsName = "movibeskua.login";
private const string ReloginTag = "[Relogin]";
private readonly IScriptInterface _bot;
private readonly ISharedPreferences? _prefs;
private CancellationTokenSource? _loginCts;
private readonly string _preferredServer;
public LoginViewModel(IScriptInterface bot)
{
_bot = bot;
_prefs = global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
_username = _prefs?.GetString("user", string.Empty) ?? string.Empty;
_password = string.Empty;
_server = _prefs?.GetString("server", "Twilly") ?? "Twilly";
_preferredServer = _server;
_remember = _prefs?.GetBoolean("remember", true) ?? true;
LoadAccounts();
SeedLoginCredentials();
RefreshScheduledLoginSummary();
ScheduledLoginStore.Changed += () => Dispatcher.UIThread.Post(RefreshScheduledLoginSummary);
Skua.Core.Scripts.ScriptOption.UserAutoReloginChanged = SetAutoReloginFromOptions;
StrongReferenceMessenger.Default.Register<LoginViewModel, LoginMessage, int>(this, (int)MessageChannels.GameEvents, static (r, _) => r.SeedLoginCredentials());
Streamer.Changed += _ => Dispatcher.UIThread.Post(OnStreamerChanged);
ArmyBatchLogin.StateChanged += () => Dispatcher.UIThread.Post(OnBatchLoginStateChanged);
_ = LoadServers();
}
public bool IsStreamer => Streamer.IsOn;
public bool CanEditAccounts => !Streamer.IsOn;
public string StreamerNote => Streamer.EditBlockedNote;
private void OnStreamerChanged()
{
if (Streamer.IsOn)
{
IsEditing = false;
EditingName = null;
Username = string.Empty;
Password = string.Empty;
Status = string.Empty;
}
RefillAccounts(Accounts.ToList());
RefreshScheduledLoginSummary();
OnBatchLoginStateChanged();
OnPropertyChanged(nameof(IsStreamer));
OnPropertyChanged(nameof(CanEditAccounts));
OnPropertyChanged(nameof(ShowForm));
}
private bool BlockedByStreamer()
{
if (!Streamer.IsOn)
return false;
Status = Streamer.EditBlockedNote;
return true;
}
private void RefillAccounts(List<SavedAccount> accounts)
{
HashSet<string> previouslySelected = Accounts
.Where(a => a.IsSelected)
.Select(a => a.Username)
.ToHashSet(StringComparer.OrdinalIgnoreCase);
foreach (SavedAccount old in Accounts)
old.PropertyChanged -= OnAccountPropertyChanged;
Accounts.Clear();
for (int i = 0; i < accounts.Count; i++)
{
accounts[i].Index = i;
if (previouslySelected.Contains(accounts[i].Username))
accounts[i].IsSelected = true;
accounts[i].PropertyChanged += OnAccountPropertyChanged;
Accounts.Add(accounts[i]);
}
OnPropertyChanged(nameof(HasAccounts));
NotifySelectionChanged();
}
private void OnAccountPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
{
if (e.PropertyName == nameof(SavedAccount.IsSelected))
NotifySelectionChanged();
}
private void NotifySelectionChanged()
{
OnPropertyChanged(nameof(SelectedAccountCount));
OnPropertyChanged(nameof(HasSelectedAccounts));
OnPropertyChanged(nameof(LoginSelectedLabel));
OnPropertyChanged(nameof(HasMultipleAccounts));
OnPropertyChanged(nameof(SelectAllLabel));
}
private void OnBatchLoginStateChanged()
{
OnPropertyChanged(nameof(IsBatchLoginRunning));
OnPropertyChanged(nameof(BatchLoginStatus));
OnPropertyChanged(nameof(HasBatchLoginStatus));
}
public bool IsBatchLoginRunning => ArmyBatchLogin.IsRunning;
public string BatchLoginStatus => ArmyBatchLogin.StatusText;
public bool HasBatchLoginStatus => !string.IsNullOrEmpty(ArmyBatchLogin.StatusText);
public int SelectedAccountCount => Accounts.Count(a => a.IsSelected);
public bool HasSelectedAccounts => SelectedAccountCount > 0;
public string LoginSelectedLabel => SelectedAccountCount > 0 ? $"Login selected ({SelectedAccountCount})" : "Login selected";
public bool HasMultipleAccounts => Accounts.Count > 1;
public string SelectAllLabel => Accounts.Count > 0 && Accounts.All(a => a.IsSelected) ? "Clear selection" : "Select all";
[RelayCommand]
private void ToggleSelectAll()
{
bool selectAll = !Accounts.All(a => a.IsSelected);
foreach (SavedAccount acc in Accounts)
acc.IsSelected = selectAll;
NotifySelectionChanged();
}
[RelayCommand]
private async Task LoginAllClients()
{
if (IsBatchLoginRunning || Accounts.Count == 0)
return;
IDialogService? dialogs = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<IDialogService>();
await ArmyBatchLogin.StartAsync(Accounts.ToList(), _bot, dialogs, Server);
}
[RelayCommand]
private async Task LoginSelectedClients()
{
if (IsBatchLoginRunning)
return;
List<SavedAccount> selected = Accounts.Where(a => a.IsSelected).ToList();
if (selected.Count == 0)
return;
IDialogService? dialogs = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<IDialogService>();
await ArmyBatchLogin.StartAsync(selected, _bot, dialogs, Server);
}
[RelayCommand]
private void CancelBatchLogin() => ArmyBatchLogin.Cancel();
private void SeedLoginCredentials()
{
try
{
if (_bot.Servers.HasCredentials)
return;
string current = _bot.Player.Username;
SavedAccount? match = null;
if (!string.IsNullOrWhiteSpace(current) && current != "loginInfo.strUsername")
match = Accounts.FirstOrDefault(a => a.Username.Equals(current, StringComparison.OrdinalIgnoreCase));
if (match is null && !string.IsNullOrWhiteSpace(_username))
match = Accounts.FirstOrDefault(a => a.Username.Equals(_username, StringComparison.OrdinalIgnoreCase));
if (match is null && Accounts.Count == 1)
match = Accounts[0];
if (match is not null && !string.IsNullOrWhiteSpace(match.Username) && !string.IsNullOrEmpty(match.Password))
_bot.Servers.SetLoginInfo(match.Username, match.Password);
}
catch { }
}
private void SetAutoReloginFromOptions(bool on)
{
if (AutoRelogin != on)
AutoRelogin = on;
else
ApplyAutoRelogin(on);
}
public ObservableCollection<string> Servers { get; } = new();
public ObservableCollection<SavedAccount> Accounts { get; } = new();
public bool HasAccounts => Accounts.Count > 0;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(ShowForm), nameof(FormTitle))]
private bool _isEditing;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(FormTitle), nameof(EditingAccount))]
private string? _editingName;
public SavedAccount? EditingAccount => EditingName is null ? null
: Accounts.FirstOrDefault(a => a.Username.Equals(EditingName, StringComparison.OrdinalIgnoreCase));
public bool ShowForm => !Streamer.IsOn && (IsEditing || !HasAccounts);
public string FormTitle => EditingName is null ? "Add account" : $"Edit {EditingName}";
[RelayCommand]
private void AddAccount()
{
if (BlockedByStreamer())
return;
Usage.UsageTracker.Feature("accountAdd");
EditingName = null;
Username = string.Empty;
Password = string.Empty;
Status = string.Empty;
IsEditing = true;
}
[RelayCommand]
private void CloseForm()
{
IsEditing = false;
EditingName = null;
Password = string.Empty;
Status = string.Empty;
}
[RelayCommand]
private async Task SaveAndLogin()
{
if (BlockedByStreamer())
return;
if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
{
Status = "Enter a username and password.";
return;
}
if (StoreAccount(Username.Trim(), Password, Server))
Usage.UsageTracker.Track(Usage.Signal.ACCOUNT_SAVED);
IsEditing = false;
EditingName = null;
await Login();
}
private void LoadAccounts()
{
List<SavedAccount> accounts = SavedAccounts.Load();
string? oldPass = _prefs?.GetString("pass", null);
if (!string.IsNullOrEmpty(oldPass) && !string.IsNullOrWhiteSpace(_username)
&& !accounts.Exists(a => a.Username.Equals(_username, StringComparison.OrdinalIgnoreCase)))
{
List<SavedAccount>? moved = SavedAccounts.Update(list =>
{
if (!list.Exists(a => a.Username.Equals(_username, StringComparison.OrdinalIgnoreCase)))
list.Add(new SavedAccount { Username = _username, Password = oldPass, Server = _server });
});
if (moved is null)
oldPass = null;
else
accounts = moved;
}
if (oldPass is not null)
_prefs?.Edit()?.Remove("pass")?.Apply();
RefillAccounts(accounts);
}
[RelayCommand]
private void SaveAccount()
{
if (BlockedByStreamer())
return;
if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
{
Status = "Enter a username and password to save the account.";
return;
}
if (!StoreAccount(Username.Trim(), Password, Server))
{
Status = SavedAccounts.NotSavedNote;
return;
}
Usage.UsageTracker.Track(Usage.Signal.ACCOUNT_SAVED);
IsEditing = false;
EditingName = null;
Status = Streamer.Mask($"Saved {Username.Trim()} on this phone.");
}
private bool StoreAccount(string user, string pass, string server)
{
SavedAccount account = new() { Username = user, Password = pass, Server = string.IsNullOrWhiteSpace(server) ? "Twilly" : server };
List<SavedAccount>? saved = SavedAccounts.Update(list =>
{
int at = list.FindIndex(a => a.Username.Equals(user, StringComparison.OrdinalIgnoreCase));
if (at >= 0)
list[at] = account;
else
list.Add(account);
});
if (saved is null)
return false;
RefillAccounts(saved);
OnPropertyChanged(nameof(ShowForm));
return true;
}
[RelayCommand]
private async Task QuickLogin(SavedAccount? account)
{
if (account is null || IsBusy)
return;
Username = account.Username;
Password = account.Password;
Server = PickerServer(account.Server);
Usage.UsageTracker.Track(Usage.Signal.LOGIN_QUICK);
await Login();
}
public async Task<(bool Ok, string Reason)> LoginSavedAsync(string username, string? server = null)
{
SavedAccount? account = SavedAccounts.Load().Find(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
if (account is null)
return (false, "account not saved on this phone");
if (IsBusy)
return (false, "a login is already running");
if (!string.IsNullOrWhiteSpace(server))
account = new SavedAccount { Username = account.Username, Password = account.Password, Server = server };
_skipStoreOnLogin = true;
try
{
await QuickLogin(account);
}
finally
{
_skipStoreOnLogin = false;
}
bool ok = await Task.Run(() => { try { return _bot.Player.LoggedIn; } catch { return false; } });
return ok ? (true, string.Empty) : (false, _bot.Servers.LastLoginError is { } why ? why : "login did not complete");
}
[RelayCommand]
private void EditAccount(SavedAccount? account)
{
if (BlockedByStreamer())
return;
Usage.UsageTracker.Feature("accountEdit");
if (account is null)
return;
Username = account.Username;
Password = account.Password;
Server = PickerServer(account.Server);
EditingName = account.Username;
IsEditing = true;
Status = string.Empty;
}
[RelayCommand]
private void RemoveAccount(SavedAccount? account)
{
if (BlockedByStreamer())
return;
Usage.UsageTracker.Feature("accountRemove");
if (account is null)
return;
List<SavedAccount>? saved = SavedAccounts.Update(list =>
list.RemoveAll(a => a.Username.Equals(account.Username, StringComparison.OrdinalIgnoreCase)));
if (saved is null)
{
Status = SavedAccounts.NotSavedNote;
return;
}
RefillAccounts(saved);
OnPropertyChanged(nameof(ShowForm));
IsEditing = false;
EditingName = null;
Status = Streamer.Mask($"Removed {account.Username} from this phone.");
}
[ObservableProperty]
private string _username;
[ObservableProperty]
private string _password;
[ObservableProperty]
private string _server;
[ObservableProperty]
private bool _remember;
[ObservableProperty]
private string _status = string.Empty;
[ObservableProperty]
private bool _isBusy;
[ObservableProperty]
private bool _autoRelogin = AutoReloginSaved;
partial void OnAutoReloginChanged(bool value)
{
global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private)
?.Edit()?.PutBoolean("autoRelogin", value)?.Apply();
Usage.UsageTracker.Feature(value ? "autoReloginOn" : "autoReloginOff");
ApplyAutoRelogin(value);
}
public static bool AutoReloginSaved =>
global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private)?.GetBoolean("autoRelogin", false) ?? false;
public static void ApplyAutoRelogin(bool on)
{
Skua.Core.Scripts.ScriptOption.UserAutoReloginChanged ??= value =>
{
global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private)
?.Edit()?.PutBoolean("autoRelogin", value)?.Apply();
Usage.UsageTracker.Feature(value ? "autoReloginOn" : "autoReloginOff");
ApplyAutoRelogin(value);
if (CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<LoginViewModel>() is { } vm && vm.AutoRelogin != value)
vm.AutoRelogin = value;
};
Skua.Core.Scripts.ScriptOption.ReloginAllowed = on;
Skua.Core.Scripts.ScriptOption.KeepLoggedIn = on;
CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetRequiredService<IScriptOption>().AutoRelogin = on;
System.Diagnostics.Trace.WriteLine($"[Login] auto re-login is {(on ? "on" : "off")} (Accounts page switch)");
}
private string PickerServer(string? name)
{
if (string.IsNullOrWhiteSpace(name))
return string.Empty;
string trimmed = name.Trim();
string? match = Servers.FirstOrDefault(s => s.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
?? Servers.FirstOrDefault(s => s.StartsWith(trimmed + " (", StringComparison.OrdinalIgnoreCase));
if (match is not null)
return match;
Servers.Insert(0, trimmed);
return trimmed;
}
private async Task LoadServers()
{
try
{
List<Server> servers = await _bot.Servers.GetServers(true);
foreach (Server s in servers.Where(s => s.Online).OrderBy(s => s.Name))
{
if (!Servers.Contains(s.Name))
Servers.Add(s.Name);
}
string? wanted = !string.IsNullOrWhiteSpace(Server) && Servers.Contains(Server) ? Server : _preferredServer;
Server = !string.IsNullOrWhiteSpace(wanted) ? PickerServer(wanted)
: Servers.Contains("Twilly") ? "Twilly"
: Servers.FirstOrDefault() ?? string.Empty;
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Login] servers: {ex}");
Status = "Couldn't load the server list. Check your connection.";
}
}
[RelayCommand]
private async Task Login()
{
Usage.UsageTracker.Feature("loginManual");
if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
{
Status = "Enter a username and password.";
return;
}
SaveCredentials();
using CancellationTokenSource cts = new();
_loginCts = cts;
IsBusy = true;
Status = $"Logging in to {Server}...";
WeakReferenceMessenger.Default.Register<LoginViewModel, AddLogMessage>(this, static (r, m) => r.OnLog(m));
try
{
string user = Username.Trim();
string pass = Password;
Diagnostics.AppLog.RememberLogin(user, pass);
string server = string.IsNullOrWhiteSpace(Server) ? "Twilly" : Server;
bool ok = await Task.Run(() =>
{
_bot.Servers.SetLoginInfo(user, pass);
_bot.Servers.IsIntentionalLogout = false;
return _bot.Servers.EnsureRelogin(server, cts.Token);
});
if (!ok && _bot.Servers.LastLoginError is not null)
{
Usage.UsageTracker.Track(Usage.Signal.LOGIN_REFUSED);
Usage.UsageTracker.Health("loginFails");
}
System.Diagnostics.Trace.WriteLine($"[Login] from the Accounts page: {(ok ? "logged in" : cts.IsCancellationRequested ? "cancelled" : _bot.Servers.LastLoginError is { } why ? "refused by AQW: " + why : "did not complete")} (server {server})");
Status = ok ? "Logged in."
: cts.IsCancellationRequested ? "Login cancelled."
: _bot.Servers.LastLoginError is { } refused ? $"AQW refused the login: {refused} Tap the eye to check what was typed."
: "Login did not complete. Check your details or try another server.";
}
catch (OperationCanceledException)
{
Status = "Login cancelled.";
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Login] failed: {ex}");
Status = "Login failed. Try again, or pick another server.";
}
finally
{
WeakReferenceMessenger.Default.Unregister<AddLogMessage>(this);
_loginCts = null;
IsBusy = false;
}
}
[RelayCommand]
private void CancelLogin()
{
Usage.UsageTracker.Feature("loginCancel");
_loginCts?.Cancel();
Status = "Cancelling...";
}
private void OnLog(AddLogMessage message)
{
int tag = message.Text.IndexOf(ReloginTag, StringComparison.Ordinal);
if (message.LogType != LogType.Script || tag < 0)
return;
string text = message.Text[(tag + ReloginTag.Length)..].Trim();
System.Diagnostics.Trace.WriteLine($"[Login] {text}");
Dispatcher.UIThread.Post(() =>
{
if (IsBusy)
Status = text;
});
}
[RelayCommand]
private void Logout()
{
Usage.UsageTracker.Feature("logout");
Task.Run(() =>
{
_bot.Servers.IsIntentionalLogout = true;
_bot.Servers.Logout();
});
Status = "Logged out.";
}
private void SaveCredentials()
{
if (_prefs is null)
return;
ISharedPreferencesEditor? editor = _prefs.Edit();
if (editor is null)
return;
editor.PutBoolean("remember", Remember);
editor.PutString("server", Server);
editor.PutString("user", Username);
editor.Apply();
if (Remember && !_skipStoreOnLogin)
StoreAccount(Username.Trim(), Password, Server);
}
private bool _skipStoreOnLogin;
[ObservableProperty]
private string _scheduledLoginSummary = string.Empty;
private void RefreshScheduledLoginSummary()
{
ScheduledLoginConfig cfg = ScheduledLoginStore.Load();
if (cfg.Enabled)
{
(SavedAccount? acc, string srv) = ScheduledLoginStore.ResolveAccountAndServer(cfg);
string who = acc is not null
? (Streamer.IsOn ? Streamer.Mask(acc.Username) : acc.Username)
: "No account selected";
ScheduledLoginSummary = $"ON · Daily {cfg.Hour:00}:{cfg.Minute:00} · {who} ({srv})";
}
else
{
ScheduledLoginSummary = "Off · Daily AC gifting login (battleontown-69696)";
}
}
[RelayCommand]
private void OpenScheduledLogin()
{
ShellViewModel? shell = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<ShellViewModel>();
ScheduledLoginViewModel? vm = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<ScheduledLoginViewModel>();
if (shell is not null && vm is not null)
shell.ShowPage("ScheduledLogin", "Scheduled Login", vm);
}
}
