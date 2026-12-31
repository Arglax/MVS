using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
namespace MoVibeSkua.Android.Input;
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GamepadAction
{
AutoAttack,
Skill1,
Skill2,
Skill3,
Skill4,
Skill5,
TargetNext,
TargetPrev,
TargetRandom,
CancelTarget,
FindOrAttack,
MoveUp,
MoveDown,
MoveLeft,
MoveRight,
Dash,
Jump,
Rest,
CursorClick,
CursorRightClick,
CursorScrollUp,
CursorScrollDown,
ToggleCursor,
OpenInventory,
OpenBank,
OpenQuestLog,
OpenCharacterPanel,
OpenAreaList,
OpenFriendsList,
OpenOutfits,
OpenGameOptions,
OpenQuickPanel,
OpenMvsGameOpts,
OpenDrops,
OpenChat,
HideUi,
HidePlayers,
HideMonsters,
DeclineAllDrops,
ToggleBotRails,
ToggleScript,
ToggleAutoAttackBot,
ArmyNextClient,
ArmyPrevClient,
OpenControllerSettings,
ToggleGamepadPause,
QuickOrScripts,
CrestTap,
}
public enum GamepadActionCategory
{
Combat,
Movement,
VirtualCursor,
GameWindows,
ShellAndArmy,
}
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GamepadInputCode
{
None,
ButtonA,
ButtonB,
ButtonX,
ButtonY,
ButtonL1,
ButtonR1,
TriggerLeft,
TriggerRight,
ButtonL3,
ButtonR3,
ButtonStart,
ButtonSelect,
ButtonMode,
DpadUp,
DpadDown,
DpadLeft,
DpadRight,
ButtonC,
ButtonZ,
Button1,
Button2,
Button3,
Button4,
}
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GamepadStickMode
{
Move,
SwapSticks,
CursorOnly,
}
public enum ControllerKind
{
Generic,
Xbox,
PlayStation,
Nintendo,
}
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GamepadGlyphStyle
{
Auto,
PlayStation,
Xbox,
Nintendo,
Generic,
}
public sealed record GamepadDeviceInfo(int DeviceId, string Name, int VendorId, int ProductId, ControllerKind Kind, string Link = "");
public sealed record GamepadActionDescriptor(
GamepadAction Action,
GamepadActionCategory Category,
string Label,
string Description);
public static class GamepadCatalog
{
public const string PresetActionRpg = "action_rpg";
public const string PresetCursorSkills = "cursor_skills";
public const string PresetArglaxDefault = "arglax_default";
public const string PresetCustom = "custom";
public static string PresetName(string presetId) => presetId switch
{
PresetActionRpg => "Action RPG",
PresetCursorSkills => "Cursor + Skills",
PresetArglaxDefault => "ArglaxDefault",
_ => "Custom",
};
public static IReadOnlyList<GamepadActionDescriptor> Actions { get; } = new GamepadActionDescriptor[]
{
new(GamepadAction.AutoAttack, GamepadActionCategory.Combat, "Auto Attack", "Basic attack (Slot 0). With nothing targeted it picks the nearest monster first."),
new(GamepadAction.Skill1, GamepadActionCategory.Combat, "Skill 1", "Casts first class skill (Slot 1)."),
new(GamepadAction.Skill2, GamepadActionCategory.Combat, "Skill 2", "Casts second class skill (Slot 2)."),
new(GamepadAction.Skill3, GamepadActionCategory.Combat, "Skill 3", "Casts third class skill (Slot 3)."),
new(GamepadAction.Skill4, GamepadActionCategory.Combat, "Skill 4", "Casts fourth class skill (Slot 4)."),
new(GamepadAction.Skill5, GamepadActionCategory.Combat, "Potion / Scroll (Skill 5)", "Uses equipped potion or scroll slot (Slot 5)."),
new(GamepadAction.TargetNext, GamepadActionCategory.Combat, "Target Next Monster", "Cycles forward through living monsters in the cell."),
new(GamepadAction.TargetPrev, GamepadActionCategory.Combat, "Target Previous Monster", "Cycles backward through living monsters in the cell."),
new(GamepadAction.TargetRandom, GamepadActionCategory.Combat, "Target Random Monster", "Targets a random monster in the cell."),
new(GamepadAction.CancelTarget, GamepadActionCategory.Combat, "Cancel Target", "Stops attacking and clears current target."),
new(GamepadAction.FindOrAttack, GamepadActionCategory.Combat, "Find Monster / Attack", "First press targets the nearest monster. Pressed again with a monster targeted, it attacks."),
new(GamepadAction.Dash, GamepadActionCategory.Movement, "Dash", "Uses AQW's native dash in your movement direction."),
new(GamepadAction.Jump, GamepadActionCategory.Movement, "Jump", "Plays jump animation."),
new(GamepadAction.Rest, GamepadActionCategory.Movement, "Rest", "Rests / sits to regenerate HP and MP."),
new(GamepadAction.MoveUp, GamepadActionCategory.Movement, "Walk Up", "Walks upward (for D-pad movement bindings)."),
new(GamepadAction.MoveDown, GamepadActionCategory.Movement, "Walk Down", "Walks downward (for D-pad movement bindings)."),
new(GamepadAction.MoveLeft, GamepadActionCategory.Movement, "Walk Left", "Walks left (for D-pad movement bindings)."),
new(GamepadAction.MoveRight, GamepadActionCategory.Movement, "Walk Right", "Walks right (for D-pad movement bindings)."),
new(GamepadAction.CursorClick, GamepadActionCategory.VirtualCursor, "Cursor Left Click", "Clicks or drags at the virtual cursor (Flash UI or MVS panels)."),
new(GamepadAction.CursorRightClick, GamepadActionCategory.VirtualCursor, "Cursor Right Click", "Sends secondary/context click at the virtual cursor."),
new(GamepadAction.CursorScrollUp, GamepadActionCategory.VirtualCursor, "Scroll List Up", "Scrolls up at the virtual cursor."),
new(GamepadAction.CursorScrollDown, GamepadActionCategory.VirtualCursor, "Scroll List Down", "Scrolls down at the virtual cursor."),
new(GamepadAction.ToggleCursor, GamepadActionCategory.VirtualCursor, "Show / Hide Cursor", "Toggles the virtual cursor visibility."),
new(GamepadAction.OpenInventory, GamepadActionCategory.GameWindows, "Inventory", "Opens or closes Bag / Inventory."),
new(GamepadAction.OpenBank, GamepadActionCategory.GameWindows, "Bank", "Opens or closes Bank (requires Bank Pet / Cape / Staff)."),
new(GamepadAction.OpenQuestLog, GamepadActionCategory.GameWindows, "Quest Log", "Opens or closes the Quest Log."),
new(GamepadAction.OpenCharacterPanel, GamepadActionCategory.GameWindows, "Character Panel", "Opens or closes your character sheet."),
new(GamepadAction.OpenAreaList, GamepadActionCategory.GameWindows, "Area Player List", "Opens or closes the room's /who player list."),
new(GamepadAction.OpenFriendsList, GamepadActionCategory.GameWindows, "Friends List", "Opens or closes Friends List."),
new(GamepadAction.OpenOutfits, GamepadActionCategory.GameWindows, "Outfits", "Opens AQW saved Outfits."),
new(GamepadAction.OpenGameOptions, GamepadActionCategory.GameWindows, "AQW Options", "Opens AQW's native in-game Options menu."),
new(GamepadAction.OpenQuickPanel, GamepadActionCategory.GameWindows, "MVS Quick & Travel", "Opens MVS's Quick Actions & Fast Travel overlay."),
new(GamepadAction.OpenMvsGameOpts, GamepadActionCategory.GameWindows, "MVS Game Options", "Opens MVS's touch-friendly AQW Advanced Options overlay."),
new(GamepadAction.OpenDrops, GamepadActionCategory.GameWindows, "MVS Drops Panel", "Opens or closes the MVS Drops overlay."),
new(GamepadAction.OpenChat, GamepadActionCategory.GameWindows, "Open Game Chat", "Focuses AQW chat bar and brings up typing input."),
new(GamepadAction.HideUi, GamepadActionCategory.GameWindows, "Hide Game UI", "Toggles AQW's HUD visibility."),
new(GamepadAction.HidePlayers, GamepadActionCategory.GameWindows, "Hide Players", "Hides or shows other players in the room."),
new(GamepadAction.HideMonsters, GamepadActionCategory.GameWindows, "Hide Monsters", "Hides or shows monsters in the room."),
new(GamepadAction.DeclineAllDrops, GamepadActionCategory.GameWindows, "Decline All Drops", "Declines all pending drop notifications."),
new(GamepadAction.ToggleBotRails, GamepadActionCategory.ShellAndArmy, "Switch Game / Bot Rails", "Toggles the MVS side/bottom rails between Game and Bot tools."),
new(GamepadAction.ToggleScript, GamepadActionCategory.ShellAndArmy, "Start / Stop Script", "Starts or stops the active Skua script."),
new(GamepadAction.ToggleAutoAttackBot, GamepadActionCategory.ShellAndArmy, "Toggle Bot Auto Attack", "Starts or stops MVS's built-in Auto Attack / Class bot."),
new(GamepadAction.ArmyNextClient, GamepadActionCategory.ShellAndArmy, "Next Army Client", "Switches focus to the next running Army client."),
new(GamepadAction.ArmyPrevClient, GamepadActionCategory.ShellAndArmy, "Previous Army Client", "Switches focus to the previous running Army client."),
new(GamepadAction.OpenControllerSettings, GamepadActionCategory.ShellAndArmy, "Controller Settings", "Opens this Controller / Gamepad mapping page."),
new(GamepadAction.ToggleGamepadPause, GamepadActionCategory.ShellAndArmy, "Pause / Resume Controller", "Temporarily pauses or resumes controller input."),
new(GamepadAction.QuickOrScripts, GamepadActionCategory.ShellAndArmy, "Quick Panel / Scripts", "Opens Quick & Travel while the game buttons show, and Scripts while the bot tools show."),
new(GamepadAction.CrestTap, GamepadActionCategory.ShellAndArmy, "Tap the MVS Crest", "The same as one tap on the MVS crest."),
};
public static ControllerKind ClassifyVendor(int vendorId, string? name)
{
if (vendorId == 0x054C)
return ControllerKind.PlayStation;
if (vendorId == 0x045E)
return ControllerKind.Xbox;
if (vendorId == 0x057E)
return ControllerKind.Nintendo;
if (!string.IsNullOrWhiteSpace(name))
{
string lower = name.ToLowerInvariant();
if (lower.Contains("dualsense") || lower.Contains("dualshock") || lower.Contains("playstation") || lower.Contains("wireless controller"))
return ControllerKind.PlayStation;
if (lower.Contains("xbox") || lower.Contains("x-input"))
return ControllerKind.Xbox;
if (lower.Contains("nintendo") || lower.Contains("joy-con") || lower.Contains("pro controller") || lower.Contains("switch"))
return ControllerKind.Nintendo;
}
return ControllerKind.Generic;
}
public static string ShortLabel(GamepadInputCode code, ControllerKind kind)
{
return code switch
{
GamepadInputCode.ButtonL1 => kind == ControllerKind.Xbox ? "LB" : kind == ControllerKind.Nintendo ? "L" : "L1",
GamepadInputCode.ButtonR1 => kind == ControllerKind.Xbox ? "RB" : kind == ControllerKind.Nintendo ? "R" : "R1",
GamepadInputCode.TriggerLeft => kind == ControllerKind.Xbox ? "LT" : kind == ControllerKind.Nintendo ? "ZL" : "L2",
GamepadInputCode.TriggerRight => kind == ControllerKind.Xbox ? "RT" : kind == ControllerKind.Nintendo ? "ZR" : "R2",
GamepadInputCode.ButtonL3 => "L3",
GamepadInputCode.ButtonR3 => "R3",
GamepadInputCode.ButtonStart => kind == ControllerKind.PlayStation ? "Options" : kind == ControllerKind.Xbox ? "Menu" : kind == ControllerKind.Nintendo ? "+" : "Start",
GamepadInputCode.ButtonSelect => kind == ControllerKind.PlayStation ? "Share" : kind == ControllerKind.Xbox ? "View" : kind == ControllerKind.Nintendo ? "-" : "Select",
GamepadInputCode.ButtonMode => kind == ControllerKind.PlayStation ? "PS" : "Home",
GamepadInputCode.ButtonC => "C",
GamepadInputCode.ButtonZ => "Z",
GamepadInputCode.Button1 => "1",
GamepadInputCode.Button2 => "2",
GamepadInputCode.Button3 => "3",
GamepadInputCode.Button4 => "4",
_ => string.Empty,
};
}
public static string FormatInput(GamepadInputCode code, ControllerKind kind = ControllerKind.Generic)
{
return code switch
{
GamepadInputCode.None => "Unbound",
GamepadInputCode.ButtonA => kind switch
{
ControllerKind.PlayStation => "Cross (×)",
ControllerKind.Nintendo => "B (Bottom)",
ControllerKind.Xbox => "A",
_ => "A / Cross",
},
GamepadInputCode.ButtonB => kind switch
{
ControllerKind.PlayStation => "Circle (○)",
ControllerKind.Nintendo => "A (Right)",
ControllerKind.Xbox => "B",
_ => "B / Circle",
},
GamepadInputCode.ButtonX => kind switch
{
ControllerKind.PlayStation => "Square (□)",
ControllerKind.Nintendo => "Y (Left)",
ControllerKind.Xbox => "X",
_ => "X / Square",
},
GamepadInputCode.ButtonY => kind switch
{
ControllerKind.PlayStation => "Triangle (△)",
ControllerKind.Nintendo => "X (Top)",
ControllerKind.Xbox => "Y",
_ => "Y / Triangle",
},
GamepadInputCode.ButtonL1 => kind == ControllerKind.PlayStation ? "L1" : kind == ControllerKind.Nintendo ? "L" : "LB / L1",
GamepadInputCode.ButtonR1 => kind == ControllerKind.PlayStation ? "R1" : kind == ControllerKind.Nintendo ? "R" : "RB / R1",
GamepadInputCode.TriggerLeft => kind == ControllerKind.PlayStation ? "L2 Trigger" : kind == ControllerKind.Nintendo ? "ZL" : "LT / L2",
GamepadInputCode.TriggerRight => kind == ControllerKind.PlayStation ? "R2 Trigger" : kind == ControllerKind.Nintendo ? "ZR" : "RT / R2",
GamepadInputCode.ButtonL3 => "L3 (Left Stick Click)",
GamepadInputCode.ButtonR3 => "R3 (Right Stick Click)",
GamepadInputCode.ButtonStart => kind == ControllerKind.PlayStation ? "Options" : "Menu / Start",
GamepadInputCode.ButtonSelect => kind == ControllerKind.PlayStation ? "Create / Share" : "View / Select",
GamepadInputCode.ButtonMode => "Home / Guide",
GamepadInputCode.DpadUp => "D-Pad Up",
GamepadInputCode.DpadDown => "D-Pad Down",
GamepadInputCode.DpadLeft => "D-Pad Left",
GamepadInputCode.DpadRight => "D-Pad Right",
GamepadInputCode.ButtonC => "C Button",
GamepadInputCode.ButtonZ => "Z Button",
GamepadInputCode.Button1 => "Button 1",
GamepadInputCode.Button2 => "Button 2",
GamepadInputCode.Button3 => "Button 3",
GamepadInputCode.Button4 => "Button 4",
_ => code.ToString(),
};
}
public static GamepadConfig CreatePreset(string presetId)
{
GamepadConfig cfg = new()
{
Enabled = true,
PresetId = presetId,
Deadzone = 0.18,
TriggerThreshold = 0.35,
CursorSensitivity = 1.0,
AutoHideCursor = true,
InvertCursorY = false,
HoldMovementWhileCasting = true,
};
if (presetId == PresetArglaxDefault)
{
cfg.Name = PresetName(presetId);
cfg.StickMode = GamepadStickMode.Move;
cfg.DpadRails = true;
cfg.RightStickTarget = true;
cfg.RightStickMenu = true;
cfg.Bindings = new Dictionary<GamepadAction, GamepadInputCode>
{
[GamepadAction.Skill1] = GamepadInputCode.ButtonA,
[GamepadAction.Skill2] = GamepadInputCode.ButtonX,
[GamepadAction.Skill3] = GamepadInputCode.ButtonB,
[GamepadAction.Skill4] = GamepadInputCode.ButtonY,
[GamepadAction.AutoAttack] = GamepadInputCode.ButtonR1,
[GamepadAction.Skill5] = GamepadInputCode.TriggerRight,
[GamepadAction.CancelTarget] = GamepadInputCode.ButtonL1,
[GamepadAction.CursorClick] = GamepadInputCode.TriggerLeft,
[GamepadAction.Dash] = GamepadInputCode.ButtonL3,
[GamepadAction.FindOrAttack] = GamepadInputCode.ButtonR3,
[GamepadAction.ToggleBotRails] = GamepadInputCode.ButtonSelect,
[GamepadAction.QuickOrScripts] = GamepadInputCode.ButtonStart,
[GamepadAction.CrestTap] = GamepadInputCode.ButtonMode,
};
return cfg;
}
if (presetId == PresetCursorSkills)
{
cfg.StickMode = GamepadStickMode.CursorOnly;
cfg.Bindings = new Dictionary<GamepadAction, GamepadInputCode>
{
[GamepadAction.CursorClick] = GamepadInputCode.ButtonA,
[GamepadAction.CancelTarget] = GamepadInputCode.ButtonB,
[GamepadAction.Skill1] = GamepadInputCode.ButtonX,
[GamepadAction.Skill2] = GamepadInputCode.ButtonY,
[GamepadAction.TargetNext] = GamepadInputCode.ButtonL1,
[GamepadAction.Skill3] = GamepadInputCode.ButtonR1,
[GamepadAction.AutoAttack] = GamepadInputCode.TriggerLeft,
[GamepadAction.Skill4] = GamepadInputCode.TriggerRight,
[GamepadAction.Skill5] = GamepadInputCode.ButtonL3,
[GamepadAction.CursorRightClick] = GamepadInputCode.ButtonR3,
[GamepadAction.MoveUp] = GamepadInputCode.DpadUp,
[GamepadAction.MoveDown] = GamepadInputCode.DpadDown,
[GamepadAction.MoveLeft] = GamepadInputCode.DpadLeft,
[GamepadAction.MoveRight] = GamepadInputCode.DpadRight,
[GamepadAction.OpenQuickPanel] = GamepadInputCode.ButtonStart,
[GamepadAction.OpenInventory] = GamepadInputCode.ButtonSelect,
};
return cfg;
}
cfg.PresetId = PresetActionRpg;
cfg.StickMode = GamepadStickMode.Move;
cfg.Bindings = new Dictionary<GamepadAction, GamepadInputCode>
{
[GamepadAction.AutoAttack] = GamepadInputCode.ButtonA,
[GamepadAction.Skill1] = GamepadInputCode.ButtonX,
[GamepadAction.Skill2] = GamepadInputCode.ButtonY,
[GamepadAction.Skill3] = GamepadInputCode.ButtonB,
[GamepadAction.Skill4] = GamepadInputCode.ButtonR1,
[GamepadAction.Skill5] = GamepadInputCode.TriggerRight,
[GamepadAction.TargetNext] = GamepadInputCode.ButtonL1,
[GamepadAction.Dash] = GamepadInputCode.TriggerLeft,
[GamepadAction.Rest] = GamepadInputCode.ButtonL3,
[GamepadAction.CursorClick] = GamepadInputCode.ButtonR3,
[GamepadAction.OpenQuestLog] = GamepadInputCode.DpadUp,
[GamepadAction.OpenInventory] = GamepadInputCode.DpadLeft,
[GamepadAction.OpenDrops] = GamepadInputCode.DpadRight,
[GamepadAction.CancelTarget] = GamepadInputCode.DpadDown,
[GamepadAction.OpenQuickPanel] = GamepadInputCode.ButtonStart,
[GamepadAction.ToggleBotRails] = GamepadInputCode.ButtonSelect,
};
return cfg;
}
}
public sealed class GamepadConfig
{
public int Version { get; set; } = 1;
public bool Enabled { get; set; } = true;
public string PresetId { get; set; } = GamepadCatalog.PresetActionRpg;
public GamepadStickMode StickMode { get; set; } = GamepadStickMode.Move;
public double Deadzone { get; set; } = 0.18;
public double TriggerThreshold { get; set; } = 0.35;
public double CursorSensitivity { get; set; } = 1.0;
public bool AutoHideCursor { get; set; } = true;
public bool InvertCursorY { get; set; }
public bool HoldMovementWhileCasting { get; set; } = true;
public bool Vibration { get; set; } = true;
public GamepadGlyphStyle GlyphStyle { get; set; } = GamepadGlyphStyle.Auto;
public string Name { get; set; } = string.Empty;
public bool DpadRails { get; set; }
public bool RightStickTarget { get; set; }
public bool RightStickMenu { get; set; }
public Dictionary<GamepadAction, GamepadInputCode> Bindings { get; set; } = new();
public GamepadConfig Clone() => new()
{
Version = Version,
Enabled = Enabled,
PresetId = PresetId,
StickMode = StickMode,
Deadzone = Deadzone,
TriggerThreshold = TriggerThreshold,
CursorSensitivity = CursorSensitivity,
AutoHideCursor = AutoHideCursor,
InvertCursorY = InvertCursorY,
HoldMovementWhileCasting = HoldMovementWhileCasting,
Vibration = Vibration,
GlyphStyle = GlyphStyle,
Name = Name,
DpadRails = DpadRails,
RightStickTarget = RightStickTarget,
RightStickMenu = RightStickMenu,
Bindings = new Dictionary<GamepadAction, GamepadInputCode>(Bindings),
};
public GamepadAction? Assign(GamepadAction action, GamepadInputCode input)
{
GamepadAction? displaced = null;
if (input == GamepadInputCode.None)
{
Bindings.Remove(action);
PresetId = GamepadCatalog.PresetCustom;
return null;
}
foreach (KeyValuePair<GamepadAction, GamepadInputCode> pair in Bindings)
{
if (pair.Key != action && pair.Value == input)
{
displaced = pair.Key;
break;
}
}
if (displaced.HasValue)
Bindings.Remove(displaced.Value);
Bindings[action] = input;
PresetId = GamepadCatalog.PresetCustom;
return displaced;
}
public GamepadInputCode GetInput(GamepadAction action)
=> Bindings.TryGetValue(action, out GamepadInputCode code) ? code : GamepadInputCode.None;
public GamepadAction? FindAction(GamepadInputCode input)
{
if (input == GamepadInputCode.None)
return null;
foreach (KeyValuePair<GamepadAction, GamepadInputCode> pair in Bindings)
{
if (pair.Value == input)
return pair.Key;
}
return null;
}
}
public static class GamepadMath
{
public static (float X, float Y) ApplyRadialDeadzone(float rawX, float rawY, double deadzone)
{
double dz = Math.Clamp(deadzone, 0.02, 0.65);
double mag = Math.Sqrt((rawX * rawX) + (rawY * rawY));
if (mag <= dz || mag <= 1e-6)
return (0f, 0f);
double clampedMag = Math.Min(1.0, mag);
double scaled = (clampedMag - dz) / (1.0 - dz);
double factor = scaled / mag;
return ((float)(rawX * factor), (float)(rawY * factor));
}
public static (float X, float Y) ApplyCursorCurve(float nx, float ny, bool invertY)
{
if (nx == 0f && ny == 0f)
return (0f, 0f);
double mag = Math.Min(1.0, Math.Sqrt((nx * nx) + (ny * ny)));
double curved = (0.35 * mag) + (0.65 * mag * mag);
double factor = mag > 1e-6 ? curved / mag : 0.0;
float outX = (float)(nx * factor);
float outY = (float)((invertY ? -ny : ny) * factor);
return (outX, outY);
}
public static bool NextTriggerPressed(bool currentlyPressed, float value, double threshold)
{
double pressAt = Math.Clamp(threshold, 0.10, 0.90);
double releaseAt = Math.Max(0.05, pressAt - 0.10);
return currentlyPressed ? value >= releaseAt : value >= pressAt;
}
}
