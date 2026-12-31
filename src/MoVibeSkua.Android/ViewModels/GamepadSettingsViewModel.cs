using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using MoVibeSkua.Android.Input;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class GamepadBindingRowViewModel : ObservableObject
{
private readonly Action<GamepadBindingRowViewModel> _beginCapture;
private readonly Action<GamepadBindingRowViewModel> _clearBinding;
public GamepadBindingRowViewModel(
GamepadActionDescriptor descriptor,
Action<GamepadBindingRowViewModel> beginCapture,
Action<GamepadBindingRowViewModel> clearBinding)
{
Descriptor = descriptor;
_beginCapture = beginCapture;
_clearBinding = clearBinding;
}
public GamepadActionDescriptor Descriptor { get; }
public GamepadAction Action => Descriptor.Action;
public string Label => Descriptor.Label;
public string Description => Descriptor.Description;
[ObservableProperty]
private string _bindingText = "Unbound";
[ObservableProperty]
private bool _isBound;
[ObservableProperty]
private bool _isCapturingThis;
[ObservableProperty]
private bool _isPressed;
private DispatcherTimer? _pressedTimer;
public void FlashPressed()
{
IsPressed = false;
IsPressed = true;
_pressedTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(1000), DispatcherPriority.Background, (_, _) => StopFlash());
_pressedTimer.Stop();
_pressedTimer.Start();
}
public void StopFlash()
{
_pressedTimer?.Stop();
IsPressed = false;
}
[ObservableProperty]
private GamepadInputCode _glyphInput;
[ObservableProperty]
private ControllerKind _glyphKind;
public void Refresh(GamepadInputCode input, ControllerKind kind, GamepadAction? capturingAction)
{
IsCapturingThis = capturingAction == Action;
IsBound = input != GamepadInputCode.None;
GlyphInput = IsCapturingThis ? GamepadInputCode.None : input;
GlyphKind = kind;
BindingText = IsCapturingThis
? "Press button..."
: GamepadCatalog.FormatInput(input, kind);
}
[RelayCommand]
private void Capture() => _beginCapture(this);
[RelayCommand]
private void Clear() => _clearBinding(this);
}
public sealed partial class GamepadSettingsViewModel : ObservableObject
{
public sealed record StickModeChoice(string Label, GamepadStickMode Mode);
public static readonly IReadOnlyList<StickModeChoice> StickModes = new StickModeChoice[]
{
new("Left Stick = Walk · Right Stick = Cursor", GamepadStickMode.Move),
new("Left Stick = Cursor · Right Stick = Walk", GamepadStickMode.SwapSticks),
new("Left Stick = Cursor · Right Stick = Scroll (D-Pad Walk)", GamepadStickMode.CursorOnly),
};
public sealed record GlyphStyleChoice(string Label, GamepadGlyphStyle Style);
public static readonly IReadOnlyList<GlyphStyleChoice> GlyphStyles = new GlyphStyleChoice[]
{
new("Auto (match my controller)", GamepadGlyphStyle.Auto),
new("PlayStation shapes", GamepadGlyphStyle.PlayStation),
new("Xbox letters", GamepadGlyphStyle.Xbox),
new("Nintendo letters", GamepadGlyphStyle.Nintendo),
new("Plain (button position)", GamepadGlyphStyle.Generic),
};
public IReadOnlyList<GlyphStyleChoice> GlyphStyleChoices => GlyphStyles;
[ObservableProperty]
private GlyphStyleChoice _selectedGlyphStyle = GlyphStyles[0];
partial void OnSelectedGlyphStyleChanged(GlyphStyleChoice value)
{
if (!_loading && value is not null)
{
_service.UpdateConfig(c => { c.GlyphStyle = value.Style; return c; });
PadMenuNav.RefreshHints();
}
}
private readonly GamepadService _service = GamepadService.Instance;
private readonly List<GamepadBindingRowViewModel> _allRows = new();
private bool _loading;
private GamepadAction? _capturingAction;
public GamepadSettingsViewModel()
{
BuildRows();
_service.DevicesChanged += OnServiceChanged;
_service.ConfigChanged += OnServiceChanged;
LoadFromService();
}
public ObservableCollection<GamepadBindingRowViewModel> CombatRows { get; } = new();
public ObservableCollection<GamepadBindingRowViewModel> MovementRows { get; } = new();
public ObservableCollection<GamepadBindingRowViewModel> WindowRows { get; } = new();
public ObservableCollection<GamepadBindingRowViewModel> ShellRows { get; } = new();
public IReadOnlyList<StickModeChoice> StickModeChoices => StickModes;
[ObservableProperty]
private bool _hasConnectedController;
[ObservableProperty]
private string _connectionSummary = "No controller connected";
[ObservableProperty]
private string _connectionLink = string.Empty;
[ObservableProperty]
private bool _isActionRpgActive;
[ObservableProperty]
private bool _isCursorSkillsActive;
[ObservableProperty]
private bool _isCustomPreset;
[ObservableProperty]
private bool _isArglaxActive;
[ObservableProperty]
private string _mappingName = string.Empty;
[ObservableProperty]
private bool _dpadRails;
[ObservableProperty]
private bool _rightStickTarget;
[ObservableProperty]
private bool _rightStickMenu;
partial void OnDpadRailsChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.DpadRails = value; c.PresetId = GamepadCatalog.PresetCustom; return c; });
}
partial void OnRightStickTargetChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.RightStickTarget = value; c.PresetId = GamepadCatalog.PresetCustom; return c; });
}
partial void OnRightStickMenuChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.RightStickMenu = value; c.PresetId = GamepadCatalog.PresetCustom; return c; });
}
private GamepadConfig NamedConfig()
{
string name = GamepadBindingsStore.CleanName(MappingName);
if (name.Length == 0)
name = "My mapping";
if (name != _service.Config.Name)
_service.UpdateConfig(c => { c.Name = name; return c; });
return _service.Config;
}
[RelayCommand]
private void CopyCode()
{
GamepadConfig cfg = NamedConfig();
Ioc.Default.GetService<Skua.Core.Interfaces.IClipboardService>()?.SetText(GamepadBindingsStore.ToShareCode(cfg));
FeedbackMessage = $"Copied the code for \"{cfg.Name}\". Paste it in a chat; others use Paste code here.";
}
[RelayCommand]
private void ShareCode()
{
GamepadConfig cfg = NamedConfig();
try
{
global::Android.Content.Intent send = new(global::Android.Content.Intent.ActionSend);
send.SetType("text/plain");
send.PutExtra(global::Android.Content.Intent.ExtraSubject, $"MVS controller mapping: {cfg.Name}");
send.PutExtra(global::Android.Content.Intent.ExtraText,
$"MVS controller mapping \"{cfg.Name}\". In MVS open Menu, Controller / Gamepad, copy this whole message and tap Paste code:\n{GamepadBindingsStore.ToShareCode(cfg)}");
global::Android.Content.Intent? chooser = global::Android.Content.Intent.CreateChooser(send, "Share controller mapping");
chooser?.AddFlags(global::Android.Content.ActivityFlags.NewTask);
global::Android.App.Application.Context.StartActivity(chooser);
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Gamepad] share failed: {ex.Message}");
FeedbackMessage = "This phone could not open the share menu. Use Copy code instead.";
}
}
[RelayCommand]
private void PasteCode()
{
string text = Ioc.Default.GetService<Skua.Core.Interfaces.IClipboardService>()?.GetText() ?? string.Empty;
UseShared(text, "Copy a mapping code first, then tap Paste code.");
}
[RelayCommand]
private async Task SaveFile(IStorageProvider? storage)
{
if (storage is null || !storage.CanSave)
{
FeedbackMessage = "This phone cannot save a file from here. Use Copy code instead.";
return;
}
GamepadConfig cfg = NamedConfig();
try
{
IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
{
Title = "Save controller mapping",
SuggestedFileName = $"MVS-Controller-{cfg.Name.Replace(' ', '-')}.json",
DefaultExtension = "json",
FileTypeChoices = new[] { new FilePickerFileType("MVS controller mapping") { MimeTypes = new[] { "application/json" }, Patterns = new[] { "*.json" } } },
});
if (file is null)
return;
await using (Stream stream = await file.OpenWriteAsync())
await using (StreamWriter writer = new(stream))
await writer.WriteAsync(GamepadBindingsStore.Serialize(cfg));
FeedbackMessage = $"Saved \"{cfg.Name}\" as a file. Send that file to anyone; they use Open file here.";
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Gamepad] mapping save failed: {ex.Message}");
FeedbackMessage = "The file could not be saved there. Pick another folder or use Copy code.";
}
}
[RelayCommand]
private async Task OpenFile(IStorageProvider? storage)
{
if (storage is null || !storage.CanOpen)
{
FeedbackMessage = "This phone cannot open a file picker here. Use Paste code instead.";
return;
}
try
{
IReadOnlyList<IStorageFile> picked = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
{
AllowMultiple = false,
Title = "Choose a controller mapping file",
FileTypeFilter = new[] { new FilePickerFileType("MVS controller mapping") { MimeTypes = new[] { "application/json", "text/plain", "application/octet-stream" }, Patterns = new[] { "*.json", "*.txt" } } },
});
if (picked.Count == 0)
return;
await using Stream stream = await picked[0].OpenReadAsync();
char[] buffer = new char[60001];
using StreamReader reader = new(stream);
int n = await reader.ReadBlockAsync(buffer, 0, buffer.Length);
UseShared(new string(buffer, 0, n), "That file is empty.");
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Gamepad] mapping open failed: {ex.Message}");
FeedbackMessage = "That file could not be read.";
}
}
private void UseShared(string text, string emptyMessage)
{
if (string.IsNullOrWhiteSpace(text))
{
FeedbackMessage = emptyMessage;
return;
}
GamepadConfig? shared = GamepadBindingsStore.FromShareText(text, out string problem);
if (shared is null)
{
FeedbackMessage = problem;
return;
}
CancelCapture();
_service.ApplyShared(shared);
FeedbackMessage = $"Now using \"{(shared.Name.Length > 0 ? shared.Name : "shared mapping")}\" with {shared.Bindings.Count} buttons set. Your own speed, dead zone and vibration settings are kept.";
}
[ObservableProperty]
private bool _vibration = true;
[ObservableProperty]
private string _connectionSubtext = "Connect a Bluetooth or USB gamepad, then tap any action below to bind.";
[ObservableProperty]
private bool _gamepadEnabled = true;
[ObservableProperty]
private bool _isPaused;
[ObservableProperty]
private string _activePresetLabel = "Action RPG (Default)";
[ObservableProperty]
private StickModeChoice _selectedStickMode = StickModes[0];
[ObservableProperty]
private double _deadzone = 0.18;
[ObservableProperty]
private string _deadzonePercentText = "18%";
[ObservableProperty]
private double _triggerThreshold = 0.35;
[ObservableProperty]
private string _triggerPercentText = "35%";
[ObservableProperty]
private double _cursorSensitivity = 1.0;
[ObservableProperty]
private string _cursorSensitivityText = "1.0x";
[ObservableProperty]
private bool _autoHideCursor = true;
[ObservableProperty]
private bool _invertCursorY;
[ObservableProperty]
private bool _isCapturing;
[ObservableProperty]
private string _capturePrompt = string.Empty;
[ObservableProperty]
private string _feedbackMessage = string.Empty;
private void BuildRows()
{
foreach (GamepadActionDescriptor d in GamepadCatalog.Actions)
{
GamepadBindingRowViewModel row = new(d, BeginCaptureRow, ClearBindingRow);
_allRows.Add(row);
switch (d.Category)
{
case GamepadActionCategory.Combat:
CombatRows.Add(row);
break;
case GamepadActionCategory.Movement:
case GamepadActionCategory.VirtualCursor:
MovementRows.Add(row);
break;
case GamepadActionCategory.GameWindows:
WindowRows.Add(row);
break;
case GamepadActionCategory.ShellAndArmy:
ShellRows.Add(row);
break;
}
}
}
private void OnServiceChanged()
=> Dispatcher.UIThread.Post(LoadFromService);
public void LoadFromService()
{
_loading = true;
try
{
_service.ReloadConfigIfExternalChange();
GamepadConfig cfg = _service.Config;
IReadOnlyList<GamepadDeviceInfo> devices = _service.ConnectedDevices;
ControllerKind kind = _service.GlyphKind;
HasConnectedController = devices.Count > 0;
ConnectionLink = devices.Count > 0 ? devices[0].Link : string.Empty;
if (devices.Count == 0)
{
ConnectionSummary = "No controller connected";
ConnectionSubtext = "Pair a Bluetooth controller (Xbox, DualSense/DualShock, Switch, HID) or plug in USB-C / OTG.";
}
else if (devices.Count == 1)
{
GamepadDeviceInfo d = devices[0];
ConnectionSummary = $"{d.Name} ({FormatKind(d.Kind)})";
ConnectionSubtext = "Ready · Saved across restarts and shared with Army clients.";
}
else
{
ConnectionSummary = $"{devices.Count} controllers connected (Active: {devices[0].Name})";
ConnectionSubtext = "Ready · Saved across restarts and shared with Army clients.";
}
GamepadEnabled = cfg.Enabled;
IsPaused = _service.IsPaused;
ActivePresetLabel = cfg.PresetId switch
{
GamepadCatalog.PresetActionRpg => "Preset: Action RPG",
GamepadCatalog.PresetCursorSkills => "Preset: Cursor + Skills",
GamepadCatalog.PresetArglaxDefault => "Preset: ArglaxDefault",
_ => cfg.Name.Length > 0 ? $"Using: {cfg.Name} (custom)" : "Preset: Custom Mapping",
};
IsActionRpgActive = cfg.PresetId == GamepadCatalog.PresetActionRpg;
IsCursorSkillsActive = cfg.PresetId == GamepadCatalog.PresetCursorSkills;
IsArglaxActive = cfg.PresetId == GamepadCatalog.PresetArglaxDefault;
IsCustomPreset = !IsActionRpgActive && !IsCursorSkillsActive && !IsArglaxActive;
MappingName = cfg.Name.Length > 0 ? cfg.Name : GamepadCatalog.PresetName(cfg.PresetId);
DpadRails = cfg.DpadRails;
RightStickTarget = cfg.RightStickTarget;
RightStickMenu = cfg.RightStickMenu;
Vibration = cfg.Vibration;
GlyphStyleChoice nextGlyph = GlyphStyles[0];
foreach (GlyphStyleChoice choice in GlyphStyles)
{
if (choice.Style == cfg.GlyphStyle)
nextGlyph = choice;
}
if (!Equals(SelectedGlyphStyle, nextGlyph))
SelectedGlyphStyle = nextGlyph;
StickModeChoice nextStick = FindStickMode(cfg.StickMode);
if (!Equals(SelectedStickMode, nextStick))
SelectedStickMode = nextStick;
if (Math.Abs(Deadzone - cfg.Deadzone) > 1e-4)
Deadzone = cfg.Deadzone;
DeadzonePercentText = $"{Math.Round(cfg.Deadzone * 100)}%";
if (Math.Abs(TriggerThreshold - cfg.TriggerThreshold) > 1e-4)
TriggerThreshold = cfg.TriggerThreshold;
TriggerPercentText = $"{Math.Round(cfg.TriggerThreshold * 100)}%";
if (Math.Abs(CursorSensitivity - cfg.CursorSensitivity) > 1e-4)
CursorSensitivity = cfg.CursorSensitivity;
CursorSensitivityText = $"{cfg.CursorSensitivity:0.0}x";
AutoHideCursor = cfg.AutoHideCursor;
InvertCursorY = cfg.InvertCursorY;
foreach (GamepadBindingRowViewModel row in _allRows)
row.Refresh(cfg.GetInput(row.Action), kind, _capturingAction);
}
finally
{
_loading = false;
}
}
partial void OnGamepadEnabledChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.Enabled = value; return c; });
}
partial void OnSelectedStickModeChanged(StickModeChoice value)
{
if (!_loading && value is not null)
_service.UpdateConfig(c => { c.StickMode = value.Mode; return c; });
}
partial void OnDeadzoneChanged(double value)
{
DeadzonePercentText = $"{Math.Round(value * 100)}%";
if (!_loading)
_service.UpdateConfig(c => { c.Deadzone = value; return c; });
}
partial void OnTriggerThresholdChanged(double value)
{
TriggerPercentText = $"{Math.Round(value * 100)}%";
if (!_loading)
_service.UpdateConfig(c => { c.TriggerThreshold = value; return c; });
}
partial void OnCursorSensitivityChanged(double value)
{
CursorSensitivityText = $"{value:0.0}x";
if (!_loading)
_service.UpdateConfig(c => { c.CursorSensitivity = value; return c; });
}
partial void OnAutoHideCursorChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.AutoHideCursor = value; return c; });
}
partial void OnVibrationChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.Vibration = value; return c; });
}
public void StartPressFeedback()
{
_service.ActionExecuted -= OnActionExecuted;
_service.ActionExecuted += OnActionExecuted;
_service.BindingPressed -= OnActionExecuted;
_service.BindingPressed += OnActionExecuted;
_service.RawButton -= OnRawButton;
_service.RawButton += OnRawButton;
}
public void StopPressFeedback()
{
_service.ActionExecuted -= OnActionExecuted;
_service.BindingPressed -= OnActionExecuted;
_service.RawButton -= OnRawButton;
if (IsTestMode)
SetTestMode(false);
foreach (GamepadBindingRowViewModel row in _allRows)
row.StopFlash();
}
private void OnActionExecuted(GamepadAction action)
=> Dispatcher.UIThread.Post(() =>
{
foreach (GamepadBindingRowViewModel row in _allRows)
{
if (row.Action == action)
{
row.FlashPressed();
return;
}
}
});
partial void OnInvertCursorYChanged(bool value)
{
if (!_loading)
_service.UpdateConfig(c => { c.InvertCursorY = value; return c; });
}
[ObservableProperty]
private string _lastPressedText = "Press any button on your controller.";
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(TestModeLabel))]
private bool _isTestMode;
public string TestModeLabel => IsTestMode ? "Stop testing" : "Test buttons";
private long _lastRawTick;
private DispatcherTimer? _testTimer;
[RelayCommand]
private void ToggleTestMode() => SetTestMode(!IsTestMode);
private void SetTestMode(bool on)
{
IsTestMode = on;
PadMenuNav.Suspended = on;
_testTimer?.Stop();
if (!on)
return;
_lastRawTick = Environment.TickCount64;
_testTimer ??= new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) =>
{
if (Environment.TickCount64 - _lastRawTick >= 8000)
{
SetTestMode(false);
FeedbackMessage = "Button test ended.";
}
});
_testTimer.Start();
}
private void OnRawButton(GamepadInputCode code, bool down)
{
_lastRawTick = Environment.TickCount64;
if (!down)
return;
string name = GamepadCatalog.FormatInput(code, _service.GlyphKind);
GamepadAction? action = _service.Config.FindAction(code);
LastPressedText = action is { } a ? $"Last pressed: {name} · {FindLabel(a)}" : $"Last pressed: {name} · not set to anything";
}
[RelayCommand]
private void DetectController()
{
FeedbackMessage = _service.Ping()
? "Sent a strong buzz to your controller. No buzz means it has no vibration motor."
: "No controller found yet. Press a button on your controller after pairing.";
}
[RelayCommand]
private void RefreshControllers()
{
_service.RefreshConnectedDevices(notifyToast: false);
LoadFromService();
FeedbackMessage = HasConnectedController ? "Controller list refreshed." : "No controller found yet. Press a button on your controller after pairing.";
}
[RelayCommand]
private void ApplyPreset(string presetId)
{
CancelCapture();
_service.ApplyPreset(presetId);
FeedbackMessage = $"Loaded {GamepadCatalog.PresetName(presetId)} preset.";
}
[RelayCommand]
private void ResetDefaults()
{
CancelCapture();
_service.UpdateConfig(_ => GamepadCatalog.CreatePreset(GamepadCatalog.PresetActionRpg));
FeedbackMessage = "Reset all controller bindings and sensitivity settings to defaults.";
}
[RelayCommand]
private void ResumeController()
{
_service.IsPaused = false;
FeedbackMessage = "Controller input resumed.";
}
[RelayCommand]
private void CancelCapture()
{
_capturingAction = null;
IsCapturing = false;
CapturePrompt = string.Empty;
_service.CancelCapture();
RefreshAllRowStates();
}
[RelayCommand]
private void UnbindCaptured()
{
if (_capturingAction is not { } target)
return;
_capturingAction = null;
IsCapturing = false;
CapturePrompt = string.Empty;
_service.CancelCapture();
_service.UpdateConfig(c => { c.Assign(target, GamepadInputCode.None); return c; });
FeedbackMessage = $"Cleared binding for {FindLabel(target)}.";
}
private void BeginCaptureRow(GamepadBindingRowViewModel row)
{
_capturingAction = row.Action;
IsCapturing = true;
CapturePrompt = $"Press any button, trigger (LT/RT), or D-pad to bind to \"{row.Label}\"...";
FeedbackMessage = string.Empty;
RefreshAllRowStates();
_service.BeginCapture(captured =>
{
_capturingAction = null;
IsCapturing = false;
CapturePrompt = string.Empty;
GamepadAction? displaced = null;
_service.UpdateConfig(cfg =>
{
displaced = cfg.Assign(row.Action, captured);
return cfg;
});
string keyName = GamepadCatalog.FormatInput(captured, _service.GlyphKind);
FeedbackMessage = displaced.HasValue
? $"Bound {row.Label} to {keyName} (reassigned from {FindLabel(displaced.Value)})."
: $"Bound {row.Label} to {keyName}.";
});
}
private void ClearBindingRow(GamepadBindingRowViewModel row)
{
if (_capturingAction == row.Action)
CancelCapture();
_service.UpdateConfig(c => { c.Assign(row.Action, GamepadInputCode.None); return c; });
FeedbackMessage = $"Unbound {row.Label}.";
}
private void RefreshAllRowStates()
{
GamepadConfig cfg = _service.Config;
ControllerKind kind = _service.GlyphKind;
foreach (GamepadBindingRowViewModel row in _allRows)
row.Refresh(cfg.GetInput(row.Action), kind, _capturingAction);
}
private static string FindLabel(GamepadAction action)
{
foreach (GamepadActionDescriptor d in GamepadCatalog.Actions)
{
if (d.Action == action)
return d.Label;
}
return action.ToString();
}
private static StickModeChoice FindStickMode(GamepadStickMode mode)
{
foreach (StickModeChoice choice in StickModes)
{
if (choice.Mode == mode)
return choice;
}
return StickModes[0];
}
private static string FormatKind(ControllerKind kind) => kind switch
{
ControllerKind.Xbox => "Xbox",
ControllerKind.PlayStation => "PlayStation",
ControllerKind.Nintendo => "Switch / Nintendo",
_ => "HID Gamepad",
};
}
