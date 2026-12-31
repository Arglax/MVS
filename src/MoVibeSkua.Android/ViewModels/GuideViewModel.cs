using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class GuideViewModel : ObservableObject
{
private readonly Action _switchRails;
private readonly Action _openSupport;
private readonly Action _openBotGuide;
public GuideViewModel(Action switchRails, Action openSupport, Action openBotGuide)
{
_switchRails = switchRails;
_openSupport = openSupport;
_openBotGuide = openBotGuide;
}
[RelayCommand]
private void SwitchRails() => _switchRails();
[RelayCommand]
private void OpenSupport() => _openSupport();
[RelayCommand]
private void OpenBotGuide() => _openBotGuide();
}
public sealed partial class BotGuideViewModel : ObservableObject
{
private readonly Action _showBotTools;
public BotGuideViewModel(Action showBotTools)
{
_showBotTools = showBotTools;
}
[RelayCommand]
private void ShowBotTools() => _showBotTools();
[RelayCommand]
private void OpenAuqwDiscord() => SupportViewModel.Open(SupportViewModel.AuqwDiscordUrl);
}
public sealed partial class SupportViewModel : ObservableObject
{
public const string BuyMeACoffeeUrl = "https://buymeacoffee.com/arglaxaqwv";
public const string KoFiUrl = "https://ko-fi.com/arglaxgaming";
public const string DiscordUrl = "https://discord.gg/Dwb7XMkpSh";
public const string AuqwDiscordUrl = "https://discord.gg/cZgJTvjGU2";
public const string SkuaDonationsUrl = "https://auqw.github.io/Skua-and-Grim-Donations/";
private readonly Action? _openGraphics;
private readonly Action? _openCheck;
public SupportViewModel(Action? openGraphics = null, Action? openCheck = null)
{
_openGraphics = openGraphics;
_openCheck = openCheck;
}
[RelayCommand]
private void OpenCheck() => _openCheck?.Invoke();
[RelayCommand]
private void OpenGraphics()
{
_openGraphics?.Invoke();
}
public bool SendUsage
{
get => Usage.UsageTracker.OptedIn;
set
{
Usage.UsageTracker.OptedIn = value;
OnPropertyChanged();
}
}
[CommunityToolkit.Mvvm.Input.RelayCommand]
private void EnterHeadless()
{
Usage.UsageTracker.Feature("supportHeadless");
global::MoVibeSkua.Android.Platform.Headless.Enter();
}
[RelayCommand]
private void OpenScheduledLogin()
{
ShellViewModel? shell = Ioc.Default.GetService<ShellViewModel>();
ScheduledLoginViewModel? vm = Ioc.Default.GetService<ScheduledLoginViewModel>();
if (shell is not null && vm is not null)
shell.ShowPage("ScheduledLogin", "Scheduled Login", vm);
}
[RelayCommand]
private void OpenGamepad() => Ioc.Default.GetService<ShellViewModel>()?.OpenGamepadSettings();
[RelayCommand]
private void ExitApp() => Platform.AppShutdown.ConfirmAndExit();
public const string InstaPayName = "";
public const string InstaPayNumber = "";
public bool HasInstaPay => InstaPayName.Length > 0 && InstaPayNumber.Length > 0;
public string InstaPayNameText => InstaPayName;
public string InstaPayNumberText => InstaPayNumber;
[RelayCommand]
private void OpenBuyMeACoffee()
{
Usage.UsageTracker.Feature("supportCoffee");
Open(BuyMeACoffeeUrl);
}
[RelayCommand]
private void OpenKoFi()
{
Usage.UsageTracker.Feature("supportKofi");
Open(KoFiUrl);
}
[RelayCommand]
private void OpenDiscord()
{
Usage.UsageTracker.Feature("supportDiscord");
Open(DiscordUrl);
}
[RelayCommand]
private void OpenAuqwDiscord()
{
Usage.UsageTracker.Feature("supportAuqwDiscord");
Open(AuqwDiscordUrl);
}
[RelayCommand]
private void OpenSkuaDonations()
{
Usage.UsageTracker.Feature("supportSkuaDonations");
Open(SkuaDonationsUrl);
}
internal static void Open(string url) => Ioc.Default.GetService<IProcessService>()?.OpenLink(url);
public bool SendReports
{
get => Diagnostics.ProblemReports.AskEnabled;
set
{
Diagnostics.ProblemReports.AskEnabled = value;
OnPropertyChanged();
}
}
[ObservableProperty]
private string _reportButtonText = "Report a problem";
[ObservableProperty]
private string _reportDescription = string.Empty;
[ObservableProperty]
private bool _reportBusy;
[RelayCommand]
private async System.Threading.Tasks.Task ReportProblem()
{
if (ReportBusy)
return;
string description = (ReportDescription ?? string.Empty).Trim();
Usage.UsageTracker.Feature("supportReportProblem");
bool send = Views.FriendlyPrompt.Ask(new Views.FriendlyPrompt.Content
{
Title = "Send your report?",
Subtitle = "Thanks for helping make MVS better",
QuoteLabel = "You wrote",
Quote = description.Length > 0 ? description : null,
Intro = description.Length > 0 ? null : "Tip: write what went wrong in the box first. It makes the report far easier to act on.",
Note = "Also sent: MVS's recent activity log, your phone model and country, and how the app and connection look right now. "
+ "Nothing personal: no names, logins or chat.",
NoText = "Don't send",
YesText = "Send report",
});
if (!send)
{
Usage.UsageTracker.Feature("supportReportCancelled");
return;
}
ReportBusy = true;
ReportButtonText = "Sending your report...";
string? id = await System.Threading.Tasks.Task.Run(async () =>
{
string? state = null;
try
{
state = await Diagnostics.StateSnapshot.TextAsync().ConfigureAwait(false);
}
catch
{
}
string? saved = Diagnostics.ProblemReports.SaveUserReport(description, state);
if (saved is not null)
await Diagnostics.ProblemReports.AnswerAsync().ConfigureAwait(false);
return saved;
});
ReportBusy = false;
if (id is null)
{
ReportButtonText = "Could not save the report. Try again.";
return;
}
ReportDescription = string.Empty;
ReportButtonText = "Report sent. Thank you!";
}
[ObservableProperty]
private string _autoFixButtonText = "AutoFix Problems";
[ObservableProperty]
private string _autoFixResult = string.Empty;
[ObservableProperty]
private bool _hasAutoFixResult;
[RelayCommand]
private async System.Threading.Tasks.Task RunAutoFix()
{
if (Diagnostics.AutoFix.Running)
return;
bool go = Views.FriendlyPrompt.Ask(new Views.FriendlyPrompt.Content
{
Title = "AutoFix Problems",
Subtitle = "One tap for the usual game troubles",
IsNew = true,
Intro = "Game stuck on a black screen, not loading, or acting up? AutoFix will:",
Bullets = new[]
{
"check your connection and the game server",
"stop a running script",
"clear the game cache",
"load the game again",
},
Note = "You log in again after. Accounts, scripts and settings stay.",
NoText = "Not now",
YesText = "Run AutoFix",
});
if (!go)
return;
Usage.UsageTracker.Feature("supportAutoFix");
AutoFixButtonText = "Fixing...";
System.Collections.Generic.IReadOnlyList<string> lines = await System.Threading.Tasks.Task.Run(Diagnostics.AutoFix.RunAsync);
AutoFixResult = string.Join("\n", lines);
HasAutoFixResult = true;
AutoFixButtonText = "AutoFix Problems";
}
public string VersionText => $"MVS {Diagnostics.AppLog.AppVersion()}" + (Platform.DevMode.IsOn ? " · developer mode" : "");
private int _versionTaps;
private System.DateTime _lastVersionTap;
[RelayCommand]
private void VersionTap()
{
System.DateTime now = System.DateTime.UtcNow;
_versionTaps = now - _lastVersionTap < System.TimeSpan.FromSeconds(2) ? _versionTaps + 1 : 1;
_lastVersionTap = now;
if (_versionTaps < 7)
return;
_versionTaps = 0;
bool on = Platform.DevMode.Toggle();
Usage.UsageTracker.Toggle("devMode", on);
OnPropertyChanged(nameof(VersionText));
Ioc.Default.GetService<IDialogService>()?.ShowMessageBox(
on ? "Developer mode is on. Restart MVS to see the developer tools." : "Developer mode is off. Restart MVS to hide the developer tools.",
"Developer mode");
}
}
