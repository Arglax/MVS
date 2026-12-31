using System;
using System.Collections.Generic;
using MoVibeSkua.Android.ViewModels;
namespace MoVibeSkua.Android.Views;
public sealed record HelpEntry(string Title, string Intro, IReadOnlyList<string> Steps, IReadOnlyList<string> Notes);
public static class HelpContent
{
public static readonly IReadOnlyDictionary<string, HelpEntry> Pages = new Dictionary<string, HelpEntry>(StringComparer.OrdinalIgnoreCase)
{
["Army"] = new(
"Army",
"Army lets you play several accounts at once on one phone. Each account runs in its own client, which is one running copy of the game with its own login.",
new[]
{
"Tap *Army* on the left side. If you only see the game's own buttons there, tap the MVS crest twice quickly to switch to the bot tools.",
"Tap *+ Add client*. A second game opens and asks you to log in.",
"Log in with another account. You are now looking at that new client.",
"To go back, open *Army* again and tap *Switch* on the client you want to see.",
"To close a client, tap the X on its card under *CLIENTS*.",
"To start all your saved accounts at once, tap *Login all accounts (background)*. They log in quietly while you keep playing.",
"To run one script on many accounts, tap *Run on all clients*. A script is a set of instructions that plays the game for you.",
},
new[]
{
"Only the client on screen shows the game. The others keep playing quietly.",
"Turn on *Animations off* under *ALL CLIENTS* to save battery on every client.",
"Each client uses memory. If your phone gets slow, close a client you do not need.",
}),
["RunOnAll"] = new(
"Run on all clients",
"Run on all clients starts the same script on several of your accounts at once. A script is a set of instructions that plays the game for you.",
new[]
{
"On the Army page, tap *Run on all clients*.",
"Tap a name under *Recent army scripts*, or tap *Search scripts...* to find one.",
"On this search page, type the script's name and tap *Use* on the one you want. You go back to Army.",
"Tick the accounts that should run it.",
"Tap *Start*. Each client starts the script a few seconds after the one before.",
"To end it everywhere, tap *Stop on all*. If some clients failed, tap *Retry failed*.",
},
new[]
{
"Butler following is turned off while the script runs on all clients.",
"Wait for a background login to finish before you start.",
}),
["Butler"] = new(
"Butler",
"Butler makes your other accounts follow your main one and fight beside it. A butler is an account that follows and fights beside your main one.",
new[]
{
"Open *Army* and tap *Butler*. The Butler list opens.",
"If it says Butler is disabled, tap *Settings*, turn on *Enable Butler* and come back.",
"Log in your other accounts with *+ Add client* on the Army page. Each one shows up in this list once it is logged in.",
"Tap *Summon* on an account to make it follow you. Tap *Summon all* to call every butler at once.",
"Tap *Follow* on an account if you want this account to follow that one instead.",
"To bring everyone to a friend, tap *Send to player*, type their name and tap *Send*.",
"Tap *Release* on an account, or *Release all*, to let butlers go. Tap *Stop following* to stop following someone.",
},
new[]
{
"Streamer Mode is the eye button on the right side. It hides your real name, guild, gold count and the game chat for videos and screenshots.",
"With Streamer Mode on, you can type a hidden name like VibeLord 3 into *Send to player*. Butlers keep fighting beside you.",
"*Settings* also has a log that shows what each butler is doing.",
}),
["Scheduler"] = new(
"Scheduler",
"The Scheduler runs several scripts one after another, for example while you sleep. A script is a set of instructions that plays the game for you.",
new[]
{
"Tap *Add scripts*. The Script Repo opens.",
"Tap *Queue* on each script you want. You can add the same script twice.",
"Come back here. Your scripts are listed in the order they will run.",
"Tap *Start queue*. The first script starts. When it ends, the next one starts.",
"Watch the label on each card. *Running (try 2/3)* means the first try failed and it is trying again. *Skipped: ...* means it gave up on that script, and the reason follows.",
"Tap *Stop queue* to end it.",
"To keep this list for another day, tap *Save*. Later, tap *Load* to bring it back.",
},
new[]
{
"A script that fails or gets stuck is tried up to 3 times, then skipped, and the queue keeps going.",
"If you stop a script yourself, the queue pauses. Tap *Start queue* to go on from there.",
"Your queue is still here after MVS restarts.",
}),
["ScriptRepo"] = new(
"Script Repo",
"The Script Repo is the library of scripts made by the community. A script is a set of instructions that plays the game for you. Find one here, download it and start it.",
new[]
{
"Tap *Repo* on the left.",
"The first time, tap *Download all* at the bottom so every script is on your phone. This can take a minute.",
"Type in the search box to find a script by its name.",
"Tap *Start* on a script to run it now.",
"Tap *Load* to only get it ready on the Scripts page, or *Queue* to add it to the Scheduler.",
"Now and then, tap *Update all* to get the newest version of your scripts.",
},
new[]
{
"The buttons on a script stay grey until it is downloaded.",
"Got a script from a friend? The dots button at the bottom has *Import script or .zip pack...*.",
}),
["Scripts"] = new(
"Scripts",
"The Scripts page holds the script you loaded, its settings and its log. A script is a set of instructions that plays the game for you.",
new[]
{
"Tap *Scripts* on the left.",
"Tap *Load Script* and pick a script file. Or tap *Search Scripts* to pick one from the Script Repo.",
"Tap *Edit Script Options* to change its settings, like how many of an item to farm.",
"Tap *Start Script* to run it. The button turns into *Stop Script*.",
"Tap *Pause Script* to hold the bot for a moment. Tap *Resume Script* to go on.",
"If MVS asks about an *Unofficial script*, that script is not an exact copy of one from the Script Repo. Say yes only if you wrote it or fully trust who gave it to you.",
},
new[]
{
"The *SCRIPT LOG* shows every step the bot took. If a script stops early, the reason is in the last lines.",
"Got a .zip of scripts? Put it in Android/data/com.arglax.movibeskua/files/Import on your phone and reopen MVS. The scripts show up ready to load.",
"The *Start* button on the side bar starts and stops the loaded script too.",
}),
["Auto"] = new(
"Auto Attack / Hunt",
"Auto fights for you without a script. Use Auto Attack to fight where you stand, or Auto Hunt to walk around the map looking for monsters.",
new[]
{
"Tap *Auto* on the right side.",
"Tap the class button and pick your class. You can sort the list by *Farming*, *Solo*, *Bossing* and more.",
"If your class has modes, pick one in the box next to it.",
"Tap *Auto Attack* to fight the monsters in your current cell. A cell is one screen of a map.",
"Or tap *Auto Hunt* to walk from cell to cell and find monsters. To chase one kind only, open *Monsters in this map* and tap it.",
"Tap *Stop Automation* to stop.",
"For ultra bosses, open *Ultra Pubs: Auto Taunt & Potions*. Pick a plan under *Auto-Taunt Preset*, tap *Drink Pre-Buffs*, then tap *Start Taunt & Potion Only*.",
},
new[]
{
"Auto Hunt keeps going after you die. It waits for you to come back to life, then walks back to the monster.",
"Ultra Pubs taunts close to each health mark, which helps on Champion Drakath.",
"Tap *Stop Taunt & Potion* to end the taunting.",
}),
["Graphics"] = new(
"Graphics & Performance",
"This page sets how good the game looks and how hard your phone works. Lower settings mean less heat and a longer battery.",
new[]
{
"Open the *Menu* and tap *Graphics & Performance*.",
"Tap a preset at the top: *Battery*, *Balanced*, *Quality* or *Ultra*. Everything below changes to match.",
"Turn on *Show game FPS* to see how smooth the game runs. FPS means pictures per second, and 30 or more is good.",
"If your phone gets hot, keep *Cool down when hot* and *Heat warnings* on.",
"If the game feels slow, tap *Boost* next to *Free RAM / Boost* to close other apps.",
"To make the game lighter, turn on *Hide other players* or *Lag killer*.",
},
new[]
{
"*Ultra* needs a strong phone.",
"Keep *Pause app activity if unused* off, so Android does not stop MVS while it plays in the background.",
}),
["Gamepad"] = new(
"Controller / Gamepad",
"Play with a game controller connected to your phone. You choose what each button does.",
new[]
{
"Connect your controller to the phone with Bluetooth or a cable.",
"Open the *Menu* and tap *Controller / Gamepad*.",
"Turn on *Enable controller support*.",
"Tap a preset: *Action RPG* or *Cursor + Skills*. Tap *Reset Defaults* to start over.",
"To change a button, tap its pill in the list, then press the controller button you want. Tap × to clear it.",
"If the cursor feels too fast or drifts, change *Virtual cursor speed* or *Stick deadzone*.",
},
new[]
{
"If your controller is not listed, tap *Refresh*.",
"Touch still works while a controller is connected.",
"If the page says controller input is paused, tap *Resume*.",
}),
["ScheduledLogin"] = new(
"Scheduled Login (Daily AC)",
"Scheduled Login wakes MVS once a day, logs in your account and defeats one easy monster, so your account can get the daily AC gift.",
new[]
{
"Save your account on the *Accounts* page first.",
"Open the *Menu* and tap *Scheduled Login (Daily AC)*.",
"Turn on *Enable daily Scheduled Login*.",
"Set the *Daily time*, then pick your *Account* and your *Server*.",
"Under *ANDROID READINESS*, tap each button it shows, like *Allow* or *Fix*, and follow your phone's screens.",
"Tap *Run Now* to test it. *Last result* tells you if it worked.",
},
new[]
{
"With *Wi-Fi only* on, it skips the day when your phone is on mobile data.",
"*Private room* is the battleontown room it joins. Leave it empty to use 69696.",
}),
["Loader"] = new(
"Loader",
"The Loader opens any shop or quest by its number, so you do not have to walk to it.",
new[]
{
"Tap *Loader* on the right side.",
"Pick *Shop* or *Quests* at the top.",
"Type the number, for example 2566. For several, put commas between them.",
"Tap *Load*. The shop or quest opens in the game.",
"To find a quest by name, search the quest list below, tick it, and tap *Load selected*.",
},
new[]
{
"Shop and quest numbers are on the AQW wiki, or in the Grabber.",
"Some quests only open if you meet their needs in the game.",
}),
["Grabber"] = new(
"Grabber",
"The Grabber shows lists from the game, like the shop you have open, your quests, your inventory and your bank.",
new[]
{
"Tap *Grabber* on the right side.",
"Open the thing you want in the game first, for example a shop.",
"Pick a list: *Shop Items*, *Shop IDs*, *Quests*, *Inventory* or *Bank Items*.",
"Tap *Grab*. The list fills with what the game has right now.",
"Type in *Search* to find one item. Tap it to see its *DETAILS*.",
"Use the buttons under the list, like *Buy* or *To Inventory*, on the item you picked.",
},
new[]
{
"Turn on *Multi-select* to pick several items at once.",
"The lists only show what the game has open. Tap *Grab* again after you open something new.",
}),
["Jump"] = new(
"Jump",
"Jump moves you to another cell of the map, or to a place you saved. A cell is one screen of a map.",
new[]
{
"Tap *Jump* on the right side.",
"At the top, pick a cell in *Select Cell...* and a side in *Select Pad...*, then tap *Jump*.",
"Tap *Current* to fill in the cell you are standing in.",
"To save where you are, tap *Save where I stand*.",
"To save a map by name, type it in *Map*, add a *Room* number if you like, and tap *Add*.",
"Tap *Jump* next to a saved spot to go there.",
"Tap *Edit* to move, rename or remove spots. Tap *Done* when you are finished.",
},
new[]
{
"Tap *Sort* to order your spots by name, map or date.",
}),
["Logs"] = new(
"Logs",
"Logs show what your script has been doing, line by line. Look here when a script stops and you want to know why.",
new[]
{
"Tap *Logs* on the left.",
"Scroll to the bottom to see the newest lines.",
"Tap *Copy* to copy the lines, for example to paste them in Discord when you ask for help.",
"Tap *Save* to keep them in a file, or *Clear* to start fresh.",
},
new[]
{
"When a script stops early, the reason is usually in the last few lines.",
}),
["Accounts"] = new(
"Accounts",
"Accounts keeps your AQW logins on this phone, so you can log in with one tap.",
new[]
{
"Tap *Accounts* on the left.",
"Tap *Add account*. Type your *Username* and *Password*, and pick a *Server*.",
"Tap *Save & log in*. Next time, just tap *Log in* on that account.",
"Turn on *Log back in after a disconnect*, so your script keeps going if the game drops you.",
"To log in all your saved accounts in extra clients, tap *Login All*. A client is one running copy of the game with its own login.",
"Tap *Log out* to leave the game, or *Remove from this phone* to delete a saved account.",
},
new[]
{
"Your passwords are saved on this phone only, locked by the phone's own security.",
"For the daily AC gift, tap *Configure* under *Daily Scheduled Login (AC Gifting)*.",
}),
["Icons"] = new(
"Floating icons",
"Three small round buttons over the game: Chat, Guild and Loadouts. They save you a trip through the game's menus.",
new[]
{
"Open the game's *Options*, then *Controls*.",
"Switch *Floating icons* on. It has the gold MVS tag.",
"Go into a map. The icons appear once you are playing.",
"Tap the speech bubble (bottom left) to open or close the chat.",
"Tap the shield (top right) to open your guild, or the shirt to open *Loadouts*.",
"To move an icon, hold it and slide your finger. MVS remembers the spot.",
},
new[]
{
"The icons hide while an MVS panel is open, on the login screen and in Headless mode.",
}),
["Loadouts"] = new(
"Loadouts",
"Loadouts keeps five full outfits for each character: class, armor, helm, weapon, cape and potion. One tap puts a whole outfit back on.",
new[]
{
"Put on the gear you want to keep. A class is needed.",
"Tap the shirt icon over the game, or open *Quick*, then *Windows*, then *Loadouts*.",
"Tap *Save current gear* on a slot.",
"Or tap a line in a slot, like *Helm*, and pick the item from your inventory. *None* leaves that piece out.",
"Tap *Rename* to give the slot a name, type it, then tap *OK*.",
"Later, tap *Equip* to wear that outfit again.",
"To empty a slot, tap *Clear* twice.",
},
new[]
{
"If a piece is not in your bag, MVS says which one and puts on the rest.",
"Stop a running script before you equip. Scripts change gear by themselves.",
"Tap *?* at the top of the Loadouts window for the same steps there.",
"The bigger *Loadouts Manager* in the Menu still works as before.",
}),
["OptionRows"] = new(
"New rows in the game's Options",
"MVS added a few rows to the game's own Options window. Each one has the gold MVS tag.",
new[]
{
"Open the game's *Options*, then *Controls*.",
"*Chat*, *Bag* and *Quests* turn MVS's phone-friendly look for that window on or off.",
"*Bigger option rows* makes the rows in Options taller and easier to tap.",
"*Floating icons* shows the Chat, Guild and Loadouts buttons over the game.",
},
new[]
{
"Turning off *MVS UI* turns all of these off too.",
}),
};
private static readonly IReadOnlyDictionary<string, string> ByPageKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
["Army"] = "Army",
["Scheduler"] = "Scheduler",
["Script Repo"] = "ScriptRepo",
["Scripts"] = "Scripts",
["Script Loader"] = "Scripts",
["Auto"] = "Auto",
["Graphics"] = "Graphics",
["Gamepad"] = "Gamepad",
["ScheduledLogin"] = "ScheduledLogin",
["Loader"] = "Loader",
["Grabber"] = "Grabber",
["Jump"] = "Jump",
["Logs"] = "Logs",
["Login"] = "Accounts",
};
public static string? KeyFor(ShellPage? page)
{
if (page is null)
return null;
if (page.Key.StartsWith("plugin:Butler", StringComparison.OrdinalIgnoreCase))
return "Butler";
if (page.Title.StartsWith("Pick a script for Run on all", StringComparison.OrdinalIgnoreCase))
return "RunOnAll";
if (ByPageKey.TryGetValue(page.Key, out string? key))
return key;
return page.Content switch
{
Skua.Shared.Avalonia.ViewModels.ScriptSchedulerViewModel => "Scheduler",
Skua.App.Avalonia.ViewModels.ScriptLoaderViewModel => "Scripts",
Skua.Shared.Avalonia.ViewModels.ScriptRepo.ScriptRepoViewModel => "ScriptRepo",
Skua.App.Avalonia.ViewModels.AutoViewModel => "Auto",
ArmyViewModel => "Army",
_ => null,
};
}
public static HelpEntry? For(ShellPage? page) =>
KeyFor(page) is { } key && Pages.TryGetValue(key, out HelpEntry? entry) ? entry : null;
}
