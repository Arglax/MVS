using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Skua.Core.Flash;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Models;
using System.Collections.Immutable;
using System.Collections.Specialized;
using System.Linq.Expressions;
using System.Reflection;
namespace Skua.Core.Scripts;
public partial class ScriptOption : ObservableRecipient, IScriptOption, IOptionDictionary
{
private ScriptOption(Lazy<IFlashUtil> flash)
{
_lazyFlash = flash;
}
public ScriptOption(
Lazy<IFlashUtil> flash,
ISettingsService settingsService)
{
_lazyFlash = flash;
_settingsService = settingsService;
_isInitializing = true;
GetOptions();
OptionDictionary = GenerateDictionary().ToImmutableDictionary();
StrongReferenceMessenger.Default.Register<ScriptOption, ScriptStoppedMessage, int>(this, (int)MessageChannels.ScriptStatus, ScriptStopped);
StrongReferenceMessenger.Default.Register<ScriptOption, MapChangedMessage, int>(this, (int)MessageChannels.GameEvents, MapChanged);
StrongReferenceMessenger.Default.Register<ScriptOption, LoginMessage, int>(this, (int)MessageChannels.GameEvents, LoggedIn);
_isInitializing = false;
}
private bool _reapplyShowFPS;
private void LoggedIn(ScriptOption recipient, LoginMessage message)
{
recipient._reapplyShowFPS = recipient._showFPS;
}
private void MapChanged(ScriptOption recipient, MapChangedMessage message)
{
if (recipient._reapplyShowFPS)
{
recipient._reapplyShowFPS = false;
try { recipient.Flash.SetGameObject("ui.mcFPS.visible", true); } catch { }
}
if (recipient.StreamerMode && !HostInBackground)
{
Task.Run(async () =>
{
await Task.Delay(1000);
if (HostInBackground)
return;
try
{
var rawMapName = recipient._lazyFlash.Value.GetGameObject<string>("world.strMapName") ?? "";
if (!string.IsNullOrEmpty(rawMapName) && rawMapName != "null")
{
var cleanMapName = rawMapName.Length > 1
? char.ToUpper(rawMapName[0]) + rawMapName.Substring(1).ToLower()
: rawMapName.ToUpper();
recipient._lazyFlash.Value.Call("setGameObject", "ui.mcInterface.areaList.title.t1.text", cleanMapName);
}
}
catch { }
});
}
}
public static bool KeepLoggedIn = false;
public static volatile bool ReloginAllowed = true;
public static Action<bool>? UserAutoReloginChanged;
public static volatile bool ReloginServerExplicitlyChosen;
public static volatile bool HostInBackground;
private void ScriptStopped(ScriptOption recipient, ScriptStoppedMessage message)
{
recipient.AutoRelogin = KeepLoggedIn && ReloginAllowed;
recipient.LagKiller = false;
recipient.LagKiller = true;
recipient.LagKiller = false;
recipient.AggroAllMonsters = false;
recipient.AggroMonsters = false;
recipient.SkipCutscenes = false;
}
private readonly Lazy<IFlashUtil> _lazyFlash;
private readonly ISettingsService _settingsService;
private Dictionary<string, string>? _userOptions;
private bool _isInitializing;
private IFlashUtil Flash => _lazyFlash.Value;
public ImmutableDictionary<string, Func<object>> OptionDictionary { get; }
[ObservableProperty]
private bool _attackWithoutTarget;
private bool _acceptACDrops;
public bool AcceptACDrops
{
get => _acceptACDrops;
set => SetProperty(ref _acceptACDrops, value, true);
}
private bool _acceptAllDrops;
public bool AcceptAllDrops
{
get => _acceptAllDrops;
set
{
if (SetProperty(ref _acceptAllDrops, value, true) && value)
RejectAllDrops = false;
}
}
private bool _rejectAllDrops;
public bool RejectAllDrops
{
get => _rejectAllDrops;
set
{
if (SetProperty(ref _rejectAllDrops, value, true) && value)
AcceptAllDrops = false;
}
}
[ObservableProperty]
private bool _restPackets;
[ObservableProperty]
private bool _safeTimings = true;
[CallBinding("skipCutscenes", UseValue = false, Get = false, HasSetter = true)]
private bool _skipCutscenes;
[ObservableProperty]
private bool _privateRooms;
[CallBinding("magnetize", UseValue = false, Get = false, HasSetter = true)]
private bool _magnetise;
[CallBinding("killLag", Get = false, HasSetter = true)]
private bool _lagKiller;
[ObjectBinding("stage.frameRate", Get = false, HasSetter = true)]
private int _setFPS = 30;
[ObjectBinding("ui.mcFPS.visible", HasSetter = true)]
private bool _showFPS = false;
[ObservableProperty]
private bool _aggroMonsters;
[ObservableProperty]
private bool _aggroAllMonsters;
[CallBinding("infiniteRange", UseValue = false, Get = false, HasSetter = true)]
private bool _infiniteRange;
[ModuleBinding("DisableFX")]
private bool _disableFX;
private bool _autoRelogin;
public bool AutoRelogin
{
get => _autoRelogin;
set => SetProperty(ref _autoRelogin, ReloginAllowed && value, true);
}
[ObservableProperty]
private bool _autoReloginAny;
[ObservableProperty]
private bool _retryRelogin = true;
[ObservableProperty]
private bool _safeRelogin;
[ObservableProperty]
private bool _reloginFallback;
[ModuleBinding("DisableCollisions")]
private bool _disableCollisions;
[CallBinding("disableDeathAd", Get = false, HasSetter = true)]
private bool _disableDeathAds;
[ObservableProperty]
private bool _headlessMode;
[ObservableProperty]
private bool _enableScriptWatchdog = true;
[ObservableProperty]
private int _scriptWatchdogTimeout = 300;
[ObservableProperty]
private bool _watchdogAutoRestart = true;
[ObservableProperty]
private bool _watchdogDiscordAlerts = true;
partial void OnHeadlessModeChanged(bool value)
{
try
{
if (value)
{
_lazyFlash.Value.Call("setGameObject", "stage.frameRate", 2);
_lazyFlash.Value.Call("setGameObject", "stage.quality", "LOW");
_lazyFlash.Value.Call("setGameObject", "world.rootClass.mixer.soundTransform.volume", 0);
Skua.Core.Utils.MemoryUtils.TrimWorkingSet();
}
else
{
_lazyFlash.Value.Call("setGameObject", "stage.frameRate", 30);
_lazyFlash.Value.Call("setGameObject", "stage.quality", "HIGH");
_lazyFlash.Value.Call("setGameObject", "world.rootClass.mixer.soundTransform.volume", 1);
}
}
catch { }
}
private bool _streamerMode;
public bool StreamerMode
{
get => _streamerMode;
set
{
if (SetProperty(ref _streamerMode, value, true))
{
ApplyStreamerMode(value);
if (!_isInitializing)
Save();
}
}
}
public static string StreamerName = "VibeSkuaUser";
public static string StreamerGuild = "Hidden";
public static Func<string, string>? DisplayMask;
public static string Mask(string? text) => text is null ? string.Empty : DisplayMask?.Invoke(text) ?? text;
public static Func<string, string>? DisplayUnmask;
public static string Unmask(string? text) => text is null ? string.Empty : DisplayUnmask?.Invoke(text) ?? text;
public static bool NameTagsDrawnByHost = false;
private string _originalName = string.Empty;
private string _originalGuild = string.Empty;
private bool _originalHidePlayers = false;
private CancellationTokenSource? _streamerModeCts;
private void ApplyStreamerMode(bool enabled)
{
if (enabled)
{
if (CustomName != "Hidden" && CustomName != StreamerName)
_originalName = CustomName;
if (CustomGuild != StreamerGuild)
_originalGuild = CustomGuild;
_originalHidePlayers = HidePlayers;
HidePlayers = true;
if (!NameTagsDrawnByHost)
{
CustomName = StreamerName;
CustomGuild = StreamerGuild;
}
_streamerModeCts?.Cancel();
_streamerModeCts?.Dispose();
_streamerModeCts = new CancellationTokenSource();
var token = _streamerModeCts.Token;
Task.Run(async () =>
{
string? lastCleanMap = null;
bool hidGold = false;
int goldTick = 0;
while (!token.IsCancellationRequested)
{
if (HostInBackground)
{
hidGold = false;
lastCleanMap = null;
try { await Task.Delay(1500, token); } catch (OperationCanceledException) { break; }
continue;
}
try
{
var flash = _lazyFlash.Value;
if (flash == null) return;
if (!flash.IsWorldLoaded)
{
hidGold = false;
lastCleanMap = null;
await Task.Delay(1500, token);
continue;
}
if (!NameTagsDrawnByHost)
{
flash.Call("setGameObject", "world.myAvatar.pMC.pname.ti.text", StreamerName);
flash.Call("setGameObject", "world.myAvatar.pMC.pname.tg.text", StreamerGuild);
flash.Call("setGameObject", "world.rootClass.ui.mcPortrait.strName.text", StreamerName);
flash.Call("setGameObject", "world.rootClass.ui.mcPortraitTarget.strName.text", "Hidden");
}
if (!hidGold || ++goldTick >= 5)
{
goldTick = 0;
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.mcGold.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.teGold.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.teCoins.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.strGold.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.strCoins.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.txtGold.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.txtCoins.visible", false);
hidGold = true;
}
if (!NameTagsDrawnByHost)
{
flash.Call("setGameObject", "world.rootClass.ui.nc.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.t1.visible", false);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.te.visible", false);
}
var rawMapName = flash.GetGameObject<string>("world.strMapName") ?? "";
if (!string.IsNullOrEmpty(rawMapName) && rawMapName != "null")
{
var cleanMapName = rawMapName.Length > 1
? char.ToUpper(rawMapName[0]) + rawMapName.Substring(1).ToLower()
: rawMapName.ToUpper();
if (!string.Equals(cleanMapName, lastCleanMap, StringComparison.Ordinal))
{
flash.Call("setGameObject", "ui.mcInterface.areaList.title.t1.text", cleanMapName);
lastCleanMap = cleanMapName;
}
}
}
catch { }
try { await Task.Delay(2000, token); } catch (OperationCanceledException) { break; }
}
}, token);
}
else
{
_streamerModeCts?.Cancel();
_streamerModeCts?.Dispose();
_streamerModeCts = null;
if (!NameTagsDrawnByHost)
{
CustomName = _originalName;
CustomGuild = _originalGuild;
}
HidePlayers = _originalHidePlayers;
try
{
var flash = _lazyFlash.Value;
if (flash != null)
{
void RestoreActiveChat()
{
try
{
int mode = 0;
try { mode = flash.GetGameObject<int>("intChatMode"); } catch { }
if (mode == 1)
{
int sub = 0;
try { sub = flash.GetGameObject<int>("chatF.iChatMode"); } catch { }
flash.Call("setGameObject", "ui.nc.visible", sub != 2);
}
else
{
flash.Call("setGameObject", "ui.nc.visible", false);
flash.Call("setGameObject", "ui.mcInterface.t1.visible", true);
flash.Call("setGameObject", "ui.mcInterface.te.visible", false);
}
}
catch { }
}
if (!NameTagsDrawnByHost)
{
RestoreActiveChat();
_ = Task.Delay(120).ContinueWith(_ => RestoreActiveChat());
}
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.mcGold.visible", true);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.teGold.visible", true);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.teCoins.visible", true);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.strGold.visible", true);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.strCoins.visible", true);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.txtGold.visible", true);
flash.Call("setGameObject", "world.rootClass.ui.mcInterface.txtCoins.visible", true);
flash.CallGameFunction("world.setUserData");
}
}
catch { }
}
}
[ObservableProperty]
private bool _useFunctionBasedSkills;
[ModuleBinding("OptimizePlayers")]
private bool _optimizePlayers = true;
[ModuleBinding("HidePlayers")]
private bool _hidePlayers;
private string? _reloginServer = "Twilly";
public string? ReloginServer
{
get => _reloginServer;
set => SetProperty(ref _reloginServer, value, true);
}
[ObjectBinding("world.myAvatar.objData.strUsername", "world.rootClass.ui.mcPortrait.strName.text", "world.myAvatar.pMC.pname.ti.text", Get = false, HasSetter = true, Default = "string.Empty")]
private string _customName = string.Empty;
[ObjectBinding("world.myAvatar.pMC.pname.ti.textColor", Get = false, HasSetter = true, Default = "0xFFFFFF")]
private int _nameColor = 0xFFFFFF;
[ObjectBinding("world.myAvatar.pMC.pname.tg.text", Get = false, HasSetter = true, Default = "string.Empty")]
private string _customGuild = string.Empty;
[ObjectBinding("world.myAvatar.pMC.pname.tg.textColor", Get = false, HasSetter = true)]
public int _guildColor;
[ObjectBinding("world.WALKSPEED", Get = false, HasSetter = true, Default = "8")]
private int _walkSpeed = 8;
[ObservableProperty]
private int _loadTimeout = 30000;
[ObservableProperty]
private int _huntDelay = 1000;
[ObservableProperty]
private int _huntBuffer = 1;
[ObservableProperty]
private int _maximumTries = 10;
[ObservableProperty]
private int _actionDelay = 800;
[ObservableProperty]
private int _privateNumber = 100000;
[ObservableProperty]
private int _joinMapTries = 3;
[ObservableProperty]
private int _questAcceptAndCompleteTries = 30;
[ObservableProperty]
private int _reloginTries = 5;
[ObservableProperty]
private int _reloginTryDelay = 800;
[ObservableProperty]
private int _loginTimeout = 30000;
[ObservableProperty]
private HuntPriorities _HuntPriority = HuntPriorities.None;
public void Save()
{
StringCollection saveOptions = new();
_userOptions ??= new();
foreach (PropertyInfo pi in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
{
if (pi.Name == nameof(OptionDictionary))
continue;
string key = pi.Name;
object? value = pi.GetValue(this);
saveOptions.Add($"{key}={value}");
_userOptions[key] = value?.ToString() ?? string.Empty;
}
_settingsService.Set("UserOptions", saveOptions);
}
public void Reset()
{
if (_userOptions is null)
{
ResetToDefault();
return;
}
string? explicitServer = ReloginServerExplicitlyChosen ? _reloginServer : null;
foreach (PropertyInfo pi in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
{
if (pi.Name == nameof(OptionDictionary))
continue;
if (_userOptions.ContainsKey(pi.Name))
{
if (pi.PropertyType.BaseType == typeof(Enum))
{
pi.SetValue(this, Enum.Parse(pi.PropertyType, _userOptions[pi.Name], true));
continue;
}
pi.SetValue(this, Convert.ChangeType(_userOptions[pi.Name], pi.PropertyType));
}
}
int savedDelay = _settingsService.Get<int>("ReloginTryDelay");
if (savedDelay > 0)
ReloginTryDelay = savedDelay;
if (!string.IsNullOrWhiteSpace(explicitServer))
ReloginServer = explicitServer;
if (KeepLoggedIn || !ReloginAllowed)
AutoRelogin = KeepLoggedIn && ReloginAllowed;
}
public void ResetToDefault()
{
ReloginServerExplicitlyChosen = false;
ScriptOption defaults = new(_lazyFlash);
foreach (PropertyInfo pi in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
{
if (pi.Name == nameof(OptionDictionary))
continue;
pi.SetValue(this, pi.GetValue(defaults), null);
}
if (KeepLoggedIn || !ReloginAllowed)
AutoRelogin = KeepLoggedIn && ReloginAllowed;
}
private void GetOptions()
{
int savedDelay = _settingsService.Get<int>("ReloginTryDelay");
if (savedDelay > 0)
_reloginTryDelay = savedDelay;
StringCollection? userOptions = _settingsService.Get<StringCollection>("UserOptions");
if (userOptions is null)
return;
_userOptions = new();
foreach (string? option in userOptions)
{
if (string.IsNullOrEmpty(option))
continue;
string[] optionKeyValue = option.Split('=', StringSplitOptions.TrimEntries);
_userOptions.Add(optionKeyValue[0], optionKeyValue[1]);
}
Reset();
}
private Dictionary<string, Func<object>> GenerateDictionary()
{
Dictionary<string, Func<object>> dict = new();
foreach (PropertyInfo pi in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
{
if (pi.Name == nameof(OptionDictionary))
continue;
MethodCallExpression methodCall = Expression.Call(Expression.Constant(this), pi.GetGetMethod()!, null);
UnaryExpression convertedExpression = Expression.Convert(methodCall, typeof(object));
Func<object> function = Expression.Lambda<Func<object>>(convertedExpression).Compile();
dict.Add(pi.Name, function);
}
return dict;
}
}
