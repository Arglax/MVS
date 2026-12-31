using System;
using System.Collections.Generic;
using Material.Icons;
namespace MoVibeSkua.Android.Views;
public sealed record WhatsNewCard(MaterialIconKind Icon, string Title, string Text, string? ActionText = null, string? Target = null)
{
public bool HasAction => ActionText is not null && Target is not null;
}
public static class WhatsNewContent
{
public static readonly IReadOnlyDictionary<string, IReadOnlyList<WhatsNewCard>> Versions = new Dictionary<string, IReadOnlyList<WhatsNewCard>>(StringComparer.OrdinalIgnoreCase)
{
["2.4.0"] = new WhatsNewCard[]
{
new(MaterialIconKind.GestureTap,
"Floating icons over the game",
"Turn on Floating icons in the game's Options to get three round buttons: Chat at the bottom left, Guild and Loadouts at the top right. Hold one and slide to move it.",
"See how: Floating icons help", "help:Icons"),
new(MaterialIconKind.TshirtCrew,
"Loadouts: five outfits, one tap",
"Save your class, armor, helm, weapon, cape and potion in one of five slots, then put the whole set back on with Equip. Each character gets its own five.",
"See how: Loadouts help", "help:Loadouts"),
new(MaterialIconKind.FormatListBulleted,
"New rows in the game's Options",
"Switch MVS's phone-friendly Chat, Bag and Quests windows on or off, and make the Options rows bigger and easier to tap.",
"See how: Options help", "help:OptionRows"),
new(MaterialIconKind.ViewGrid,
"Easier Quick panel",
"Quick now has tabs for Fight, Show, Windows and Travel, with big picture tiles that are easy to hit with a thumb."),
new(MaterialIconKind.Crown,
"Thank you, supporters",
"Thank you, " + SupporterNames() + ". MVS keeps going because of their support. See everyone on the Support page."),
new(MaterialIconKind.PlaylistPlay,
"Script queue that looks after itself",
"Line up scripts to run one after another, even overnight. A script that fails or gets stuck is tried up to 3 times, then skipped, and the queue keeps going. Your queue is still there after MVS restarts.",
"Try it: open the Scheduler", "Scheduler"),
new(MaterialIconKind.FolderZip,
"Script packs",
"Drop a .zip of scripts into the Import folder on your phone (Android/data/com.arglax.movibeskua/files/Import) and reopen MVS. The scripts show up ready to load.",
"See how: Scripts help", "help:Scripts"),
new(MaterialIconKind.Memory,
"Army uses less memory",
"Clients you are not looking at now hold about half the graphics memory, so more accounts fit on one phone. A client is one running copy of the game with its own login.",
"Open Army", "Army"),
new(MaterialIconKind.SwordCross,
"Auto Hunt keeps going after a death",
"If you die, Auto Hunt waits for you to come back to life, then walks back to the monster."),
new(MaterialIconKind.EyeOff,
"Streamer Mode and butlers",
"You can type a hidden name like VibeLord 3 into Butler's Send to player. Butlers keep fighting beside you with Streamer Mode on."),
new(MaterialIconKind.Target,
"Sharper taunts on Champion Drakath",
"Ultra Pubs now taunts closer to each health mark."),
new(MaterialIconKind.HelpCircle,
"Help on every page",
"Tap the ? at the top of any MVS page for a step-by-step guide. The Guide in the Menu has been rewritten too.",
"Open the guide", "Guide"),
},
};
private static string SupporterNames()
{
var names = new List<string>();
foreach (Supporter s in Supporters.All)
names.Add(s.Name);
return names.Count <= 1 ? string.Join("", names) : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[^1];
}
public static IReadOnlyList<WhatsNewCard>? For(string version) =>
Versions.TryGetValue(Normalize(version), out IReadOnlyList<WhatsNewCard>? cards) ? cards : null;
public static string Normalize(string version)
{
string trimmed = version.Trim().TrimStart('v', 'V');
int space = trimmed.IndexOfAny(new[] { ' ', '-', '+' });
return space > 0 ? trimmed[..space] : trimmed;
}
}
