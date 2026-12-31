using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Skua.App.Avalonia.ViewModels.CoreBotsOptions;
using Skua.App.Avalonia.ViewModels.Options;
using Skua.App.Avalonia.Services;
using Skua.Core.Interfaces;
using Skua.Core.Interfaces.Services;
using Skua.Core.Scripts;
using Skua.Core.Utils;
using Skua.Shared.Avalonia.ViewModels.Options;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
namespace Skua.App.Avalonia.AppStartup;
internal class Options
{
private static readonly Dictionary<string, string> GameOptionDescriptions = new(StringComparer.OrdinalIgnoreCase)
{
{ "EnableScriptWatchdog", "Monitors scripts for silent deadlocks or death freezes and triggers automatic recovery." },
{ "ScriptWatchdogTimeout", "Seconds of zero forward progress before the watchdog triggers recovery (default: 300s / 5m)." },
{ "WatchdogAutoRestart", "Automatically restarts the script if the character remains stuck after soft rescue and map reload." },
{ "WatchdogDiscordAlerts", "Sends an alert to your configured Discord webhook when a script freezes and gets auto-restarted." },
{ "LagKiller", "Hides game animations and stops rendering to minimize CPU and GPU usage." },
{ "HidePlayers", "Hides other players in the room to reduce lag and improve FPS." },
{ "OptimizePlayers", "Optimizes player avatar rendering." },
{ "DisableFX", "Disables visual skill effects, particles, and spell animations." },
{ "DisableCollisions", "Allows your character to walk through walls and map barriers." },
{ "ShowFPS", "Displays the current frames per second on screen." },
{ "SetFPS", "Sets the maximum target frame rate for the game." },
{ "AggroMonsters", "Causes all monsters in the current room to attack you simultaneously." },
{ "AggroAllMonsters", "Provokes all monsters across the entire map at the same time." },
{ "AttackWithoutTarget", "Uses combat skills even without an active monster targeted." },
{ "InfiniteRange", "Allows attacking monsters from anywhere in the current cell." },
{ "Magnetise", "Pulls item drops directly to the player." },
{ "SafeTimings", "Enforces a safety buffer on game actions to prevent disconnects." },
{ "AcceptACDrops", "Automatically accepts any AdventureCoin (AC) item that drops." },
{ "AcceptAllDrops", "Automatically picks up every dropped item." },
{ "RejectAllDrops", "Automatically declines all non-AC item drops." },
{ "AutoRelogin", "Automatically logs back in and resumes if disconnected from the server." },
{ "AutoReloginAny", "Relogs into any available server instead of only the last server." },
{ "ReloginFallback", "Falls back to direct socket connection if the login UI hangs." },
{ "RetryRelogin", "Retries logging in multiple times if the first attempt fails." },
{ "SafeRelogin", "Adds a 1-minute 15-second ghost session delay before relogging." },
{ "ReloginTries", "Maximum number of login attempts before giving up." },
{ "LoginTimeout", "Maximum seconds to wait for authentication and world loading." },
{ "SkipCutscenes", "Automatically skips in-game story cutscenes and dialogs." },
{ "HeadlessMode", "Collapses the Flash viewport to 1x1 pixel to drastically reduce CPU and RAM." },
{ "ReloginServer", "The preferred server to reconnect to during auto-relogin." },
{ "PrivateRooms", "Join private rooms (e.g. map-100000) instead of public rooms. Syncs with CoreBots Options for the logged-in account." },
{ "PrivateNumber", "Room number for private rooms (1000-99999 for shared private, 100000+ for random private). Syncs with CoreBots Options." }
};
private static string GetGameOptionDescription(string binding) =>
GameOptionDescriptions.TryGetValue(binding, out string? desc) ? desc : string.Empty;
internal static GameOptionsViewModel CreateGameOptions(IServiceProvider s)
{
IScriptOption scriptOpt = s.GetService<IScriptOption>()!;
List<DisplayOptionItemViewModelBase> options = new()
{
new CommandOptionItemViewModel<bool>("Upgrade Name Color", "Display your character name in upgrade/member blue colour", "1", CreateBoolCommand(b => Ioc.Default.GetRequiredService<IFlashUtil>().SetGameObject("world.myAvatar.pMC.pname.ti.textColor", b ? 0x8CD5FF : 0xFFFFFF))),
new CommandOptionItemViewModel<bool>("Staff Name Color", "Display your character name in staff/moderator gold colour", "1", CreateBoolCommand(b => Ioc.Default.GetRequiredService<IFlashUtil>().SetGameObject("world.myAvatar.pMC.pname.ti.textColor", b ? 0xFECB38 : 0xFFFFFF))),
new CommandOptionItemViewModel<IRelayCommand>("Reload Map", "Reloads the current map room to refresh monsters and clear stuck states", "4", new RelayCommand(Ioc.Default.GetRequiredService<IScriptMap>().Reload)) { ActionText = "Reload" }
};
foreach (PropertyInfo pi in scriptOpt.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
{
if (pi.Name is nameof(IScriptOption.OptionDictionary) or nameof(ObservableRecipient.IsActive) or nameof(IScriptOption.GuildColor) or nameof(IScriptOption.NameColor) or "IsIpcMessageProcessing" or nameof(IScriptOption.ReloginTryDelay) or nameof(IScriptOption.UseFunctionBasedSkills) or nameof(IScriptOption.ReloginServer))
continue;
if (pi.PropertyType == typeof(bool))
{
PropertyInfo prop = pi;
options.Add(CreateOptionItem<bool>(s, prop.Name, "1", new RelayCommand<bool>(b =>
{
if (prop.Name == nameof(IScriptOption.AutoRelogin))
ScriptOption.UserAutoReloginChanged?.Invoke(b);
prop.SetValue(scriptOpt, b);
if (prop.Name == nameof(IScriptOption.PrivateRooms))
_ = Task.Run(() => CoreBotsViewModel.TryUpdateRoomOptionsOnDisk(b, null));
})));
}
else if (pi.PropertyType == typeof(string))
options.Add(CreateOptionItem<string>(s, pi.Name, "2", new RelayCommand<string>(value => pi.SetValue(scriptOpt, value))));
else if (pi.PropertyType == typeof(int))
{
PropertyInfo prop = pi;
string? suffixText = prop.Name == nameof(IScriptOption.SetFPS) ? "FPS" : prop.Name == nameof(IScriptOption.ScriptWatchdogTimeout) ? "s" : null;
options.Add(CreateOptionItemWithSuffix<int>(s, prop.Name, "3", suffixText, new RelayCommand<string>(value =>
{
if (!int.TryParse(value, out int result))
return;
prop.SetValue(scriptOpt, result);
if (prop.Name == nameof(IScriptOption.PrivateNumber))
_ = Task.Run(() => CoreBotsViewModel.TryUpdateRoomOptionsOnDisk(null, result));
})));
}
}
return new GameOptionsViewModel(options, s.GetService<IScriptServers>()!, scriptOpt);
static RelayCommand<bool> CreateBoolCommand(Action<bool> action) => new(action);
static BindingOptionItemViewModel<T, ScriptOption> CreateOptionItem<T>(IServiceProvider s, string binding, string tag, IRelayCommand command) => new(Label(s, binding), GetGameOptionDescription(binding), tag, binding, (ScriptOption)s.GetRequiredService<IScriptOption>(), command);
static string Label(IServiceProvider s, string binding) => binding == nameof(IScriptOption.AcceptACDrops) ? "Accept AC Drops" : s.GetRequiredService<IDecamelizer>().Decamelize(binding, null);
static BindingOptionItemViewModel<T, ScriptOption> CreateOptionItemWithSuffix<T>(IServiceProvider s, string binding, string tag, string? suffixText, IRelayCommand command)
{
BindingOptionItemViewModel<T, ScriptOption> item = new(s.GetRequiredService<IDecamelizer>().Decamelize(binding, null), GetGameOptionDescription(binding), tag, binding, (ScriptOption)s.GetRequiredService<IScriptOption>(), command)
{
SuffixText = suffixText
};
return item;
}
}
internal static ApplicationOptionsViewModel CreateAppOptions(IServiceProvider s)
{
List<DisplayOptionItemViewModelBase> appOptions = new()
{
CreateSettingOptionItem<bool>("Show Username in Title", "Whether to display logged-in character name in window title", "ShowUsernameInTitle"),
CreateSettingOptionItem<bool>("Auto-jump on Position Change", "Automatically jump when selecting a map cell or pad in the Jump control", "AutoJumpOnPositionChange"),
new CommandOptionItemViewModel<bool>("Grandpa Mode", "Larger, easier-to-read text in logs and packet output", "GrandpaMode", new RelayCommand<bool>(enabled =>
{
ISettingsService settings = Ioc.Default.GetRequiredService<ISettingsService>();
settings.Set("GrandpaMode", enabled);
GrandpaModeState.Set(enabled);
}), Ioc.Default.GetRequiredService<ISettingsService>().Get<bool>("GrandpaMode")),
CreateSettingOptionItem<bool>("Auto Update Scripts", "Whether to auto update scripts when MVS starts (MVS asks first when this is off), needs \"Check for Script Updates\" to be true", "AutoUpdateBotScripts"),
CreateSettingOptionItem<bool>("Check for Script Updates", "Whether to check for script updates when MVS starts", "CheckBotScriptsUpdates"),
CreateSettingOptionItem<bool>("Auto Update Advanced Skill Sets", "Whether to auto update the advanced skill sets (the class skill orders scripts use) when MVS starts, needs \"Check for Advanced Skill Sets Updates\" to be true", "AutoUpdateAdvanceSkillSetsUpdates"),
CreateSettingOptionItem<bool>("Check for Advanced Skill Sets Updates", "Whether to check for new advanced skill sets (the class skill orders scripts use) when MVS starts", "CheckAdvanceSkillSetsUpdates"),
CreateSettingOptionItem<bool>("Auto Update Junk Items", "Whether to auto update junk items when launching the Manager, needs \"Check for Junk Items Updates\" to be true", "AutoUpdateJunkItems"),
CreateSettingOptionItem<bool>("Check for Junk Items Updates", "Whether to check for junk items updates when launching the Manager", "CheckJunkItemsUpdates"),
CreateSettingOptionItem<string>("Discord Webhook URL", "URL to send Discord notifications and live statistics when scripts start, stop, or crash", "DiscordWebhookUrl"),
new CommandOptionItemViewModel<IRelayCommand>("Test Discord Webhook", new AsyncRelayCommand(async () => {
await Ioc.Default.GetRequiredService<IDiscordWebhookService>().TestWebhookAsync();
})) { ActionText = "Test" },
CreateSettingOptionItem<string>("MVS Nexus Webhook URL", "URL to send MVS Nexus notifications and live bot statistics", "NexusWebhookUrl"),
new CommandOptionItemViewModel<IRelayCommand>("Test MVS Nexus Webhook", new AsyncRelayCommand(async () => {
await Ioc.Default.GetRequiredService<IDiscordWebhookService>().TestNexusWebhookAsync();
})) { ActionText = "Test" },
new CommandOptionItemViewModel<bool>("Remote Control Server Enabled", "Run local HTTP server for Android controller and mobile dashboard connectivity", "RemoteControlServerEnabled", new RelayCommand<bool>(enabled =>
{
Ioc.Default.GetRequiredService<ISettingsService>().Set("RemoteControlServerEnabled", enabled);
var remoteService = Ioc.Default.GetService<IRemoteControlService>();
if (enabled)
remoteService?.Start();
else
remoteService?.Stop();
}), s.GetRequiredService<ISettingsService>().Get<bool>("RemoteControlServerEnabled")),
new CommandOptionItemViewModel<int>("Remote Control Server Port", "Port for mobile controller and dashboard (default: 8088)", "RemoteControlPort", "Port", new RelayCommand<string>(value =>
{
if (!int.TryParse(value, out int result) || result < 1024 || result > 65535) return;
Ioc.Default.GetRequiredService<ISettingsService>().Set("RemoteControlPort", result);
var remoteService = Ioc.Default.GetService<IRemoteControlService>();
if (remoteService != null && remoteService.IsRunning)
{
remoteService.Stop();
remoteService.Start();
}
}), s.GetRequiredService<ISettingsService>().Get<int>("RemoteControlPort")),
CreateSettingOptionItem<bool>("Notify on Script Started", "Send alerts and initial statistics when a script starts running", "WebhookNotifyStarted"),
CreateSettingOptionItem<bool>("Notify on Script Stopped", "Send session summary and statistics when a script finishes or stops", "WebhookNotifyStopped"),
CreateSettingOptionItem<bool>("Notify on Script Crashed", "Send alerts when a script crashes with an error", "WebhookNotifyCrashed"),
CreateSettingOptionItem<bool>("Notify on Relog", "Send alerts when MVS disconnects and relogs", "WebhookNotifyRelogged"),
CreateSettingOptionItem<bool>("Notify on Item Drop", "Send webhook notifications (and screenshot) when a specific item drops", "WebhookNotifyItemDrops"),
CreateSettingOptionItem<string>("Drop List", "Comma-separated list of items to notify on drop", "WebhookNotifyItemDropsList"),
CreateSettingOptionItem<bool>("Enable Health Pings", "Whether to send periodic health and bot statistics pings to Discord", "WebhookNotifyHealthPing"),
new CommandOptionItemViewModel<int>("Health Ping Interval", "Minutes between health pings (e.g. 5, 10, 30)", "WebhookPingInterval", "Min", new RelayCommand<string>(value =>
{
if (!int.TryParse(value, out int result) || result < 1) return;
Ioc.Default.GetRequiredService<ISettingsService>().Set("WebhookPingInterval", result);
}), s.GetRequiredService<ISettingsService>().Get<int>("WebhookPingInterval")),
new CommandOptionItemViewModel<int>("Client Animation Frame-rate", "Client side animation frame-rate setting", "ClientAnim", "FPS", new RelayCommand<string>(value =>
{
if (!int.TryParse(value, out int result) || result < 1)
return;
Ioc.Default.GetRequiredService<ISettingsService>().Set("AnimationFrameRate", result);
}), s.GetRequiredService<ISettingsService>().Get<int>("AnimationFrameRate")) { RequiresRestart = true },
new CommandOptionItemViewModel<int>("Wait Between Relogin Attempts", "How long to wait between login attempts when disconnected, in milliseconds", "ReloginTryDelay", "ms", new RelayCommand<string>(value =>
{
if (!int.TryParse(value, out int result) || result < 0)
return;
Ioc.Default.GetRequiredService<ISettingsService>().Set("ReloginTryDelay", result);
Ioc.Default.GetService<IScriptOption>()!.ReloginTryDelay = result;
}), s.GetRequiredService<ISettingsService>().Get<int>("ReloginTryDelay")),
CreateSettingOptionItem<bool>("Relogin Watchdog", OperatingSystem.IsAndroid()
? "Watch for unexpected disconnections, even with no script running, and relog when \"Log back in after a disconnect\" (Accounts) is on. Off leaves relogs to kicks and server logouts"
: "Watch for unexpected disconnections, even with no script running, and relog when Auto Relogin (Game Options) is on. Off leaves relogs to kicks and server logouts", "ReloginWatchdog"),
CreateSettingOptionItem<bool>("Enable Performance Guard", "Locks render pacing, monitors device thermals, and prevents LMK memory kills", "EnablePerformanceGuard"),
new CommandOptionItemViewModel<int>("Target Render FPS", "Target FPS for UI and game render loops (30, 48, 60, or 0 for Unlimited)", "TargetFPS", "FPS", new RelayCommand<string>(value =>
{
if (!int.TryParse(value, out int result) || result < 0) return;
Ioc.Default.GetRequiredService<ISettingsService>().Set("TargetFPS", result);
}), s.GetRequiredService<ISettingsService>().Get<int>("TargetFPS")),
CreateSettingOptionItem<bool>("Auto-throttle on Overheat", "Automatically lower target frame rate when device reaches high temperature", "AutoThrottleOnOverheat"),
CreateSettingOptionItem<bool>("Show Hardware Alerts", "Surface non-intrusive HUD notifications on thermal or low-memory thresholds", "ShowHardwareAlerts"),
new CommandOptionItemViewModel<IRelayCommand>("Clear Flash Cache", "ClearFlashCache", new RelayCommand(() =>
{
string flash = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Adobe", "Flash Player");
string macromedia = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Macromedia", "Flash Player");
if (Directory.Exists(flash))
Directory.Delete(flash, true);
if (Directory.Exists(macromedia))
Directory.Delete(macromedia, true);
})) { ActionText = "Clear" }
};
if (OperatingSystem.IsAndroid())
appOptions.RemoveAll(o => o.Tag is "ShowUsernameInTitle" or "ClientAnim" or "ClearFlashCache" or "CheckJunkItemsUpdates" or "AutoUpdateJunkItems"
or "RemoteControlServerEnabled" or "RemoteControlPort");
return new ApplicationOptionsViewModel(appOptions);
static RelayCommand<T> CreateSettingCommand<T>(string key) => new(b => Ioc.Default.GetRequiredService<ISettingsService>().Set(key, b));
static CommandOptionItemViewModel<T> CreateSettingOptionItem<T>(string content, string description, string key) => new(content, description, key, (IRelayCommand)CreateSettingCommand<T>(key), Ioc.Default.GetRequiredService<ISettingsService>().Get<T>(key));
}
}
