using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using Android.Hardware.Input;
using Android.OS;
using Android.Views;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Flash.Ruffle;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Input;
public sealed class GamepadService : global::Java.Lang.Object, InputManager.IInputDeviceListener
{
private static readonly Dictionary<int, bool> ButtonDeviceCache = new();
public static GamepadService Instance { get; } = new();
private const int MinMotionIntervalMs = 20;
private const float AnalogQuantizeEpsilon = 0.03f;
private const float HatPressThreshold = 0.5f;
private readonly object _stateGate = new();
private readonly List<GamepadDeviceInfo> _devices = new();
private readonly Dictionary<int, DeviceAxisProfile> _axisProfiles = new();
private readonly HashSet<GamepadInputCode> _pressedDigital = new();
private readonly HashSet<GamepadInputCode> _pressedAnalog = new();
private readonly HashSet<GamepadInputCode> _activeUnified = new();
private InputManager? _inputManager;
private bool _started;
private bool _foreground;
private bool _pausedByUser;
private volatile GamepadConfig _config;
private DateTime _configLastWriteUtc;
private bool _readyNoticeShown;
private readonly object _sendGate = new();
private readonly Queue<string> _actionQueue = new();
private string? _pendingMoveJson;
private string? _pendingCursorVelJson;
private bool _draining;
private float _lastSentMoveX;
private float _lastSentMoveY;
private long _lastMoveSentTick;
private float _lastSentCursorVx;
private float _lastSentCursorVy;
private long _lastCursorSentTick;
private float _dpadMoveX;
private float _dpadMoveY;
private float _stickMoveX;
private float _stickMoveY;
private bool _cursorClickHeld;
private bool _cursorRightHeld;
private Action<GamepadInputCode>? _captureCallback;
private int _lastDeviceId = -1;
private bool _lowHealthBuzzed;
private int _maxHealth;
private long _maxHealthReadAt;
private Action? _captureCancelled;
private sealed record DeviceAxisProfile(bool HasZ, bool HasRz, bool HasRx, bool HasRy, bool HasLtrigger, bool HasBrake, bool HasRtrigger, bool HasGas);
private GamepadService()
{
_config = GamepadBindingsStore.Load(null, out _configLastWriteUtc);
}
public event Action? DevicesChanged;
public event Action? ConfigChanged;
public event Action<GamepadAction>? ActionExecuted;
public event Action<GamepadAction>? BindingPressed;
public event Action<GamepadInputCode, bool>? RawButton;
public event Action<float, float, float, float>? RawSticks;
private int _rawWatchers;
private readonly HashSet<GamepadInputCode> _rawAnalogHeld = new();
public void AddRawWatcher() => _rawWatchers++;
public void RemoveRawWatcher()
{
_rawWatchers = Math.Max(0, _rawWatchers - 1);
if (_rawWatchers == 0)
_rawAnalogHeld.Clear();
}
private readonly HashSet<GamepadInputCode> _menuHatHeld = new();
private DispatcherTimer? _menuRepeat;
private GamepadInputCode _menuRepeatCode;
private void MenuHat(MotionEvent ev)
{
float hatX = ev.GetAxisValue(Axis.HatX);
float hatY = ev.GetAxisValue(Axis.HatY);
MenuHatDir(GamepadInputCode.DpadLeft, hatX <= -HatPressThreshold);
MenuHatDir(GamepadInputCode.DpadRight, hatX >= HatPressThreshold);
MenuHatDir(GamepadInputCode.DpadUp, hatY <= -HatPressThreshold);
MenuHatDir(GamepadInputCode.DpadDown, hatY >= HatPressThreshold);
}
private void MenuHatDir(GamepadInputCode code, bool down)
{
if (!(down ? _menuHatHeld.Add(code) : _menuHatHeld.Remove(code)))
return;
if (!down)
{
if (_menuRepeatCode == code)
_menuRepeat?.Stop();
return;
}
if (PadMenuNav.Suspended)
return;
PadMenuNav.Handle(code, true, false);
_menuRepeatCode = code;
_menuRepeat ??= new DispatcherTimer(DispatcherPriority.Input);
_menuRepeat.Stop();
_menuRepeat.Tick -= OnMenuRepeat;
_menuRepeat.Tick += OnMenuRepeat;
_menuRepeat.Interval = TimeSpan.FromMilliseconds(420);
_menuRepeat.Start();
}
private void OnMenuRepeat(object? sender, EventArgs e)
{
if (!_menuHatHeld.Contains(_menuRepeatCode) || PadMenuNav.Suspended || !PadMenuNav.IsActive())
{
_menuRepeat?.Stop();
return;
}
_menuRepeat!.Interval = TimeSpan.FromMilliseconds(130);
PadMenuNav.Handle(_menuRepeatCode, true, true);
}
private void RawAnalog(GamepadInputCode code, bool down)
{
if (down ? _rawAnalogHeld.Add(code) : _rawAnalogHeld.Remove(code))
RawButton?.Invoke(code, down);
}
private void RaiseRawMotion(MotionEvent ev, GamepadConfig cfg)
{
try
{
DeviceAxisProfile profile = GetProfile(ev.DeviceId, ev.Device);
float hatX = ev.GetAxisValue(Axis.HatX);
float hatY = ev.GetAxisValue(Axis.HatY);
RawAnalog(GamepadInputCode.DpadLeft, hatX <= -HatPressThreshold);
RawAnalog(GamepadInputCode.DpadRight, hatX >= HatPressThreshold);
RawAnalog(GamepadInputCode.DpadUp, hatY <= -HatPressThreshold);
RawAnalog(GamepadInputCode.DpadDown, hatY >= HatPressThreshold);
float lt = ReadTriggerAxis(ev, profile.HasLtrigger, profile.HasBrake, Axis.Ltrigger, Axis.Brake);
float rt = ReadTriggerAxis(ev, profile.HasRtrigger, profile.HasGas, Axis.Rtrigger, Axis.Gas);
RawAnalog(GamepadInputCode.TriggerLeft, lt >= cfg.TriggerThreshold);
RawAnalog(GamepadInputCode.TriggerRight, rt >= cfg.TriggerThreshold);
(float rx, float ry) = ReadRightStickAxes(ev, profile);
RawSticks?.Invoke(ev.GetAxisValue(Axis.X), ev.GetAxisValue(Axis.Y), rx, ry);
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] live picture read failed: {ex.Message}");
}
}
public GamepadConfig Config
{
get
{
lock (_stateGate)
return _config.Clone();
}
}
public IReadOnlyList<GamepadDeviceInfo> ConnectedDevices
{
get
{
lock (_stateGate)
return _devices.ToArray();
}
}
public bool HasConnectedController
{
get
{
lock (_stateGate)
return _devices.Count > 0;
}
}
public bool IsPaused
{
get => _pausedByUser;
set
{
if (_pausedByUser == value)
return;
_pausedByUser = value;
if (value)
ReleaseAllHeldInputs();
ConfigChanged?.Invoke();
}
}
public bool IsCapturing => _captureCallback is not null;
public ControllerKind GlyphKind => _config.GlyphStyle switch
{
GamepadGlyphStyle.PlayStation => ControllerKind.PlayStation,
GamepadGlyphStyle.Xbox => ControllerKind.Xbox,
GamepadGlyphStyle.Nintendo => ControllerKind.Nintendo,
GamepadGlyphStyle.Generic => ControllerKind.Generic,
_ => PrimaryControllerKind,
};
public ControllerKind PrimaryControllerKind
{
get
{
lock (_stateGate)
return _devices.Count > 0 ? _devices[0].Kind : ControllerKind.Generic;
}
}
public void Initialize(Context context)
{
if (_started)
{
RefreshConnectedDevices(notifyToast: false);
return;
}
_started = true;
CommunityToolkit.Mvvm.Messaging.StrongReferenceMessenger.Default.Register<GamepadService, Skua.Core.Messaging.PlayerDeathMessage, int>(
this, (int)Skua.Core.Messaging.MessageChannels.GameEvents, static (r, _) => r.OnPlayerDied());
CommunityToolkit.Mvvm.Messaging.StrongReferenceMessenger.Default.Register<GamepadService, Skua.Core.Messaging.PlayerHealthMessage, int>(
this, (int)Skua.Core.Messaging.MessageChannels.GameEvents, static (r, m) => r.OnPlayerHealth(m.Health));
try
{
Context appContext = context.ApplicationContext ?? context;
_inputManager = appContext.GetSystemService(Context.InputService) as InputManager;
_inputManager?.RegisterInputDeviceListener(this, new Handler(Looper.MainLooper!));
RefreshConnectedDevices(notifyToast: false);
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] initialize failed: {ex.Message}");
}
}
public void Shutdown()
{
_foreground = false;
ReleaseAllHeldInputs();
CancelCapture();
}
public void SetForeground(bool foreground)
{
_foreground = foreground;
if (foreground)
ReloadConfigIfExternalChange();
else
ReleaseAllHeldInputs();
}
public void ReloadConfigIfExternalChange()
{
try
{
string path = GamepadBindingsStore.DefaultConfigPath;
if (!System.IO.File.Exists(path))
return;
DateTime writeUtc = System.IO.File.GetLastWriteTimeUtc(path);
if (writeUtc <= _configLastWriteUtc)
return;
GamepadConfig reloaded = GamepadBindingsStore.Load(path, out DateTime loadedUtc);
lock (_stateGate)
{
_config = reloaded;
_configLastWriteUtc = loadedUtc;
}
ConfigChanged?.Invoke();
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] config reload failed: {ex.Message}");
}
}
public void UpdateConfig(Func<GamepadConfig, GamepadConfig> mutator)
{
GamepadConfig updated;
bool disabled;
lock (_stateGate)
{
updated = GamepadBindingsStore.Sanitize(mutator(_config.Clone()));
_config = updated;
_configLastWriteUtc = GamepadBindingsStore.Save(updated);
disabled = !updated.Enabled;
}
if (disabled)
ReleaseAllHeldInputs();
ConfigChanged?.Invoke();
}
public void ApplyPreset(string presetId)
=> UpdateConfig(current =>
{
GamepadConfig next = GamepadCatalog.CreatePreset(presetId);
next.Enabled = current.Enabled;
next.Deadzone = current.Deadzone;
next.TriggerThreshold = current.TriggerThreshold;
next.CursorSensitivity = current.CursorSensitivity;
next.AutoHideCursor = current.AutoHideCursor;
next.InvertCursorY = current.InvertCursorY;
next.Vibration = current.Vibration;
next.GlyphStyle = current.GlyphStyle;
next.Name = GamepadCatalog.PresetName(presetId);
return next;
});
public void ApplyShared(GamepadConfig shared)
=> UpdateConfig(current =>
{
GamepadConfig next = current.Clone();
next.PresetId = GamepadCatalog.PresetCustom;
next.Name = shared.Name;
next.StickMode = shared.StickMode;
next.DpadRails = shared.DpadRails;
next.RightStickTarget = shared.RightStickTarget;
next.RightStickMenu = shared.RightStickMenu;
next.Bindings = new Dictionary<GamepadAction, GamepadInputCode>(shared.Bindings);
return next;
});
public void BeginCapture(Action<GamepadInputCode> onCaptured, Action? onCancelled = null)
{
CancelCapture();
_captureCallback = onCaptured;
_captureCancelled = onCancelled;
}
public void CancelCapture()
{
Action? cancel = Interlocked.Exchange(ref _captureCancelled, null);
_captureCallback = null;
if (cancel is not null)
Dispatcher.UIThread.Post(cancel);
}
public void OnInputDeviceAdded(int deviceId) => RefreshConnectedDevices(notifyToast: true);
public void OnInputDeviceChanged(int deviceId) => RefreshConnectedDevices(notifyToast: false);
public void OnInputDeviceRemoved(int deviceId)
{
RefreshConnectedDevices(notifyToast: true);
ReleaseAllHeldInputs();
}
public void RefreshConnectedDevices(bool notifyToast)
{
List<GamepadDeviceInfo> found = new();
Dictionary<int, DeviceAxisProfile> profiles = new();
int prevCount;
lock (ButtonDeviceCache)
ButtonDeviceCache.Clear();
try
{
int[]? ids = InputDevice.GetDeviceIds();
if (ids is not null)
{
foreach (int id in ids)
{
InputDevice? dev = InputDevice.GetDevice(id);
if (dev is null || !IsGamepadDevice(dev))
continue;
string name = string.IsNullOrWhiteSpace(dev.Name) ? $"Controller #{id}" : dev.Name.Trim();
foreach (string part in new[] { " Touchpad", " Motion Sensors" })
{
if (name.EndsWith(part, StringComparison.OrdinalIgnoreCase) && name.Length > part.Length)
name = name[..^part.Length].Trim();
}
ControllerKind kind = GamepadCatalog.ClassifyVendor(dev.VendorId, name);
found.Add(new GamepadDeviceInfo(id, name, dev.VendorId, dev.ProductId, kind, DescribeLink(dev)));
profiles[id] = BuildAxisProfile(dev);
}
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] device scan failed: {ex.Message}");
}
string? addedName = null;
lock (_stateGate)
{
prevCount = _devices.Count;
if (found.Count > prevCount && found.Count > 0)
addedName = found[^1].Name;
_devices.Clear();
_devices.AddRange(found);
_axisProfiles.Clear();
foreach (KeyValuePair<int, DeviceAxisProfile> p in profiles)
_axisProfiles[p.Key] = p.Value;
}
if (notifyToast && _foreground && addedName is not null)
{
_readyNoticeShown = true;
PostConnectedNotice(addedName);
Rumble(found[^1].DeviceId, 160, 200);
}
DevicesChanged?.Invoke();
}
public bool HandleKeyEvent(KeyEvent? e)
{
if (e is null || e.IsSystem)
return false;
if (!IsControllerKeyEvent(e))
return false;
EnsureDeviceTracked(e.Device);
GamepadInputCode code = MapKeyCode(e.KeyCode);
if (code == GamepadInputCode.None)
return false;
bool isDown = e.Action == KeyEventActions.Down;
bool isUp = e.Action == KeyEventActions.Up;
if (!isDown && !isUp)
return false;
_lastDeviceId = e.DeviceId;
if (_rawWatchers > 0 && (isUp || e.RepeatCount == 0))
RawButton?.Invoke(code, isDown);
if (_captureCallback is { } callback)
{
if (isDown && e.RepeatCount == 0)
{
_captureCallback = null;
_captureCancelled = null;
Rumble(e.DeviceId, 70, 160);
Dispatcher.UIThread.Post(() => callback(code));
}
return true;
}
GamepadConfig cfg = _config;
if (!cfg.Enabled)
return false;
if (_pausedByUser)
{
GamepadAction? action = cfg.FindAction(code);
if (isDown && e.RepeatCount == 0 && action == GamepadAction.ToggleGamepadPause)
{
ExecuteAction(GamepadAction.ToggleGamepadPause, pressed: true);
return true;
}
return false;
}
if (_foreground && PadMenuNav.Suspended && PadMenuNav.IsActive())
{
ReleaseAllHeldInputs();
return true;
}
if (!CanDispatchToGame(code, cfg))
{
if (isDown && e.RepeatCount == 0 && cfg.FindAction(code) is { } shown)
BindingPressed?.Invoke(shown);
if (_foreground && PadMenuNav.IsActive() && PadMenuNav.Handle(code, isDown, e.RepeatCount > 0))
{
if (isUp && (_pressedDigital.Remove(code) && !_pressedAnalog.Contains(code)))
_activeUnified.Remove(code);
ReleaseAllHeldInputs();
return true;
}
if (isUp && (_pressedDigital.Remove(code) && !_pressedAnalog.Contains(code)))
_activeUnified.Remove(code);
ReleaseAllHeldInputs();
return false;
}
if (isDown)
{
if (e.RepeatCount > 0)
return true;
if (_pressedDigital.Add(code) && _activeUnified.Add(code))
OnInputStateChanged(code, pressed: true, cfg);
}
else if (isUp)
{
if (_pressedDigital.Remove(code) && !_pressedAnalog.Contains(code) && _activeUnified.Remove(code))
OnInputStateChanged(code, pressed: false, cfg);
}
return true;
}
public bool HandleGenericMotionEvent(MotionEvent? ev)
{
if (ev is null || ev.Action != MotionEventActions.Move || !IsJoystickMotionEvent(ev))
return false;
EnsureDeviceTracked(ev.Device);
GamepadConfig cfg = _config;
_lastDeviceId = ev.DeviceId;
if (_rawWatchers > 0)
RaiseRawMotion(ev, cfg);
if (_captureCallback is { } callback)
{
GamepadInputCode? captured = DetectAnalogCaptureInput(ev, cfg.TriggerThreshold);
if (captured is { } hit)
{
_captureCallback = null;
_captureCancelled = null;
Rumble(ev.DeviceId, 70, 160);
Dispatcher.UIThread.Post(() => callback(hit));
}
return true;
}
if (!cfg.Enabled || _pausedByUser || !CanDispatchToGame(GamepadInputCode.None, cfg))
{
ReleaseAllHeldInputs();
if (cfg.Enabled && !_pausedByUser && _foreground && PadMenuNav.IsActive())
{
MenuHat(ev);
return true;
}
return false;
}
DeviceAxisProfile profile = GetProfile(ev.DeviceId, ev.Device);
float hatX = ev.GetAxisValue(Axis.HatX);
float hatY = ev.GetAxisValue(Axis.HatY);
UpdateAnalogDigitalState(GamepadInputCode.DpadLeft, hatX <= -HatPressThreshold, cfg);
UpdateAnalogDigitalState(GamepadInputCode.DpadRight, hatX >= HatPressThreshold, cfg);
UpdateAnalogDigitalState(GamepadInputCode.DpadUp, hatY <= -HatPressThreshold, cfg);
UpdateAnalogDigitalState(GamepadInputCode.DpadDown, hatY >= HatPressThreshold, cfg);
float lt = ReadTriggerAxis(ev, profile.HasLtrigger, profile.HasBrake, Axis.Ltrigger, Axis.Brake);
float rt = ReadTriggerAxis(ev, profile.HasRtrigger, profile.HasGas, Axis.Rtrigger, Axis.Gas);
bool ltNow = GamepadMath.NextTriggerPressed(_pressedAnalog.Contains(GamepadInputCode.TriggerLeft), lt, cfg.TriggerThreshold);
bool rtNow = GamepadMath.NextTriggerPressed(_pressedAnalog.Contains(GamepadInputCode.TriggerRight), rt, cfg.TriggerThreshold);
UpdateAnalogDigitalState(GamepadInputCode.TriggerLeft, ltNow, cfg);
UpdateAnalogDigitalState(GamepadInputCode.TriggerRight, rtNow, cfg);
float rawLx = ev.GetAxisValue(Axis.X);
float rawLy = ev.GetAxisValue(Axis.Y);
(float lx, float ly) = GamepadMath.ApplyRadialDeadzone(rawLx, rawLy, cfg.Deadzone);
(float rawRx, float rawRy) = ReadRightStickAxes(ev, profile);
(float rx, float ry) = GamepadMath.ApplyRadialDeadzone(rawRx, rawRy, cfg.Deadzone);
float moveX = 0f, moveY = 0f, cursorRawX = 0f, cursorRawY = 0f;
switch (cfg.StickMode)
{
case GamepadStickMode.Move:
moveX = lx; moveY = ly;
cursorRawX = rx; cursorRawY = ry;
break;
case GamepadStickMode.SwapSticks:
moveX = rx; moveY = ry;
cursorRawX = lx; cursorRawY = ly;
break;
case GamepadStickMode.CursorOnly:
cursorRawX = lx; cursorRawY = ly;
if (ry != 0f)
{
long now = global::System.Environment.TickCount64;
if (Math.Abs(ry) > 0.35f && now - _lastCursorSentTick >= 80)
{
_lastCursorSentTick = now;
SendCursorWheel(ry > 0 ? 2 : -2);
}
}
break;
}
_stickMoveX = moveX;
_stickMoveY = moveY;
PushCombinedMovement();
if (PadMenuNav.RailActive && (moveX != 0f || moveY != 0f))
PadMenuNav.RailOff();
(float vx, float vy) = GamepadMath.ApplyCursorCurve(cursorRawX, cursorRawY, cfg.InvertCursorY);
PushCursorVelocity(vx, vy, cfg);
return true;
}
public void ReleaseAllHeldInputs()
{
bool hadMove = _lastSentMoveX != 0f || _lastSentMoveY != 0f || _dpadMoveX != 0f || _dpadMoveY != 0f || _stickMoveX != 0f || _stickMoveY != 0f;
bool hadCursor = _lastSentCursorVx != 0f || _lastSentCursorVy != 0f || _cursorClickHeld || _cursorRightHeld;
lock (_stateGate)
{
_pressedDigital.Clear();
_pressedAnalog.Clear();
_activeUnified.Clear();
}
_dpadMoveX = 0f;
_dpadMoveY = 0f;
_stickMoveX = 0f;
_stickMoveY = 0f;
_lastSentMoveX = 0f;
_lastSentMoveY = 0f;
_lastSentCursorVx = 0f;
_lastSentCursorVy = 0f;
_cursorClickHeld = false;
_cursorRightHeld = false;
if (hadMove || hadCursor)
EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"release\"}");
}
private void UpdateAnalogDigitalState(GamepadInputCode code, bool pressed, GamepadConfig cfg)
{
if (pressed)
{
if (_pressedAnalog.Add(code) && _activeUnified.Add(code))
OnInputStateChanged(code, pressed: true, cfg);
}
else
{
if (_pressedAnalog.Remove(code) && !_pressedDigital.Contains(code) && _activeUnified.Remove(code))
OnInputStateChanged(code, pressed: false, cfg);
}
}
private volatile bool _gameNav;
private readonly HashSet<GamepadInputCode> _navHeld = new();
public void SetGameNav(bool open) => _gameNav = open;
private static string? NavKey(GamepadInputCode code) => code switch
{
GamepadInputCode.DpadUp => "up",
GamepadInputCode.DpadDown => "down",
GamepadInputCode.DpadLeft => "left",
GamepadInputCode.DpadRight => "right",
GamepadInputCode.ButtonA => "ok",
GamepadInputCode.ButtonB => "back",
GamepadInputCode.ButtonX => "equip",
GamepadInputCode.ButtonY => "unequip",
GamepadInputCode.ButtonL1 => "prev",
GamepadInputCode.ButtonR1 => "next",
_ => null
};
private void OnInputStateChanged(GamepadInputCode code, bool pressed, GamepadConfig cfg)
{
if (NavKey(code) is { } nav && (pressed ? _gameNav && _navHeld.Add(code) : _navHeld.Remove(code)))
{
EnqueueCommand($"{{\"t\":\"gamepad\",\"op\":\"nav\",\"k\":\"{nav}\",\"down\":{(pressed ? "true" : "false")},\"kind\":\"{GlyphKind}\"}}");
return;
}
if (code is GamepadInputCode.ButtonA or GamepadInputCode.ButtonB
&& (pressed ? PadMenuNav.RailActive && _railHeld.Add(code) : _railHeld.Remove(code)))
{
if (pressed)
PadMenuNav.RailKey(code);
return;
}
GamepadAction? action = cfg.FindAction(code);
if (action is null)
{
if (pressed && cfg.DpadRails && code is GamepadInputCode.DpadUp or GamepadInputCode.DpadDown or GamepadInputCode.DpadLeft or GamepadInputCode.DpadRight)
PadMenuNav.RailKey(code);
return;
}
ExecuteAction(action.Value, pressed);
}
private readonly HashSet<GamepadInputCode> _railHeld = new();
private void ExecuteAction(GamepadAction action, bool pressed)
{
switch (action)
{
case GamepadAction.MoveUp:
case GamepadAction.MoveDown:
case GamepadAction.MoveLeft:
case GamepadAction.MoveRight:
UpdateDpadMovement();
return;
case GamepadAction.CursorClick:
if (_cursorClickHeld != pressed)
{
_cursorClickHeld = pressed;
EnqueueCommand($"{{\"t\":\"gamepad\",\"op\":\"cursorBtn\",\"b\":0,\"down\":{(pressed ? "true" : "false")}}}");
}
return;
case GamepadAction.CursorRightClick:
if (_cursorRightHeld != pressed)
{
_cursorRightHeld = pressed;
EnqueueCommand($"{{\"t\":\"gamepad\",\"op\":\"cursorBtn\",\"b\":2,\"down\":{(pressed ? "true" : "false")}}}");
}
return;
}
if (!pressed)
return;
switch (action)
{
case GamepadAction.AutoAttack: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"combat\",\"n\":2}"); break;
case GamepadAction.FindOrAttack: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"combat\",\"n\":1}"); break;
case GamepadAction.Skill1: SendSkill(1); break;
case GamepadAction.Skill2: SendSkill(2); break;
case GamepadAction.Skill3: SendSkill(3); break;
case GamepadAction.Skill4: SendSkill(4); break;
case GamepadAction.Skill5: SendSkill(5); break;
case GamepadAction.TargetNext: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"target\",\"d\":1}"); break;
case GamepadAction.TargetPrev: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"target\",\"d\":-1}"); break;
case GamepadAction.TargetRandom: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"target\",\"d\":2}"); break;
case GamepadAction.CancelTarget: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"target\",\"d\":0}"); break;
case GamepadAction.Dash: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"dash\"}"); break;
case GamepadAction.Jump: SendQuick("Jump"); break;
case GamepadAction.Rest: SendQuick("Rest"); break;
case GamepadAction.CursorScrollUp: SendCursorWheel(-3); break;
case GamepadAction.CursorScrollDown: SendCursorWheel(3); break;
case GamepadAction.ToggleCursor: EnqueueCommand("{\"t\":\"gamepad\",\"op\":\"cursorToggle\"}"); break;
case GamepadAction.OpenInventory: SendQuick("Inventory"); break;
case GamepadAction.OpenBank: SendQuick("Bank"); break;
case GamepadAction.OpenQuestLog: SendQuick("Quest Log"); break;
case GamepadAction.OpenCharacterPanel: SendQuick("Character Panel"); break;
case GamepadAction.OpenAreaList: SendQuick("Area List"); break;
case GamepadAction.OpenFriendsList: SendQuick("Friends List"); break;
case GamepadAction.OpenOutfits: SendQuick("Outfits"); break;
case GamepadAction.OpenGameOptions: SendQuick("Options"); break;
case GamepadAction.OpenChat: SendQuick("Chat"); break;
case GamepadAction.HideUi: SendQuick("Hide UI"); break;
case GamepadAction.HidePlayers: SendQuick("Hide Players"); break;
case GamepadAction.HideMonsters: SendQuick("Hide Monsters"); break;
case GamepadAction.DeclineAllDrops: SendQuick("Decline All Drops"); break;
case GamepadAction.OpenQuickPanel: EnqueueCommand("{\"t\":\"quick\"}"); break;
case GamepadAction.OpenMvsGameOpts: EnqueueCommand("{\"t\":\"gameopts\"}"); break;
case GamepadAction.OpenDrops: EnqueueCommand("{\"t\":\"drops\"}"); break;
case GamepadAction.ToggleBotRails:
Dispatcher.UIThread.Post(() => Ioc.Default.GetService<ViewModels.ShellViewModel>()?.ToggleBotModeFromController());
break;
case GamepadAction.ToggleScript:
Dispatcher.UIThread.Post(() => Ioc.Default.GetService<ViewModels.ShellViewModel>()?.ToggleScriptFromController());
break;
case GamepadAction.ToggleAutoAttackBot:
Dispatcher.UIThread.Post(() => Ioc.Default.GetService<ViewModels.ShellViewModel>()?.ToggleAutoAttackFromController());
break;
case GamepadAction.ArmyNextClient:
Dispatcher.UIThread.Post(() => SwitchArmyClient(step: 1));
break;
case GamepadAction.ArmyPrevClient:
Dispatcher.UIThread.Post(() => SwitchArmyClient(step: -1));
break;
case GamepadAction.OpenControllerSettings:
Dispatcher.UIThread.Post(() => Ioc.Default.GetService<ViewModels.ShellViewModel>()?.OpenGamepadSettings());
break;
case GamepadAction.QuickOrScripts:
Dispatcher.UIThread.Post(() => Ioc.Default.GetService<ViewModels.ShellViewModel>()?.OpenQuickOrScriptsFromController());
break;
case GamepadAction.CrestTap:
Dispatcher.UIThread.Post(() => Ioc.Default.GetService<ViewModels.ShellViewModel>()?.CrestTapCommand.Execute(null));
break;
case GamepadAction.ToggleGamepadPause:
{
bool paused = !_pausedByUser;
IsPaused = paused;
ViewModels.ShellViewModel? shell = Ioc.Default.GetService<ViewModels.ShellViewModel>();
shell?.PostHardwareAlert(
paused ? "Controller input paused" : "Controller input resumed",
Material.Icons.MaterialIconKind.GamepadVariant,
paused ? "#D97706" : "#A3E635",
2000);
break;
}
}
if (action is >= GamepadAction.Skill1 and <= GamepadAction.Skill5)
Rumble(_lastDeviceId, 35, 110);
ActionExecuted?.Invoke(action);
}
private int EventDeviceId()
{
lock (_stateGate)
{
if (_devices.Count == 0)
return -1;
foreach (GamepadDeviceInfo d in _devices)
{
if (d.DeviceId == _lastDeviceId)
return d.DeviceId;
}
return _devices[0].DeviceId;
}
}
private void OnPlayerDied()
{
_lowHealthBuzzed = false;
Rumble(EventDeviceId(), 2000, 255);
}
private void OnPlayerHealth(int health)
{
int deviceId = EventDeviceId();
if (deviceId < 0 || !_config.Vibration)
return;
try
{
long now = System.Environment.TickCount64;
if (_maxHealth <= 0 || now - _maxHealthReadAt > 5000)
{
_maxHealthReadAt = now;
_maxHealth = Ioc.Default.GetService<Skua.Core.Interfaces.IScriptPlayer>()?.MaxHealth ?? 0;
}
if (_maxHealth <= 0)
return;
bool low = health * 4 < _maxHealth;
if (low && !_lowHealthBuzzed)
{
_lowHealthBuzzed = true;
Rumble(deviceId, 150, 90);
}
else if (!low)
{
_lowHealthBuzzed = false;
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] low health check failed: {ex.Message}");
}
}
public bool Ping()
{
int id = EventDeviceId();
if (id < 0)
return false;
Rumble(id, 700, 255, force: true);
return true;
}
private void Rumble(int deviceId, int milliseconds, int strength, bool force = false)
{
if (deviceId < 0 || (!force && !_config.Vibration))
return;
try
{
InputDevice? dev = InputDevice.GetDevice(deviceId);
if (dev is null)
return;
VibrationEffect? effect = VibrationEffect.CreateOneShot(milliseconds, Math.Clamp(strength, 1, 255));
if (effect is null)
return;
if (OperatingSystem.IsAndroidVersionAtLeast(31))
{
VibratorManager manager = dev.VibratorManager;
int[]? motors = manager.GetVibratorIds();
if (motors is null || motors.Length == 0)
return;
manager.Vibrate(CombinedVibration.CreateParallel(effect));
}
else
{
#pragma warning disable CA1422
Vibrator? motor = dev.Vibrator;
if (motor is null || !motor.HasVibrator)
return;
motor.Vibrate(effect);
#pragma warning restore CA1422
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] vibration failed: {ex.Message}");
}
}
private static string DescribeLink(InputDevice dev)
{
try
{
if (OperatingSystem.IsAndroidVersionAtLeast(29) && !dev.IsExternal)
return "Built in";
if (global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.UsbService)
is global::Android.Hardware.Usb.UsbManager usb && usb.DeviceList is { } list)
{
foreach (global::Android.Hardware.Usb.UsbDevice d in list.Values)
{
if (d.VendorId == dev.VendorId && d.ProductId == dev.ProductId)
return "USB";
}
}
return "Bluetooth";
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] link lookup failed: {ex.Message}");
return "";
}
}
private void UpdateDpadMovement()
{
GamepadConfig cfg = _config;
float x = 0f, y = 0f;
lock (_stateGate)
{
if (IsBoundPressed(cfg, GamepadAction.MoveLeft)) x -= 1f;
if (IsBoundPressed(cfg, GamepadAction.MoveRight)) x += 1f;
if (IsBoundPressed(cfg, GamepadAction.MoveUp)) y -= 1f;
if (IsBoundPressed(cfg, GamepadAction.MoveDown)) y += 1f;
}
if (x != 0f && y != 0f)
{
x *= 0.7071f;
y *= 0.7071f;
}
_dpadMoveX = x;
_dpadMoveY = y;
PushCombinedMovement();
}
private bool IsBoundPressed(GamepadConfig cfg, GamepadAction action)
{
GamepadInputCode code = cfg.GetInput(action);
return code != GamepadInputCode.None && _activeUnified.Contains(code);
}
private void PushCombinedMovement()
{
float x = _stickMoveX != 0f ? _stickMoveX : _dpadMoveX;
float y = _stickMoveY != 0f ? _stickMoveY : _dpadMoveY;
if (x == 0f && y == 0f)
{
if (_lastSentMoveX == 0f && _lastSentMoveY == 0f)
return;
_lastSentMoveX = 0f;
_lastSentMoveY = 0f;
_lastMoveSentTick = global::System.Environment.TickCount64;
EnqueueMove("{\"t\":\"gamepad\",\"op\":\"move\",\"x\":0,\"y\":0}");
return;
}
long now = global::System.Environment.TickCount64;
bool changed = Math.Abs(x - _lastSentMoveX) >= AnalogQuantizeEpsilon || Math.Abs(y - _lastSentMoveY) >= AnalogQuantizeEpsilon;
if (!changed || now - _lastMoveSentTick < MinMotionIntervalMs)
return;
_lastSentMoveX = x;
_lastSentMoveY = y;
_lastMoveSentTick = now;
string xs = x.ToString("0.###", CultureInfo.InvariantCulture);
string ys = y.ToString("0.###", CultureInfo.InvariantCulture);
EnqueueMove($"{{\"t\":\"gamepad\",\"op\":\"move\",\"x\":{xs},\"y\":{ys}}}");
}
private void PushCursorVelocity(float vx, float vy, GamepadConfig cfg)
{
double sensitivity = cfg.CursorSensitivity;
bool autoHide = cfg.AutoHideCursor;
if (vx == 0f && vy == 0f)
{
if (_lastSentCursorVx == 0f && _lastSentCursorVy == 0f)
return;
_lastSentCursorVx = 0f;
_lastSentCursorVy = 0f;
_lastCursorSentTick = global::System.Environment.TickCount64;
EnqueueCursorVel("{\"t\":\"gamepad\",\"op\":\"cursorVel\",\"vx\":0,\"vy\":0}");
return;
}
long now = global::System.Environment.TickCount64;
bool changed = Math.Abs(vx - _lastSentCursorVx) >= AnalogQuantizeEpsilon || Math.Abs(vy - _lastSentCursorVy) >= AnalogQuantizeEpsilon;
if (!changed || now - _lastCursorSentTick < MinMotionIntervalMs)
return;
_lastSentCursorVx = vx;
_lastSentCursorVy = vy;
_lastCursorSentTick = now;
string vxs = vx.ToString("0.###", CultureInfo.InvariantCulture);
string vys = vy.ToString("0.###", CultureInfo.InvariantCulture);
string sens = sensitivity.ToString("0.##", CultureInfo.InvariantCulture);
EnqueueCursorVel($"{{\"t\":\"gamepad\",\"op\":\"cursorVel\",\"vx\":{vxs},\"vy\":{vys},\"sens\":{sens},\"autoHide\":{(autoHide ? "true" : "false")},\"rt\":{(cfg.RightStickTarget ? "true" : "false")},\"rm\":{(cfg.RightStickMenu ? "true" : "false")}}}");
}
private void SendSkill(int slot)
=> EnqueueCommand($"{{\"t\":\"gamepad\",\"op\":\"skill\",\"s\":{slot}}}");
private void SendQuick(string name)
=> EnqueueCommand($"{{\"t\":\"gamepad\",\"op\":\"quick\",\"n\":{System.Text.Json.JsonSerializer.Serialize(name)}}}");
private void SendCursorWheel(int deltaLines)
=> EnqueueCommand($"{{\"t\":\"gamepad\",\"op\":\"cursorWheel\",\"dy\":{deltaLines}}}");
private static void SwitchArmyClient(int step)
{
Context ctx = global::Android.App.Application.Context;
Dictionary<int, int> running = Platform.Army.RunningClients(ctx);
if (running.Count <= 1)
return;
List<int> slots = new(running.Keys);
slots.Sort();
int idx = slots.IndexOf(Platform.Army.Slot);
int nextIdx = idx < 0 ? 0 : (idx + step + slots.Count) % slots.Count;
int targetSlot = slots[nextIdx];
if (targetSlot == Platform.Army.Slot)
return;
Instance.ReleaseAllHeldInputs();
Platform.Army.OpenNoAnim(ctx, targetSlot);
}
private void EnqueueCommand(string json)
{
bool startWorker;
lock (_sendGate)
{
_actionQueue.Enqueue(json);
startWorker = !_draining;
if (startWorker)
_draining = true;
}
if (startWorker)
_ = Task.Run(DrainSendQueue);
}
private void EnqueueMove(string json)
{
bool startWorker;
lock (_sendGate)
{
_pendingMoveJson = json;
startWorker = !_draining;
if (startWorker)
_draining = true;
}
if (startWorker)
_ = Task.Run(DrainSendQueue);
}
private void EnqueueCursorVel(string json)
{
bool startWorker;
lock (_sendGate)
{
_pendingCursorVelJson = json;
startWorker = !_draining;
if (startWorker)
_draining = true;
}
if (startWorker)
_ = Task.Run(DrainSendQueue);
}
private void DrainSendQueue()
{
RuffleFlashUtil? flash = Ioc.Default.GetService<RuffleFlashUtil>();
while (true)
{
string? next = null;
lock (_sendGate)
{
if (_actionQueue.Count > 0)
next = _actionQueue.Dequeue();
else if (_pendingMoveJson is not null)
{
next = _pendingMoveJson;
_pendingMoveJson = null;
}
else if (_pendingCursorVelJson is not null)
{
next = _pendingCursorVelJson;
_pendingCursorVelJson = null;
}
else
{
_draining = false;
return;
}
}
if (next is not null)
{
try
{
flash?.PostCommand(next);
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] send failed: {ex.Message}");
}
}
}
}
private bool CanDispatchToGame(GamepadInputCode code, GamepadConfig cfg)
{
if (!_foreground || Platform.Headless.Active || Controls.GameView.IsCovered || Controls.GameView.IsParked)
return false;
RuffleFlashUtil? flash = Ioc.Default.GetService<RuffleFlashUtil>();
if (flash is not null && flash.Host.Control.IsVirtualKeyboardOpen && IsImeShowing())
return false;
ViewModels.ShellViewModel? shell = Ioc.Default.GetService<ViewModels.ShellViewModel>();
if (shell is not null && ((shell.HasPage && !shell.IsGameMaximized) || shell.IsMenuOpen))
{
if (code == GamepadInputCode.None)
return false;
GamepadAction? action = cfg.FindAction(code);
return action is GamepadAction.OpenControllerSettings
or GamepadAction.ToggleBotRails
or GamepadAction.CrestTap
or GamepadAction.QuickOrScripts
or GamepadAction.ToggleGamepadPause
or GamepadAction.ArmyNextClient
or GamepadAction.ArmyPrevClient;
}
if (MoVibeSkua.Android.App.MainView is { } mainView && TopLevel.GetTopLevel(mainView)?.FocusManager?.GetFocusedElement() is TextBox)
return false;
if (PadMenuNav.HintsVisible)
Dispatcher.UIThread.Post(() => PadMenuNav.SetHints(false));
return Controls.GameView.WebView is not null;
}
private static bool IsImeShowing()
{
if (!OperatingSystem.IsAndroidVersionAtLeast(30))
return true;
try
{
WindowInsets? insets = MainActivity.Current?.Window?.DecorView?.RootWindowInsets;
return insets is null || insets.IsVisible(WindowInsets.Type.Ime());
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] keyboard visibility check failed: {ex.Message}");
return true;
}
}
private void EnsureDeviceTracked(InputDevice? device)
{
if (device is null || !IsGamepadDevice(device))
return;
bool tracked = false;
lock (_stateGate)
{
foreach (GamepadDeviceInfo info in _devices)
{
if (info.DeviceId == device.Id)
{
tracked = true;
break;
}
}
}
if (!tracked)
RefreshConnectedDevices(notifyToast: false);
if (!_readyNoticeShown && _foreground)
{
_readyNoticeShown = true;
string name = string.IsNullOrWhiteSpace(device.Name) ? "Controller" : device.Name.Trim();
PostConnectedNotice(name);
}
}
private static void PostConnectedNotice(string name)
{
ViewModels.ShellViewModel? shell = Ioc.Default.GetService<ViewModels.ShellViewModel>();
shell?.PostHardwareAlert(
$"Controller connected: {name}",
Material.Icons.MaterialIconKind.GamepadVariant,
"#C9A227",
2600);
}
private DeviceAxisProfile GetProfile(int deviceId, InputDevice? device)
{
lock (_stateGate)
{
if (_axisProfiles.TryGetValue(deviceId, out DeviceAxisProfile? cached))
return cached;
}
DeviceAxisProfile built = device is not null
? BuildAxisProfile(device)
: new DeviceAxisProfile(true, true, false, false, true, false, true, false);
if (device is not null)
{
lock (_stateGate)
_axisProfiles[deviceId] = built;
}
return built;
}
private static DeviceAxisProfile BuildAxisProfile(InputDevice dev)
=> new(
HasZ: dev.GetMotionRange(Axis.Z) is not null,
HasRz: dev.GetMotionRange(Axis.Rz) is not null,
HasRx: dev.GetMotionRange(Axis.Rx) is not null,
HasRy: dev.GetMotionRange(Axis.Ry) is not null,
HasLtrigger: dev.GetMotionRange(Axis.Ltrigger) is not null,
HasBrake: dev.GetMotionRange(Axis.Brake) is not null,
HasRtrigger: dev.GetMotionRange(Axis.Rtrigger) is not null,
HasGas: dev.GetMotionRange(Axis.Gas) is not null);
private static (float X, float Y) ReadRightStickAxes(MotionEvent ev, DeviceAxisProfile p)
{
if (p.HasZ && p.HasRz)
return (ev.GetAxisValue(Axis.Z), ev.GetAxisValue(Axis.Rz));
if (p.HasRx && p.HasRy)
return (ev.GetAxisValue(Axis.Rx), ev.GetAxisValue(Axis.Ry));
return (ev.GetAxisValue(Axis.Z), ev.GetAxisValue(Axis.Rz));
}
private static float ReadTriggerAxis(MotionEvent ev, bool hasPrimary, bool hasSecondary, Axis primary, Axis secondary)
{
float val = 0f;
if (hasPrimary)
val = Math.Max(val, ev.GetAxisValue(primary));
if (hasSecondary)
val = Math.Max(val, ev.GetAxisValue(secondary));
if (!hasPrimary && !hasSecondary)
val = Math.Max(ev.GetAxisValue(primary), ev.GetAxisValue(secondary));
return Math.Clamp(val, 0f, 1f);
}
private static GamepadInputCode? DetectAnalogCaptureInput(MotionEvent ev, double triggerThreshold)
{
if (ev.GetAxisValue(Axis.HatY) <= -HatPressThreshold) return GamepadInputCode.DpadUp;
if (ev.GetAxisValue(Axis.HatY) >= HatPressThreshold) return GamepadInputCode.DpadDown;
if (ev.GetAxisValue(Axis.HatX) <= -HatPressThreshold) return GamepadInputCode.DpadLeft;
if (ev.GetAxisValue(Axis.HatX) >= HatPressThreshold) return GamepadInputCode.DpadRight;
double threshold = Math.Clamp(triggerThreshold, 0.25, 0.75);
float lt = Math.Max(ev.GetAxisValue(Axis.Ltrigger), ev.GetAxisValue(Axis.Brake));
float rt = Math.Max(ev.GetAxisValue(Axis.Rtrigger), ev.GetAxisValue(Axis.Gas));
if (lt >= threshold) return GamepadInputCode.TriggerLeft;
if (rt >= threshold) return GamepadInputCode.TriggerRight;
return null;
}
private static bool IsGamepadDevice(InputDevice dev)
{
if (dev.Id <= 0 || dev.IsVirtual)
return false;
int src = (int)dev.Sources;
const int gamepadFlag = (int)InputSourceType.Gamepad;
const int joystickFlag = (int)InputSourceType.Joystick;
if ((src & gamepadFlag) == gamepadFlag || (src & joystickFlag) == joystickFlag)
return true;
return HasGamepadButtons(dev);
}
private static bool HasGamepadButtons(InputDevice dev)
{
lock (ButtonDeviceCache)
{
if (ButtonDeviceCache.TryGetValue(dev.Id, out bool cached))
return cached;
}
bool result = false;
try
{
if ((int)dev.KeyboardType != (int)InputKeyboardType.Alphabetic)
{
bool[]? has = dev.HasKeys(new int[] { (int)Keycode.ButtonA, (int)Keycode.ButtonB });
result = has is { Length: 2 } && has[0] && has[1];
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] key probe failed for device {dev.Id}: {ex.Message}");
}
lock (ButtonDeviceCache)
ButtonDeviceCache[dev.Id] = result;
return result;
}
public static bool IsGamepadSourceEvent(KeyEvent? e)
=> e is not null && IsControllerKeyEvent(e);
private static bool IsControllerKeyEvent(KeyEvent e)
{
if (e.IsFromSource(InputSourceType.Gamepad) || e.IsFromSource(InputSourceType.Joystick))
return true;
GamepadInputCode code = MapKeyCode(e.KeyCode);
if (code == GamepadInputCode.None)
return false;
if (code is not (GamepadInputCode.DpadUp or GamepadInputCode.DpadDown or GamepadInputCode.DpadLeft or GamepadInputCode.DpadRight))
return e.DeviceId > 0;
return e.Device is { } dev && IsGamepadDevice(dev);
}
private static bool IsJoystickMotionEvent(MotionEvent ev)
=> ev.IsFromSource(InputSourceType.Joystick) || ev.IsFromSource(InputSourceType.Gamepad);
private static GamepadInputCode MapKeyCode(Keycode code) => code switch
{
Keycode.ButtonA => GamepadInputCode.ButtonA,
Keycode.ButtonB => GamepadInputCode.ButtonB,
Keycode.ButtonX => GamepadInputCode.ButtonX,
Keycode.ButtonY => GamepadInputCode.ButtonY,
Keycode.ButtonL1 => GamepadInputCode.ButtonL1,
Keycode.ButtonR1 => GamepadInputCode.ButtonR1,
Keycode.ButtonL2 => GamepadInputCode.TriggerLeft,
Keycode.ButtonR2 => GamepadInputCode.TriggerRight,
Keycode.ButtonThumbl => GamepadInputCode.ButtonL3,
Keycode.ButtonThumbr => GamepadInputCode.ButtonR3,
Keycode.ButtonStart => GamepadInputCode.ButtonStart,
Keycode.ButtonSelect => GamepadInputCode.ButtonSelect,
Keycode.ButtonMode => GamepadInputCode.ButtonMode,
Keycode.DpadUp => GamepadInputCode.DpadUp,
Keycode.DpadDown => GamepadInputCode.DpadDown,
Keycode.DpadLeft => GamepadInputCode.DpadLeft,
Keycode.DpadRight => GamepadInputCode.DpadRight,
Keycode.ButtonC => GamepadInputCode.ButtonC,
Keycode.ButtonZ => GamepadInputCode.ButtonZ,
Keycode.Button1 => GamepadInputCode.Button1,
Keycode.Button2 => GamepadInputCode.Button2,
Keycode.Button3 => GamepadInputCode.Button3,
Keycode.Button4 => GamepadInputCode.Button4,
_ => GamepadInputCode.None,
};
}
