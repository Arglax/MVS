using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Skua.Core.Interfaces;
using Skua.Core.Models;
using Skua.Core.Models.Items;
namespace MoVibeSkua.Android.Bot;
public static class MobileLoadouts
{
public const int SlotCount = 5;
private const int MaxName = 24;
private static IScriptInterface? _bot;
private static int _busy;
private static readonly object FileGate = new();
public static void Hook(IScriptInterface bot)
{
_bot = bot;
Skua.App.Avalonia.ViewModels.AutoViewModel.QuickLoadouts = Saved;
IFlashUtil flash = Ioc.Default.GetRequiredService<IFlashUtil>();
flash.FlashCall += (function, args) =>
{
if (function != "mvsLoadout" || args is not { Length: > 0 })
return;
string raw = args[0]?.ToString() ?? string.Empty;
_ = Task.Run(() => HandleAsync(raw));
};
}
private static async Task HandleAsync(string raw)
{
try
{
JObject req = JObject.Parse(raw);
string op = req.Value<string>("op") ?? "list";
int slot = req.Value<int?>("slot") ?? -1;
string name = (req.Value<string>("name") ?? string.Empty).Trim();
string piece = req.Value<string>("piece") ?? string.Empty;
switch (op)
{
case "items": PostItems(slot, piece); break;
case "set": SetPiece(slot, piece, name); break;
case "save": Save(slot); break;
case "equip": await EquipAsync(slot); break;
case "rename": Rename(slot, name); break;
case "clear": Clear(slot); break;
default: Post(null, true); break;
}
}
catch (Exception ex)
{
Trace.WriteLine($"[MobileLoadouts] {ex.Message}");
Post("Something went wrong. Try again.", false);
}
}
private static bool InGame => _bot is { Player.LoggedIn: true } && !string.IsNullOrWhiteSpace(_bot.Player.Username);
private static bool ValidSlot(int slot) => slot >= 0 && slot < SlotCount;
private static void Save(int slot)
{
if (!ValidSlot(slot) || !InGame)
{
Post("Log in to a character first.", false);
return;
}
ILoadoutService service = Ioc.Default.GetRequiredService<ILoadoutService>();
LoadoutProfile?[] slots = Load();
string keepName = slots[slot]?.Name is { Length: > 0 } n ? n : DefaultName(slot);
LoadoutProfile now = service.CreateFromCurrentEquipped(keepName);
if (string.IsNullOrWhiteSpace(now.Class))
{
Post("No class is equipped. Equip a class, then save again.", false);
return;
}
slots[slot] = now;
Store(slots);
Post($"Saved your gear in {keepName}.", true);
}
private static async Task EquipAsync(int slot)
{
if (!ValidSlot(slot) || !InGame)
{
Post("Log in to a character first.", false);
return;
}
LoadoutProfile? profile = Load()[slot];
if (profile is null || string.IsNullOrWhiteSpace(profile.Class))
{
Post("This slot is empty. Tap Save current gear first.", false);
return;
}
if (Ioc.Default.GetService<IScriptManager>()?.ScriptRunning == true)
{
Post("Stop the running script first, then equip.", false);
return;
}
if (Interlocked.Exchange(ref _busy, 1) == 1)
{
Post("Still equipping the last loadout. Wait a moment.", false);
return;
}
try
{
Post($"Equipping {profile.Name}...", true);
ILoadoutService service = Ioc.Default.GetRequiredService<ILoadoutService>();
List<string> missing = await service.EquipLoadoutAsync(profile, applyEnhancements: false);
Interlocked.Exchange(ref _busy, 0);
if (missing.Count == 0)
Post($"Equipped {profile.Name}.", true);
else
{
List<InventoryItem> bag = _bot?.Inventory.Items ?? new List<InventoryItem>();
bool InBag(string n) => bag.Any(i => i is not null && string.Equals(Clean(i.Name ?? string.Empty), Clean(n), StringComparison.OrdinalIgnoreCase));
List<string> refused = missing.Where(InBag).ToList();
List<string> gone = missing.Where(n => !InBag(n)).ToList();
string text = $"Equipped the rest of {profile.Name}.";
if (refused.Count > 0)
text += $" The game would not equip: {string.Join(", ", refused)} (member-only items need an active membership).";
if (gone.Count > 0)
text += $" Not found in your inventory: {string.Join(", ", gone)}.";
Post(text, false);
}
}
finally
{
Interlocked.Exchange(ref _busy, 0);
}
}
private static void Rename(int slot, string name)
{
if (!ValidSlot(slot) || !InGame)
{
Post("Log in to a character first.", false);
return;
}
name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
if (name.Length > MaxName)
name = name[..MaxName];
if (name.Length == 0)
{
Post("Type a name first.", false);
return;
}
LoadoutProfile?[] slots = Load();
(slots[slot] ??= new LoadoutProfile()).Name = name;
Store(slots);
Post($"Renamed to {name}.", true);
}
private static void Clear(int slot)
{
if (!ValidSlot(slot) || !InGame)
{
Post("Log in to a character first.", false);
return;
}
LoadoutProfile?[] slots = Load();
slots[slot] = null;
Store(slots);
Post($"Cleared {DefaultName(slot)}.", true);
}
private static string DefaultName(int slot) => $"Slot {slot + 1}";
private static readonly HashSet<ItemCategory> WeaponCategories = new()
{
ItemCategory.Sword, ItemCategory.Axe, ItemCategory.Dagger, ItemCategory.Gun, ItemCategory.HandGun,
ItemCategory.Rifle, ItemCategory.Bow, ItemCategory.Mace, ItemCategory.Gauntlet, ItemCategory.Polearm,
ItemCategory.Staff, ItemCategory.Wand, ItemCategory.Whip
};
private static bool Fits(string piece, ItemCategory category) => piece switch
{
"cls" => category == ItemCategory.Class,
"armor" => category == ItemCategory.Armor,
"helm" => category == ItemCategory.Helm,
"cape" => category == ItemCategory.Cape,
"weapon" => WeaponCategories.Contains(category),
"potion" => category == ItemCategory.Item,
_ => false
};
private static readonly HashSet<string> UsableKinds = new(StringComparer.OrdinalIgnoreCase) { "potion", "elixir", "tonic", "scroll" };
private static bool Fits(string piece, InventoryItem item) =>
Fits(piece, item.Category) && (piece != "potion" || UsableKinds.Contains((item.FileName ?? string.Empty).Trim()));
private static string Clean(string name) => name.Replace("&amp;", "&");
private static void PostItems(int slot, string piece)
{
if (!ValidSlot(slot) || !InGame)
{
Post("Log in to a character first.", false);
return;
}
List<string> names = (_bot!.Inventory.Items ?? new List<InventoryItem>())
.Where(i => i is not null && !string.IsNullOrWhiteSpace(i.Name) && Fits(piece, i))
.Select(i => Clean(i.Name))
.Distinct(StringComparer.OrdinalIgnoreCase)
.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
.ToList();
LoadoutProfile? p = Load()[slot];
var msg = new JObject
{
["t"] = "loadoutItems",
["slot"] = slot,
["piece"] = piece,
["current"] = p is null ? string.Empty : Get(p, piece),
["items"] = new JArray(names)
};
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand(msg.ToString(Formatting.None));
}
private static string Get(LoadoutProfile p, string piece) => piece switch
{
"cls" => p.Class,
"armor" => p.Armor,
"helm" => p.Helm,
"weapon" => p.Weapon,
"cape" => p.Cape,
"potion" => p.Potion,
_ => string.Empty
};
private static void SetPiece(int slot, string piece, string name)
{
if (!ValidSlot(slot) || !InGame)
{
Post("Log in to a character first.", false);
return;
}
if (name.Length == 0 && piece == "cls")
{
Post("A loadout needs a class. Pick one from the list.", false);
return;
}
if (name.Length > 0 && !(_bot!.Inventory.Items ?? new List<InventoryItem>())
.Any(i => i is not null && Fits(piece, i) && string.Equals(Clean(i.Name), name, StringComparison.OrdinalIgnoreCase)))
{
Post("That item is not in your inventory any more.", false);
return;
}
LoadoutProfile?[] slots = Load();
LoadoutProfile p = slots[slot] ??= new LoadoutProfile { Name = DefaultName(slot) };
switch (piece)
{
case "cls": p.Class = name; p.ClassPatternID = 0; p.ClassProcID = 0; break;
case "armor": p.Armor = name; break;
case "helm": p.Helm = name; p.HelmPatternID = 0; p.HelmProcID = 0; break;
case "weapon": p.Weapon = name; p.WeaponPatternID = 0; p.WeaponProcID = 0; break;
case "cape": p.Cape = name; p.CapePatternID = 0; p.CapeProcID = 0; break;
case "potion": p.Potion = name; break;
default:
Post("Unknown piece.", false);
return;
}
Store(slots);
Post(name.Length > 0 ? $"{p.Name}: {name} picked." : $"{p.Name}: piece removed.", true);
}
private static string? SlotsFile()
{
if (!InGame)
return null;
string dir = Path.Combine(ClientFileSources.SkuaDIR, "Loadouts", "Mobile");
Directory.CreateDirectory(dir);
return Path.Combine(dir, _bot!.Player.Username.ToLowerInvariant() + ".json");
}
public static IReadOnlyList<LoadoutProfile> Saved() =>
Load().Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Class)).Select(p => p!).ToList();
private static LoadoutProfile?[] Load()
{
var slots = new LoadoutProfile?[SlotCount];
string? path = SlotsFile();
if (path is null || !File.Exists(path))
return slots;
lock (FileGate)
{
try
{
LoadoutProfile?[]? read = JsonConvert.DeserializeObject<LoadoutProfile?[]>(File.ReadAllText(path));
if (read is not null)
Array.Copy(read, slots, Math.Min(read.Length, SlotCount));
}
catch (Exception ex)
{
Trace.WriteLine($"[MobileLoadouts] read: {ex.Message}");
}
}
return slots;
}
private static void Store(LoadoutProfile?[] slots)
{
string? path = SlotsFile();
if (path is null)
return;
lock (FileGate)
{
string tmp = path + ".tmp";
File.WriteAllText(tmp, JsonConvert.SerializeObject(slots, Formatting.Indented));
File.Move(tmp, path, true);
}
}
private static JObject Describe(LoadoutProfile? p, int slot) => new()
{
["name"] = p?.Name is { Length: > 0 } n ? n : DefaultName(slot),
["empty"] = p is null || string.IsNullOrWhiteSpace(p.Class),
["cls"] = p?.Class ?? string.Empty,
["armor"] = p?.Armor ?? string.Empty,
["helm"] = p?.Helm ?? string.Empty,
["weapon"] = p?.Weapon ?? string.Empty,
["cape"] = p?.Cape ?? string.Empty,
["potion"] = p?.Potion ?? string.Empty
};
private static void Post(string? message, bool ok)
{
bool inGame = InGame;
LoadoutProfile?[] slots = inGame ? Load() : new LoadoutProfile?[SlotCount];
var msg = new JObject
{
["t"] = "loadouts",
["inGame"] = inGame,
["busy"] = Volatile.Read(ref _busy) == 1,
["ok"] = ok,
["msg"] = message ?? string.Empty,
["slots"] = new JArray(Enumerable.Range(0, SlotCount).Select(i => Describe(slots[i], i)))
};
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand(msg.ToString(Formatting.None));
}
}
