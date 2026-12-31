using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using MoVibeSkua.Android.Platform;
using MoVibeSkua.Android.Usage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using Skua.App.Avalonia.ViewModels;
using Skua.App.Avalonia.ViewModels.FastTravel;
using Skua.App.Avalonia.ViewModels.MainMenu;
using Skua.Core.Interfaces;
using Skua.Core.Interfaces.ViewModels;
using Skua.Core.Models;
using Skua.Shared.Avalonia.ViewModels.ScriptRepo;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class ShellPage : ObservableObject
{
public ShellPage(string key, string title, object content)
{
Key = key;
Title = title;
Content = content;
}
public string Key { get; }
public string Title { get; }
public object Content { get; }
public Action? Closed { get; init; }
}
public sealed class ShellMenuGroup
{
public ShellMenuGroup(string header, IReadOnlyList<ShellMenuEntry> entries)
{
Header = header;
Entries = entries;
}
public string Header { get; }
public IReadOnlyList<ShellMenuEntry> Entries { get; }
}
public sealed class ShellMenuEntry
{
public ShellMenuEntry(string header, System.Windows.Input.ICommand command, string? feature = null)
{
Header = header;
Command = new CountedCommand(Signal.NAV_MENU, command, feature ?? Features.MenuId(header));
}
public string Header { get; }
public System.Windows.Input.ICommand Command { get; }
public string? Caption { get; init; }
public bool HasCaption => !string.IsNullOrEmpty(Caption);
public bool IsPrimary { get; init; }
public bool IsGold { get; set; }
}
public sealed partial class RailAction : ObservableObject
{
public RailAction(string label, Material.Icons.MaterialIconKind icon, System.Windows.Input.ICommand command, string? pageKey = null)
{
Label = label;
_icon = icon;
Command = command;
PageKey = pageKey;
}
public string Label { get; }
public System.Windows.Input.ICommand Command { get; }
public Avalonia.Media.IImage? Image { get; init; }
public bool HasImage => Image is not null;
[ObservableProperty]
private Material.Icons.MaterialIconKind _icon;
public string? PageKey { get; }
[ObservableProperty]
private bool _isActive;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(HasBadge))]
private int _badge;
public bool HasBadge => Badge > 0;
}
public sealed partial class ShellViewModel : ObservableObject
{
private const string PrefsName = "movibeskua.shell";
public const string StreamerName = Platform.Streamer.BaseAlias;
public const string StreamerGuild = Platform.Streamer.Guild;
private readonly IScriptInterface _bot;
private readonly DispatcherTimer _statusTimer;
private readonly ISharedPreferences? _prefs;
private RailAction? _streamerAction;
private MobileJumpViewModel? _jumpPage;
private ArmyViewModel? _armyPage;
public ShellViewModel(MainMenuViewModel mainMenu, IScriptInterface bot, ScriptLoaderViewModel scriptLoader)
{
MainMenu = mainMenu;
_bot = bot;
_prefs = global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
Platform.Streamer.Init(_prefs?.GetBoolean("streamerMode", false) ?? false);
_isStreamerMode = Platform.Streamer.IsOn;
Platform.Streamer.Changed += _ => Dispatcher.UIThread.Post(() => IsStreamerMode = Platform.Streamer.IsOn);
_isBotMode = _prefs?.GetBoolean("botMode", false) ?? false;
_sidebarOn = _prefs?.GetBoolean("sidebar", true) ?? true;
HookScriptStreamerMode();
HookDrops();
Bot.AutoTurnIn.Hook(bot);
Bot.MobileLoadouts.Hook(bot);
ScriptLoader = scriptLoader;
ScriptLoader.PropertyChanged += OnScriptLoaderChanged;
Pages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasPreviousPage));
BuildMenu();
BuildRails();
if (mainMenu.Plugins is System.Collections.Specialized.INotifyCollectionChanged plugins)
plugins.CollectionChanged += (_, _) => Dispatcher.UIThread.Post(BuildMenu);
_statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
_statusTimer.Tick += (_, _) => RefreshStatus();
_statusTimer.Start();
}
public MainMenuViewModel MainMenu { get; }
public ScriptLoaderViewModel ScriptLoader { get; }
public ObservableCollection<ShellPage> Pages { get; } = new();
public ObservableCollection<ShellMenuGroup> MenuGroups { get; } = new();
public ObservableCollection<RailAction> LeftRail { get; } = new();
public ObservableCollection<RailAction> RightRail { get; } = new();
public ObservableCollection<RailAction> AllRail { get; } = new();
private readonly List<RailAction> _gameLeft = new();
private readonly List<RailAction> _gameRight = new();
private readonly List<RailAction> _botLeft = new();
private readonly List<RailAction> _botRight = new();
[ObservableProperty]
private bool _isBotMode;
[ObservableProperty]
private bool _hasHardwareAlert;
[ObservableProperty]
private string _hardwareAlertText = string.Empty;
[ObservableProperty]
private Material.Icons.MaterialIconKind _hardwareAlertIcon = Material.Icons.MaterialIconKind.AlertCircle;
[ObservableProperty]
private string _hardwareAlertBrush = "#D97706";
private DispatcherTimer? _hardwareAlertTimer;
public void PostHardwareAlert(string message, Material.Icons.MaterialIconKind icon = Material.Icons.MaterialIconKind.AlertCircle, string brush = "#D97706", int durationMs = 3800)
{
Dispatcher.UIThread.Post(() =>
{
HardwareAlertText = message;
HardwareAlertIcon = icon;
HardwareAlertBrush = brush;
HasHardwareAlert = true;
_hardwareAlertTimer?.Stop();
_hardwareAlertTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(durationMs) };
_hardwareAlertTimer.Tick += (_, _) =>
{
_hardwareAlertTimer?.Stop();
HasHardwareAlert = false;
};
_hardwareAlertTimer.Start();
});
}
private DispatcherTimer? _crestTimer;
private DateTime _lastCrestTap;
private int _crestTaps;
[ObservableProperty]
private bool _isLoggedIn;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(HasPage))]
[NotifyPropertyChangedFor(nameof(PageTitle))]
[NotifyPropertyChangedFor(nameof(HasPageHelp))]
private ShellPage? _currentPage;
[ObservableProperty]
private bool _isMenuOpen;
[ObservableProperty]
private bool _isGameMaximized;
[ObservableProperty]
private bool _isPageWide;
[ObservableProperty]
private string _statusText = "Not logged in";
[ObservableProperty]
private bool _isStreamerMode;
public bool HasPage => CurrentPage is not null;
public bool HasPreviousPage => Pages.Count > 1;
public string PageTitle => CurrentPage?.Title ?? "MVS";
public bool HasPageHelp => Views.HelpContent.For(CurrentPage) is not null;
[RelayCommand]
private void ShowPageHelp()
{
if (Views.HelpContent.For(CurrentPage) is { } entry)
Views.HelpWindow.Show(entry, OpenBotGuide);
}
public void Navigate(string target)
{
IsMenuOpen = false;
if (target.StartsWith("help:", StringComparison.OrdinalIgnoreCase))
{
if (Views.HelpContent.Pages.TryGetValue(target["help:".Length..], out Views.HelpEntry? entry))
Views.HelpWindow.Show(entry, OpenBotGuide);
return;
}
switch (target)
{
case "Scheduler":
IsBotMode = true;
OpenManaged("Scheduler");
break;
case "Army":
IsBotMode = true;
OpenArmy();
break;
case "Guide":
OpenBotGuide();
break;
default:
System.Diagnostics.Trace.WriteLine($"[WhatsNew] unknown target {target}");
break;
}
}
public string ToggleScriptText => ScriptLoader.ToggleScriptText;
public bool IsScriptRunning => Ioc.Default.GetRequiredService<IScriptManager>().ScriptRunning;
public void TogglePage(string key, Action open)
{
if (CurrentPage?.Key == key)
{
CloseAllPages();
return;
}
open();
}
public void ShowPage(string key, string title, object content, Action? closed = null)
{
ShellPage? existing = Pages.FirstOrDefault(p => p.Key == key);
if (existing is not null)
{
Pages.Remove(existing);
}
else
{
existing = new ShellPage(key, title, content) { Closed = closed };
SetActive(existing, true);
}
Pages.Add(existing);
CurrentPage = existing;
IsMenuOpen = false;
IsGameMaximized = false;
}
[RelayCommand]
private void Back()
{
if (IsMenuOpen)
{
IsMenuOpen = false;
return;
}
if (Pages.Count == 0)
return;
ShellPage page = Pages[^1];
Pages.RemoveAt(Pages.Count - 1);
CurrentPage = Pages.LastOrDefault();
Dismiss(page);
}
public void ClosePage(string key)
{
if (Pages.FirstOrDefault(p => p.Key == key) is not { } page)
return;
Pages.Remove(page);
if (CurrentPage == page)
CurrentPage = Pages.LastOrDefault();
Dismiss(page);
}
private static void Dismiss(ShellPage page)
{
SetActive(page, false);
page.Closed?.Invoke();
}
private static void SetActive(ShellPage page, bool active)
{
if (page.Content is ObservableRecipient recipient)
recipient.IsActive = active;
else if (page.Content is BotOptionsViewModel botOptions && botOptions.GameOptions is ObservableRecipient gameRecipient)
gameRecipient.IsActive = active;
}
public bool HandleBack()
{
if (!IsMenuOpen && Pages.Count == 0)
return false;
Back();
return true;
}
[RelayCommand]
private void CloseAllPages()
{
List<ShellPage> closed = Pages.ToList();
Pages.Clear();
CurrentPage = null;
foreach (ShellPage page in closed)
Dismiss(page);
}
[RelayCommand]
private void ToggleMenu()
{
IsMenuOpen = !IsMenuOpen;
if (IsMenuOpen)
UsageTracker.Feature("menuOpen");
}
[RelayCommand]
private void ToggleGameMaximized()
{
IsGameMaximized = !IsGameMaximized;
if (IsGameMaximized)
UsageTracker.Track(Signal.GAME_MAXIMIZED);
}
[RelayCommand]
private void TogglePageWide()
{
IsPageWide = !IsPageWide;
if (IsPageWide)
UsageTracker.Track(Signal.PAGE_WIDE);
}
public double? GetPageWidth(string key)
{
float share = _prefs?.GetFloat("pageWidth." + key, 0) ?? 0;
return share > 0 ? share : null;
}
public void SetPageWidth(string key, double share)
{
_prefs?.Edit()?.PutFloat("pageWidth." + key, (float)share)?.Apply();
IsPageWide = false;
UsageTracker.Track(Signal.PAGE_RESIZED);
}
[RelayCommand]
private Task ToggleScript()
{
UsageTracker.Feature("scriptToggle");
return ScriptLoader.ToggleScriptCommand.ExecuteAsync(null);
}
[RelayCommand]
private void OpenLogin() => ShowPage("Login", "Accounts", Ioc.Default.GetRequiredService<LoginViewModel>());
private void OpenManaged(string key) => Ioc.Default.GetRequiredService<IWindowService>().ShowManagedWindow(key);
private BotOptionsViewModel? _botOptionsPage;
private void OpenBotOptions() => ShowPage("Game", "Bot options", BotOptionsPage());
private BotOptionsViewModel BotOptionsPage()
{
if (_botOptionsPage is null)
{
object game = (Ioc.Default.GetRequiredService<IWindowService>() as Services.MobileWindowService)?.GetManagedWindow("Game")
?? Ioc.Default.GetRequiredService<Skua.App.Avalonia.ViewModels.Options.GameOptionsViewModel>();
_botOptionsPage = new BotOptionsViewModel(game);
}
return _botOptionsPage;
}
private void OpenJump() => ShowPage("Jump", "Jump", JumpPage());
private MobileJumpViewModel JumpPage()
{
if (_jumpPage is null)
{
FastTravelViewModel fastTravel =
(Ioc.Default.GetRequiredService<IWindowService>() as Services.MobileWindowService)?.GetManagedWindow("Fast Travel") as FastTravelViewModel
?? Ioc.Default.GetRequiredService<FastTravelViewModel>();
_jumpPage = new MobileJumpViewModel(MainMenu.JumpViewModel, fastTravel, _bot);
}
return _jumpPage;
}
private void OpenArmy() => ShowPage("Army", "Army", ArmyPage());
private ArmyViewModel ArmyPage() => _armyPage ??= new ArmyViewModel(() => IsStreamerMode, Ioc.Default.GetRequiredService<IDialogService>(), PickArmyScript);
private void PickArmyScript(Action<string> picked)
{
ScriptRepoViewModel repo = Ioc.Default.GetRequiredService<ScriptRepoViewModel>();
ClosePage("Script Repo");
repo.BeginPick(path =>
{
ClosePage("Script Repo");
picked(path);
});
ShowPage("Script Repo", "Pick a script for Run on all", repo, repo.EndPick);
}
public List<object> BotPagesToPrepare()
{
List<object> pages = new();
void Add(Func<object?> get)
{
try
{
if (get() is { } page)
pages.Add(page);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Page] prepare skipped: {ex.Message}");
}
}
Services.MobileWindowService? windows = Ioc.Default.GetRequiredService<IWindowService>() as Services.MobileWindowService;
Add(() => windows?.GetManagedWindow("Scripts"));
Add(() => MainMenu.AutoViewModel);
Add(BotOptionsPage);
Add(() => Ioc.Default.GetRequiredService<ScriptRepoViewModel>());
Add(JumpPage);
Add(() => windows?.GetManagedWindow("Loader"));
Add(() => windows?.GetManagedWindow("Grabber"));
Add(() => windows?.GetManagedWindow("Logs"));
Add(() => Ioc.Default.GetRequiredService<LoginViewModel>());
Add(ArmyPage);
return pages;
}
[RelayCommand]
private void ToggleStreamerMode() => IsStreamerMode = !IsStreamerMode;
private void HookScriptStreamerMode()
{
Skua.Core.Scripts.ScriptOption.StreamerName = StreamerName;
Skua.Core.Scripts.ScriptOption.StreamerGuild = StreamerGuild;
Skua.Core.Scripts.ScriptOption.NameTagsDrawnByHost = true;
_scriptOption = Ioc.Default.GetService<IScriptOption>();
if (_scriptOption is null)
return;
if (_scriptOption.StreamerMode)
_isStreamerMode = true;
else if (_isStreamerMode)
_scriptOption.StreamerMode = true;
if (_scriptOption is INotifyPropertyChanged changes)
{
changes.PropertyChanged += (_, e) =>
{
if (e.PropertyName == nameof(IScriptOption.StreamerMode))
Dispatcher.UIThread.Post(() => IsStreamerMode = _scriptOption.StreamerMode);
};
}
}
private IScriptOption? _scriptOption;
partial void OnIsStreamerModeChanged(bool value)
{
if (_scriptOption is not null && _scriptOption.StreamerMode != value)
_scriptOption.StreamerMode = value;
_prefs?.Edit()?.PutBoolean("streamerMode", value)?.Apply();
Platform.Streamer.Set(value);
UsageTracker.Track(value ? Signal.STREAMER_ON : Signal.STREAMER_OFF);
UpdateStreamerAction();
PostStreamerMode();
RefreshStatus();
}
private void PostStreamerMode()
{
string json = IsStreamerMode
? $"{{\"t\":\"streamer\",\"on\":true,\"name\":\"{Platform.Streamer.OwnAlias}\",\"guild\":\"{StreamerGuild}\"}}"
: "{\"t\":\"streamer\",\"on\":false}";
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand(json);
}
private void UpdateStreamerAction()
{
if (_streamerAction is null)
return;
_streamerAction.IsActive = IsStreamerMode;
_streamerAction.Icon = IsStreamerMode ? Material.Icons.MaterialIconKind.EyeOff : Material.Icons.MaterialIconKind.Eye;
}
private void BuildRails()
{
static string Id(string label) => "rail" + label.Replace(" ", string.Empty);
RailAction Page(string label, Material.Icons.MaterialIconKind icon, string key, Action open)
=> new(label, icon, new CountedCommand(Signal.NAV_RAIL, new RelayCommand(() => TogglePage(key, open)), Id(label)), key);
RailAction Managed(string label, Material.Icons.MaterialIconKind icon, string key)
=> Page(label, icon, key, () => OpenManaged(key));
RailAction GameButton(string label, Material.Icons.MaterialIconKind icon, string button, string image)
=> new(label, icon, new CountedCommand(Signal.NAV_RAIL, new RelayCommand(() => TapGameButton(button)), Id(label))) { Image = RailImage(image) };
_gameLeft.Add(GameButton("Quests", Material.Icons.MaterialIconKind.AlertDecagram, "btnQuest", "quests"));
_gameLeft.Add(GameButton("Temp Inv", Material.Icons.MaterialIconKind.PackageVariant, "temp", "tempinv"));
_gameLeft.Add(GameButton("Map", Material.Icons.MaterialIconKind.Map, "btnMap", "map"));
_gameLeft.Add(GameButton("Lore", Material.Icons.MaterialIconKind.BookOpenVariant, "btnBook", "lore"));
_gameLeft.Add(GameButton("Menu", Material.Icons.MaterialIconKind.ViewGrid, "btnMenu", "menu"));
_gameLeft.Add(GameButton("House", Material.Icons.MaterialIconKind.Home, "btnHouse", "house"));
_gameLeft.Add(GameButton("Settings", Material.Icons.MaterialIconKind.Cog, "btnOption", "settings"));
_gameRight.Add(GameButton("Bag", Material.Icons.MaterialIconKind.BagPersonal, "btnBag", "bag"));
_dropsAction = new RailAction("Drops", Material.Icons.MaterialIconKind.PackageDown, new CountedCommand(Signal.NAV_RAIL, new RelayCommand(ToggleDrops), "railDrops")) { Image = RailImage("drops") };
_gameRight.Add(_dropsAction);
_gameRight.Add(new RailAction("Bank", Material.Icons.MaterialIconKind.Safe, new CountedCommand(Signal.NAV_RAIL, new RelayCommand(OpenBank), "railBank")) { Image = RailImage("bank") });
_gameRight.Add(GameButton("Rest", Material.Icons.MaterialIconKind.HeartPulse, "btnRest", "rest"));
_gameRight.Add(GameButton("Char", Material.Icons.MaterialIconKind.ShieldAccount, "btnChar", "char"));
_gameRight.Add(new RailAction("Quick", Material.Icons.MaterialIconKind.LightningBolt, new CountedCommand(Signal.NAV_RAIL, new RelayCommand(OpenQuick), "railQuick")));
_botLeft.Add(Page("Accounts", Material.Icons.MaterialIconKind.AccountPlus, "Login", () => OpenLogin()));
_botLeft.Add(Managed("Scripts", Material.Icons.MaterialIconKind.ScriptText, "Scripts"));
_botLeft.Add(Page("Repo", Material.Icons.MaterialIconKind.Bookshelf, "Script Repo", () => ShowPage("Script Repo", "Script Repo", Ioc.Default.GetRequiredService<ScriptRepoViewModel>())));
_botLeft.Add(Managed("Logs", Material.Icons.MaterialIconKind.BookOpenPageVariant, "Logs"));
_botLeft.Add(Page("Army", Material.Icons.MaterialIconKind.AccountGroup, "Army", OpenArmy));
_botRight.Add(Page("Auto", Material.Icons.MaterialIconKind.SwordCross, "Auto", () =>
{
MainMenu.AutoViewModel.SyncEquippedClassCommand.Execute(null);
ShowPage("Auto", "Auto Attack / Hunt", MainMenu.AutoViewModel);
}));
_botRight.Add(Page("Jump", Material.Icons.MaterialIconKind.MapMarkerRadius, "Jump", OpenJump));
_botRight.Add(Managed("Loader", Material.Icons.MaterialIconKind.TreasureChest, "Loader"));
_botRight.Add(Managed("Grabber", Material.Icons.MaterialIconKind.ClipboardList, "Grabber"));
_botRight.Add(Page("Options", Material.Icons.MaterialIconKind.Cog, "Game", OpenBotOptions));
_streamerAction = new RailAction("Streamer", Material.Icons.MaterialIconKind.Eye, ToggleStreamerModeCommand);
_botRight.Add(_streamerAction);
UpdateStreamerAction();
ApplyRails();
}
private static Avalonia.Media.IImage? RailImage(string name)
{
try
{
using System.IO.Stream stream = Avalonia.Platform.AssetLoader.Open(new Uri($"avares://MoVibeSkua/Images/rail/{name}.png"));
return new Avalonia.Media.Imaging.Bitmap(stream);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Rail] icon {name}: {ex.Message}");
return null;
}
}
private void ApplyRails()
{
LeftRail.Clear();
RightRail.Clear();
AllRail.Clear();
foreach (RailAction action in IsBotMode ? _botLeft : _gameLeft)
{
LeftRail.Add(action);
AllRail.Add(action);
}
foreach (RailAction action in IsBotMode ? _botRight : _gameRight)
{
RightRail.Add(action);
AllRail.Add(action);
}
if (!IsBotMode)
AllRail.Add(_guideAction ??= new RailAction("Guide", Material.Icons.MaterialIconKind.HelpCircle, new CountedCommand(Signal.NAV_RAIL, OpenGuideCommand, "railGuide"), "Guide"));
}
private RailAction? _guideAction;
[RelayCommand]
private void OpenGuide()
{
if (CurrentPage?.Key == "Bot Guide")
{
CloseAllPages();
return;
}
TogglePage("Guide", ShowGuide);
}
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(RailsShown))]
private bool _sidebarOn = true;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(RailsShown))]
private bool _railsPeek;
public bool RailsShown => SidebarOn || RailsPeek;
partial void OnSidebarOnChanged(bool value)
{
_prefs?.Edit()?.PutBoolean("sidebar", value)?.Apply();
RailsPeek = false;
}
partial void OnIsBotModeChanged(bool value)
{
_prefs?.Edit()?.PutBoolean("botMode", value)?.Apply();
UsageTracker.Toggle("botMode", value);
if (!value)
{
CloseAllPages();
IsMenuOpen = false;
}
ApplyRails();
}
private static void TapGameButton(string button)
{
if (Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>() is not { } flash)
return;
_ = Task.Run(() =>
{
try
{
if (button == "btnQuest")
flash.Call("callGameFunction", "world.toggleQuestLog");
else
flash.Call("mvsGameButton", button);
}
catch
{
}
});
}
[RelayCommand]
private void CrestTap()
{
DateTime now = DateTime.UtcNow;
_crestTaps = (now - _lastCrestTap).TotalMilliseconds < CrestTapWindowMs ? _crestTaps + 1 : 1;
_lastCrestTap = now;
if (_crestTimer is null)
{
_crestTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CrestTapWindowMs) };
_crestTimer.Tick += (_, _) =>
{
_crestTimer.Stop();
int taps = _crestTaps;
_crestTaps = 0;
if (taps == 1 && !SidebarOn)
{
if (!RailsPeek)
{
RailsPeek = true;
UsageTracker.Feature("railsPeek");
}
else if (CurrentPage?.Key != "Support")
{
UsageTracker.Feature("crestTap");
OpenSupport();
}
else
{
CloseAllPages();
RailsPeek = false;
}
}
else if (taps == 1)
{
UsageTracker.Feature("crestTap");
TogglePage("Support", OpenSupport);
}
};
}
_crestTimer.Stop();
if (_crestTaps >= 2)
{
_crestTaps = 0;
UsageTracker.Feature("crestSwitch");
IsBotMode = !IsBotMode;
return;
}
_crestTimer.Start();
}
private const int CrestTapWindowMs = 400;
private GuideViewModel? _guidePage;
private SupportViewModel? _supportPage;
private void ShowGuide() => ShowPage("Guide", "How to use MVS", _guidePage ??= new GuideViewModel(() => IsBotMode = !IsBotMode, OpenSupport, OpenBotGuide));
private BotGuideViewModel? _botGuidePage;
private void OpenBotGuide() => ShowPage("Bot Guide", "Bot tools guide", _botGuidePage ??= new BotGuideViewModel(() => IsBotMode = true));
private void OpenSupport() => ShowPage("Support", "Support MVS", _supportPage ??= new SupportViewModel(
() => ShowPage("Graphics", "Graphics & Performance", Ioc.Default.GetRequiredService<GraphicsViewModel>()),
() => ShowPage("Check", "Check my phone", new CheckPhoneViewModel())));
private void OpenScheduledLogin()
{
IsMenuOpen = false;
ShowPage("ScheduledLogin", "Scheduled Login", Ioc.Default.GetRequiredService<ScheduledLoginViewModel>());
}
public void OpenGamepadSettings()
{
IsMenuOpen = false;
ClosePage("Gamepad");
ShowPage("Gamepad", "Controller / Gamepad", Ioc.Default.GetRequiredService<GamepadSettingsViewModel>(),
() => Input.GamepadService.Instance.CancelCapture());
}
public void ToggleBotModeFromController()
{
IsMenuOpen = false;
IsBotMode = !IsBotMode;
}
public void OpenQuickOrScriptsFromController()
{
IsMenuOpen = false;
if (IsBotMode)
TogglePage("Scripts", () => OpenManaged("Scripts"));
else
OpenQuick();
}
public void ToggleScriptFromController()
{
_ = ToggleScriptCommand.ExecuteAsync(null);
}
public void ToggleAutoAttackFromController()
{
AutoViewModel autoVm = MainMenu.AutoViewModel;
_ = autoVm.Auto.IsRunning
? autoVm.StopAutoAsyncCommand.ExecuteAsync(null)
: autoVm.StartAutoAttackCommand.ExecuteAsync(null);
}
[RelayCommand]
private void ConfirmExit()
{
IsMenuOpen = false;
Platform.AppShutdown.ConfirmAndExit();
}
partial void OnCurrentPageChanged(ShellPage? value)
{
foreach (RailAction action in LeftRail.Concat(RightRail).Concat(AllRail).Distinct().Where(a => a.PageKey is not null))
action.IsActive = action.PageKey == value?.Key;
UsageTracker.EnterScreen(Screens.OfPage(value?.Key));
switch (value?.Key)
{
case "Guide": UsageTracker.Feature("pageGuide"); break;
case "Bot Guide": UsageTracker.Feature("pageBotGuide"); break;
case "Support": UsageTracker.Feature("pageSupport"); break;
case "Graphics": UsageTracker.Feature("pageGraphics"); break;
}
}
private void OpenQuick()
{
CloseAllPages();
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand("{\"t\":\"quick\"}");
}
private void BuildMenu()
{
MenuGroups.Clear();
Dictionary<string, ShellMenuEntry> skua = new();
foreach (IMainMenuItemViewModel item in MainMenu.MainMenuItems)
{
if (item.Header is "Plugins" or "Bank")
continue;
IEnumerable<IMainMenuItemViewModel> subs = item.SubItems is { Count: > 0 } ? item.SubItems : new[] { item };
foreach (IMainMenuItemViewModel sub in subs)
{
if (!DesktopOnlyEntries.Contains(sub.Header) && !OnRails.Contains(sub.Header)
&& (Platform.DevMode.IsOn || !DeveloperEntries.Contains(sub.Header)))
skua.TryAdd(sub.Header, new ShellMenuEntry(sub.Header, sub.Command));
}
}
void Group(string header, params object[] parts)
{
List<ShellMenuEntry> entries = new();
foreach (object part in parts)
{
if (part is ShellMenuEntry own)
entries.Add(own);
else if (part is string name && skua.Remove(name, out ShellMenuEntry? found))
entries.Add(found);
}
if (header == "Only in MVS")
{
foreach (ShellMenuEntry entry in entries)
entry.IsGold = true;
}
if (entries.Count > 0)
MenuGroups.Add(new ShellMenuGroup(header, entries));
}
Group("MVS look",
new ShellMenuEntry("Use Arglax's settings", new RelayCommand(() => { IsMenuOpen = false; Platform.MvsLook.Apply(Platform.MvsLook.Recommended); }), "menuOther")
{ Caption = "Turns on the recommended MVS look and features", IsPrimary = true },
new ShellMenuEntry("Back to stock game UI", new RelayCommand(() => { IsMenuOpen = false; Platform.MvsLook.Apply(Platform.MvsLook.Stock); }), "menuOther")
{ Caption = "Turns the MVS look off" });
Group("Only in MVS",
new ShellMenuEntry("Controller / Gamepad", new RelayCommand(OpenGamepadSettings), "menuOther"),
new ShellMenuEntry("Quick loadouts (5 slots)", new RelayCommand(() => { IsMenuOpen = false; CloseAllPages(); Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand("{\"t\":\"loadoutsPanel\"}"); }), "menuOther"),
new ShellMenuEntry("Quick actions & travel", new RelayCommand(() => { IsMenuOpen = false; OpenQuick(); }), "menuQuick"),
new ShellMenuEntry("Game options", new RelayCommand(() => { IsMenuOpen = false; CloseAllPages(); Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand("{\"t\":\"gameopts\"}"); }), "menuGameOptions"),
new ShellMenuEntry("Scheduled Login (Daily AC)", new RelayCommand(OpenScheduledLogin), "menuOther"),
new ShellMenuEntry("Headless mode (tap to wake)", new RelayCommand(() => { IsMenuOpen = false; CloseAllPages(); Platform.Headless.Enter(); }), "menuHeadless"),
new ShellMenuEntry("Graphics & Performance", new RelayCommand(() => ShowPage("Graphics", "Graphics & Performance", Ioc.Default.GetRequiredService<GraphicsViewModel>())), "menuGraphics"));
Group("Scripts", "Script Loader", "Scheduler", "Script Repo");
Group("Fight", "Skills", "Stats", "Runtime", "Auto");
Group("Items",
"Loadouts Manager",
"Loader", "Grabber", "Current Drops", "Junk Items", "Fast Travel");
Group("Accounts and Army", "Army", "Butler");
Group("Game",
new ShellMenuEntry("Open Bank", new RelayCommand(OpenBank), "menuBank"));
Group("Help",
new ShellMenuEntry("Support the developer", new RelayCommand(() => { IsMenuOpen = false; OpenSupport(); }), "menuOther"),
new ShellMenuEntry("Bot tools guide", new RelayCommand(OpenBotGuide), "menuBotGuide"),
new ShellMenuEntry("What's new", new RelayCommand(() => { IsMenuOpen = false; Views.WhatsNewWindow.ShowNow(); }), "menuOther"),
"Logs", "Notification Center");
Group("More", skua.Values.ToArray<object>());
List<ShellMenuEntry> pluginEntries = new() { new ShellMenuEntry("Manage Plugins", new RelayCommand(() => OpenManaged("Plugins")), "menuManagePlugins") };
foreach (IMainMenuItemViewModel plugin in MainMenu.Plugins.Where(p => p.Header != "View Plugins"))
pluginEntries.Add(new ShellMenuEntry(plugin.Header, plugin.Command, "menuPlugin"));
MenuGroups.Add(new ShellMenuGroup("Plugins", pluginEntries));
MenuGroups.Add(new ShellMenuGroup("Session", new[]
{
new ShellMenuEntry("Exit MVS", ConfirmExitCommand, "menuOther")
}));
}
private static readonly HashSet<string> DesktopOnlyEntries = new() { "HotKeys", "Interceptor" };
private static readonly HashSet<string> DeveloperEntries = new() { "Console", "Spammer", "Logger" };
private static readonly HashSet<string> OnRails = new() { "Game" };
private RailAction? _dropsAction;
private static void ToggleDrops()
=> Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand("{\"t\":\"drops\"}");
private void HookDrops()
{
Skua.Core.Interfaces.IFlashUtil flash = Ioc.Default.GetRequiredService<Skua.Core.Interfaces.IFlashUtil>();
flash.FlashCall += (function, args) =>
{
if (function == "loaded")
{
_ = Task.Run(() =>
{
try { flash.Call("mvsDropsOn", true); }
catch (Exception ex) { System.Diagnostics.Trace.WriteLine($"[Drops] {ex.Message}"); }
});
}
else if (function == "mvsPadNav" && args is { Length: > 0 })
{
Input.GamepadService.Instance.SetGameNav(args[0]?.ToString() == "1");
}
else if (function == "mvsDrops" && args is { Length: > 0 })
{
int count = 0;
try { count = Newtonsoft.Json.Linq.JArray.Parse(args[0]?.ToString() ?? "[]").Count; }
catch { }
Dispatcher.UIThread.Post(() => { if (_dropsAction is not null) _dropsAction.Badge = count; });
}
else if (function == "mvsOption" && args is { Length: > 0 })
{
string raw = string.Join(",", args.Select(a => a?.ToString()));
if (raw.Contains("mvsDrops:"))
{
bool on = !raw.Contains("mvsDrops:off");
Dispatcher.UIThread.Post(() => SetDropsRail(on));
}
if (raw.Contains("mvsSidebar:"))
{
bool on = !raw.Contains("mvsSidebar:off");
Dispatcher.UIThread.Post(() => SidebarOn = on);
}
}
};
_ = Task.Run(() => { try { flash.Call("mvsDropsOn", true); } catch { } });
}
private void SetDropsRail(bool on)
{
if (_dropsAction is null || _gameRight.Contains(_dropsAction) == on)
return;
if (on)
_gameRight.Insert(Math.Min(1, _gameRight.Count), _dropsAction);
else
_gameRight.Remove(_dropsAction);
ApplyRails();
}
private void OpenBank()
{
IsMenuOpen = false;
_ = Task.Run(() =>
{
try
{
if (!_bot.Player.LoggedIn)
return;
Skua.Core.Interfaces.IFlashUtil flash = Ioc.Default.GetRequiredService<Skua.Core.Interfaces.IFlashUtil>();
if (string.Equals(flash.GetGameObject<string>("ui.mcPopup.currentLabel"), "Bank", StringComparison.OrdinalIgnoreCase))
flash.CallGameFunction("world.toggleBank");
else
Ioc.Default.GetRequiredService<IScriptBank>().Open();
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Bank] open failed: {ex.Message}");
}
});
}
private void OnScriptLoaderChanged(object? sender, PropertyChangedEventArgs e)
{
if (e.PropertyName == nameof(ScriptLoaderViewModel.ToggleScriptText))
{
OnPropertyChanged(nameof(ToggleScriptText));
OnPropertyChanged(nameof(IsScriptRunning));
}
}
private bool _wasLoggedIn;
private int _refreshingStatus;
private DateTime _lastBgStatusUtc = DateTime.MinValue;
private bool _wasInBackground;
private string? _lastPostedStatus;
private bool _lastPostedLoggedIn;
private bool _lastPostedRunning;
private string? _lastPostedToggle;
private void RefreshStatus()
{
bool inBg = Platform.BotControl.InBackground;
if (inBg)
{
_wasInBackground = true;
if ((DateTime.UtcNow - _lastBgStatusUtc).TotalSeconds < 6)
return;
_lastBgStatusUtc = DateTime.UtcNow;
}
else if (_wasInBackground)
{
_wasInBackground = false;
_lastBgStatusUtc = DateTime.MinValue;
}
if (Interlocked.CompareExchange(ref _refreshingStatus, 1, 0) != 0)
return;
_ = Task.Run(() =>
{
string text;
bool loggedIn = false;
try
{
try
{
loggedIn = _bot.Player.LoggedIn;
if (loggedIn && !_wasLoggedIn)
{
_ = Task.Delay(4000).ContinueWith(_ => Dispatcher.UIThread.Post(() => Ioc.Default.GetService<GraphicsViewModel>()?.Apply()));
Platform.ArmyGlobal.OnLogin();
}
_wasLoggedIn = loggedIn;
Platform.Streamer.Refresh();
string realName = loggedIn ? _bot.Player.Username : string.Empty;
if (loggedIn)
Platform.Streamer.RememberOwn(realName, _bot.Player.Guild);
string name = loggedIn && IsStreamerMode ? Platform.Streamer.HeaderAlias : realName;
string map = loggedIn ? _bot.Map.Name : string.Empty;
text = loggedIn ? $"{name} · {map} · {_bot.Player.Cell}" : "Not logged in";
if (!Platform.BotControl.InBackground)
PostStreamerMode();
IScriptManager scripts = Ioc.Default.GetRequiredService<IScriptManager>();
Platform.ArmyRunAll.Poll(loggedIn);
(string runId, string runState, string runError) = Platform.ArmyRunAll.Report(scripts.ScriptRunning);
Army.Publish(new Army.ClientStatus(Army.Slot, loggedIn, realName, map, scripts.LoadedScript ?? string.Empty, scripts.ScriptRunning,
runId, runState, runError));
}
catch
{
text = "Loading...";
}
if (!Army.IsFirst)
text = $"{Army.Label(Army.Slot)} · {text}";
bool running = false;
try { running = Ioc.Default.GetRequiredService<IScriptManager>().ScriptRunning; } catch { }
string toggle = ScriptLoader.ToggleScriptText;
if (Platform.BotControl.InBackground)
{
_lastPostedStatus = null;
return;
}
if (text == _lastPostedStatus && loggedIn == _lastPostedLoggedIn
&& running == _lastPostedRunning && toggle == _lastPostedToggle)
return;
_lastPostedStatus = text;
_lastPostedLoggedIn = loggedIn;
_lastPostedRunning = running;
_lastPostedToggle = toggle;
Dispatcher.UIThread.Post(() =>
{
StatusText = text;
IsLoggedIn = loggedIn;
OnPropertyChanged(nameof(ToggleScriptText));
OnPropertyChanged(nameof(IsScriptRunning));
});
}
finally
{
Interlocked.Exchange(ref _refreshingStatus, 0);
}
});
}
}
