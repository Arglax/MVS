using System.Collections.Generic;
using MoVibeSkua.Android.ViewModels;
namespace MoVibeSkua.Android.Views;
public static class GuideContent
{
private static readonly (string Title, string Text) PrivateRoom =
("Private room", "A copy of a map with its own number, like battleon-1234. Only players who type the same number end up with you.");
private static readonly (string Title, string Text) Script =
("Script", "A ready-made bot: a list of things for your character to do, like farming an item or finishing quests. You do not need to read or write it. You only start it.");
private static readonly Dictionary<string, (string Title, string Text)> GameTips = new()
{
["tag"] = ("The gold MVS tag", "Options that MVS added carry a small gold tag that says MVS. Anything without the tag is the game's own option."),
["mobile"] = ("Mobile Controls", "The game's own touch controls: a joystick on the left and skill buttons on the right. You find it in the game's Options, under Controls."),
["stars"] = ("Star rating", "0 to 5 stars per class, gathered from community guides for farming, solo play, bosses and PvP. Where no guide rates a class, the stars are an estimate. Use them as a starting point, not a rule."),
["stacks"] = ("Stacks", "Some auras build up. Each use adds one stack, and more stacks make the effect stronger. 3/5 means 3 stacks out of a maximum of 5."),
["decay"] = ("Decay", "A debuff that blocks healing. While it is on you, heals and potions do nothing."),
["taunt"] = ("Taunt and enrage", "A taunt makes the monster attack one player. Enrage powers the monster up, so it hits harder."),
["log"] = ("Travel log", "A list of the maps you visited, newest first. It is kept on this phone only. Tap a map to go back there, or × to remove it."),
["room"] = PrivateRoom,
["auto"] = ("Auto smooth", "MVS watches how smoothly the game runs. When it stays below 30 FPS for a few seconds, graphics go down one step at a time. When there is room again, they go back to your settings."),
["fps"] = ("FPS", "Frames per second: how many pictures the game draws each second. The game is made for 30. Below 20 it feels choppy."),
["headless"] = ("Headless mode", "The screen goes black and nothing is drawn, but the game and any running bot keep going, and you stay logged in. It saves battery and keeps the phone cool. Tap anywhere to bring the picture back."),
["bottools"] = ("Bot tools", "MVS's other set of side buttons: Accounts, Scripts, Repo, Auto and more. They let MVS play the game for you. The bot tools guide explains each one."),
["script"] = Script,
["stats"] = ("Anonymous usage numbers", "Things like phone model, frame rate, how warm the phone got and which buttons get used. They help MVS's maker see what works. Never your name, login, character, scripts, maps or chat."),
["report"] = ("Crash report", "The error, where it happened, your phone's specs and country, MVS's settings and its recent log. Account and character names, passwords and e-mail addresses are NEVER sent to Arglax. It is sent only when you press OK on the notice."),
["sidebar"] = ("Sidebar", "The two columns of buttons at the left and right edges of the screen. They hold the game's own buttons, or the bot tools, one set at a time."),
["renderer"] = ("Graphics renderer", "The way the game's pictures are drawn. Auto is right for most phones. If the screen stays black or glitchy, try WebGL compatibility, then Canvas.")
};
private static readonly Dictionary<string, (string Title, string Text)> BotTips = new()
{
["script"] = Script,
["cell"] = ("Cell", "One screen of a map. Maps are made of several cells, and you walk from one to the next."),
["room"] = PrivateRoom,
["id"] = ("ID", "The number the game uses for a quest, a shop or an item. Every quest, shop and item has one."),
["client"] = ("Client", "One running copy of the game with its own login. Each client plays one account."),
["enh"] = ("Enhancement", "An upgrade on a class, weapon, helm or cape that adds stats. Which one is best depends on what you do: farming, bosses or ultra bosses."),
["queue"] = ("Queue", "A list of scripts that run one after another. When one ends, the next one starts by itself."),
["try"] = ("Try", "One attempt to run a script. If it fails or gets stuck, the Scheduler tries again, up to 3 tries in all, then skips it and moves on."),
["unofficial"] = ("Unofficial script", "A script that is not an exact copy of one from the Repo. It may have been edited, or sent to you by someone. A script can do anything the app can, so MVS asks before it runs one."),
["pack"] = ("Script pack", "A .zip file that holds many scripts together, such as a set of ultra boss scripts. You do not open it yourself. MVS unpacks it for you."),
["hpband"] = ("HP band", "A step on the boss's health bar, like every 10 percent. A taunt goes out when the boss is about to reach the next band."),
["enrage"] = ("Scroll of Enrage", "An item that taunts the boss so it attacks you. Ultra Pubs keeps it in slot 5, the potion slot."),
["butler"] = ("Butler", "A helper that makes your other accounts follow one account around and fight next to it."),
["leader"] = ("Leader", "The account the others follow."),
["alias"] = ("Alias", "A stand-in name. With Streamer Mode on, your accounts show as VibeLord 1, VibeLord 2 and so on."),
["mapid"] = ("MapID", "A number the game gives to each monster standing in the map. Typing one tells Auto which monster to fight."),
["botonly"] = ("Bot only", "The game is hidden and nothing is drawn, to save power and heat. The bot keeps running. Tap Show game to bring the picture back.")
};
private static readonly Dictionary<string, (string Title, string Text)> PageTips = new()
{
["ram"] = ("RAM", "Phones report a little less memory than the box says, so MVS rounds up to the nearest size sold, such as 4, 6 or 8 GB."),
["chip"] = ("Processor", "MVS needs a 64-bit ARM processor, which almost every phone from the last several years has. The number of cores and the top speed in GHz are shown for your information."),
["webview"] = ("Android System WebView", "The Android part that shows the game. Update it in the Play Store if the game looks wrong."),
["pct"] = ("Percent of recommended", "How close this phone is to what MVS recommends. 100% is exactly right; more is spare room."),
["steady"] = ("Steady frame rate", "Smooth movement without stutter, at the Target FPS you pick."),
["locked"] = ("Locked enhancement", "When the best enhancement for a piece is still locked for you, MVS names it and uses the best one you have unlocked. A Forge enhancement the piece already has is kept."),
["best"] = ("Where \"best\" comes from", "From the script team's SmartEnhance list, the same list their scripts use. For Ultra bosses, from the r/AQW Simplified Bosses Guide."),
["team"] = ("Script team", "The people who write the scripts: the Skua, VibeSkua and Tato team (AUQW). They are not part of MVS, so script problems go to their Discord.")
};
public static readonly IReadOnlyDictionary<string, (string Title, string Text)> Tips = Merge(GameTips, BotTips, PageTips);
private static Dictionary<string, (string Title, string Text)> Merge(params Dictionary<string, (string Title, string Text)>[] sets)
{
Dictionary<string, (string Title, string Text)> all = new();
foreach (Dictionary<string, (string Title, string Text)> set in sets)
{
foreach (KeyValuePair<string, (string Title, string Text)> tip in set)
all[tip.Key] = tip.Value;
}
return all;
}
public static GuideDoc Game(GuideViewModel vm) => new GuideDoc("MVS Guide")
.Section("Start here", "Start here")
.P("MVS is AdventureQuest Worlds made for a phone. It has big buttons, a controller mode and bot tools that can play for you. This guide has two parts: this one for playing, and a second one for the bot tools.")
.Steps(
"Look at the screen edges. The two columns of buttons are the [sidebar|Sidebar].",
"Tap the round *MVS crest* once. You see *Support MVS*, with help and settings.",
"Tap the crest twice, quickly. The Sidebar swaps to the [bottools|bot tools]. Do it again to come back.",
"Tap *Guide*, just above the crest, any time you want to read this again.")
.Note("Use the buttons on the list at the top of this page to jump to any part.")
.Section("The Sidebar", "The Sidebar")
.P("These are the game's own menus, made big enough to tap. You never have to hunt for the tiny game buttons.")
.Bullets(
"*Left side*: *Quests*, *Temp Inv*, *Map*, *Lore*, *Menu*, *House* and *Settings*. Each one opens the same window as in the game.",
"*Right side*: *Bag*, *Drops*, *Bank*, *Rest*, *Char* and *Quick*, then *Guide* just above the crest.",
"*Drops* holds the loot waiting for you, and shows a red number when something dropped.",
"*Quick* opens shortcuts and travel.",
"*MVS crest* in the corner opens Support, and swaps the Sidebar to the bot tools.")
.Note("The game's *Menu* button on the left is not the MVS menu. The MVS menu is the *Menu* button you see when the bot tools are showing.")
.Section("MVS crest", "The MVS crest")
.P("The round MVS badge in the corner.")
.Bullets(
"*One tap* opens *Support MVS*: help, crash report choices and credits.",
"*Two quick taps* swap the Sidebar to the [bottools|bot tools]. Two quick taps again bring the game's buttons back.")
.Note("With *Sidebar* switched off, the first tap shows the side buttons, the next opens Support, and one more hides them again.")
.Section("Support MVS", "Support MVS page")
.P("The page the crest opens. It is the home for settings and help.")
.Bullets(
"*Use Arglax's settings* at the very top turns on the whole recommended MVS look in one tap. *Back to stock game UI* turns it all off. Both are also first in the menu. Tapped before you log in, they apply when the game loads.",
"*Buy me a coffee* and *InstaPay / MariBank QR* at the top are how to support the developer. Also in the menu under Help: *Support the developer*.",
"Supported already? Fill in *Claim your supporter goodies*: your Discord name, how you paid, and the reference number or a screenshot. MVS reads the number off the screenshot for you.",
"*Headless mode*, *Graphics*, *Controller / Gamepad* and *Scheduled Login* open those pages in one tap.",
"*Check my phone* tells you if this phone will run MVS well.",
"*AutoFix Problems* and *Report a problem* are for when something breaks. See Black screen, crash or stuck.",
"*MVS Discord* and *Script team Discord* are where you ask other players for help.",
"*Exit MVS* closes the app completely.")
.Section("Switches", "Turning MVS's changes on and off")
.P("Open the game's *Options*, then *Controls*. Every row with a [tag|gold MVS tag] is one of ours. Tap a row to switch it, or tap *(?)* to see what it does.")
.Bullets("*MVS UI* is the main switch: turn it off and you get the game exactly as it normally looks.")
.Note("*Bigger UI* and *Long Dash* need a restart to take effect.")
.Section("Auto-Turn In", "Auto-Turn In: quests hand themselves in")
.P("MVS turns in a quest the moment you finish it, as many times as your items allow in one go.")
.Steps(
"Open the game's *Options*, then *Controls*.",
"Switch *Auto-Turn In* {g|On}. It carries the [tag|gold MVS tag] and is off until you turn it on.",
"Play as usual. Finished quests are turned in for you.")
.P("When a quest lets you choose a reward, MVS asks once and remembers your answer for that quest:")
.Bullets(
"Tick one reward and tap *Always this one* to get it every time.",
"Tick several and tap *Only these*: you get one each time, the ones you do not own yet first.",
"*Get them all* takes every reward in turn, one each time.",
"*Not now* asks again later. *Skip this quest* leaves that quest to you.")
.Note("Nothing is turned in while a script runs. Scripts turn in their own quests.")
.Section("Touch (MFUI)", "Playing with touch (MFUI)")
.P("MFUI is the touch layout: a joystick to walk and skill buttons you can reach with your thumbs.")
.Steps(
"Open the game's *Options*, then *Controls*.",
"Set AQW's [mobile|Mobile Controls] option to {g|On}.",
"Set MVS's *Mobile Layout* to {g|On} to put the skill buttons around the attack button.")
.Bullets(
"*Dynamic Joystick* lets you put your thumb anywhere on the left side to walk.",
"*Long Dash* makes the dash go three times as far.",
"*Swipe Scrolling* lets you swipe through lists, shops, quests and the chat.")
.Section("Bag", "Bag")
.P("Taller rows that are easier to tap.")
.Bullets(
"Classes show their *rank* and a [stars|star rating].",
"Gear shows its *enhancement* and *boosts*.")
.P("To sort your gear:")
.Steps(
"Open the *Bag*.",
"Tap *Sort* next to the title.",
"Pick a damage type or a boost.")
.P("To put your best classes first:")
.Steps(
"Open the *Bag* on your classes.",
"Tap the *MVS:* chip next to the title.",
"Pick Farming, Solo, Bossing, Ultra or PvP.")
.Section("Bank", "Bank")
.P("Open your bank from anywhere, without walking to a bank NPC.")
.Steps(
"Tap *Bank* on the right side. The game's bank window opens.",
"Or tap the MVS menu button (bot tools showing), then *Open Bank*.")
.Note("The game must be loaded and you must be logged in, or nothing opens.")
.Section("Auras", "Auras (buffs and debuffs)")
.P("Two small windows: *yours* on the left, your *target's* at the top right. Each line shows the aura's icon, its name, its [stacks|stacks], the time left and who applied it.")
.Bullets(
"{r|Red} blocks healing, like [decay|Decay].",
"{o|Orange} is a [taunt|taunt or enrage].",
"{b|Blue glow} means it is at its maximum.")
.P("Tap a line to see more. Drag a window by its title to move it.")
.Bullets(
"*–* shrinks the window, *×* hides it.",
"*⇆* joins the two windows, or splits them again.",
"*A* changes the text size, *⚙* has pins and filters.")
.Note("To bring back a hidden window, tap a portrait, then *Show Auras*.")
.Section("Quick", "Quick: shortcuts and travel")
.P("One panel for the things you do all the time, and a fast way to go to any map.")
.Steps(
"Tap *Quick* on the right side.",
"Pick a tab at the top: *Fight*, *Show*, *Windows* or *Travel*.",
"Tap a big tile. A small letter in its corner is the same shortcut on a keyboard.")
.Bullets(
"*Fight*: target a monster, untarget, rest, jump, decline all drops.",
"*Show*: see who is in the room, show HP bars, hide other players, monsters or the interface.",
"*Windows*: chat, friends, character, outfits, quests, options and *Loadouts*.",
"*Travel*: go to a map without typing /join. Pick a place, tap one in your [log|travel log], or type in the box.")
.P("To use the map search:")
.Steps(
"On *Travel*, tap the box and start typing a map name, like battleon.",
"Tap a name from the suggestions. MVS knows over 1,300 maps.",
"Add a number for a [room|private room], like battleon-1234, to land in your own copy.")
.Note("The game makes you wait 5 seconds between maps.")
.Section("Floating icons", "Floating icons: Chat, Guild and Loadouts")
.P("Three small round buttons over the game, so you do not have to dig through menus.")
.Steps(
"Open the game's *Options*, then *Controls*.",
"Switch *Floating icons* {g|On}. It carries the [tag|gold MVS tag].",
"Go into a map. The icons show up once you are playing.")
.Bullets(
"The speech bubble at the bottom left opens or closes the *chat*.",
"The shield at the top right opens your *guild*.",
"The shirt at the top right opens *Loadouts*. See the next section.",
"Hold an icon and slide your finger to move it. MVS remembers where you left it.")
.Note("The icons hide while an MVS panel is open, on the login screen and in Headless mode.")
.Section("Loadouts", "Loadouts: change your whole outfit in one tap")
.P("Five slots, each holding a full set: class, armor, helm, weapon, cape and potion.")
.Steps(
"Put on the gear you want to keep, including a class.",
"Tap the shirt icon, or *Quick*, then *Windows*, then *Loadouts*.",
"Tap *Save current gear* on an empty slot.",
"Later, tap *Equip* on that slot to put the whole set back on.")
.P("To pick single items by hand:")
.Steps(
"Tap a line in a slot, like *Helm*.",
"A list of the helms in your inventory opens. Type in the box to search.",
"Tap one to put it in the slot, or *None* to leave that piece out. A class cannot be left out.")
.Bullets(
"Tap *?* at the top of the Loadouts window for a short guide.",
"*Rename* gives a slot a name, like Farming or Boss. Type it and tap *OK*.",
"*Clear* empties a slot. Tap it twice, so one stray tap does not lose a set.",
"If a piece is not in your bag, MVS tells you which one and equips the rest.")
.Note("A slot needs a class. Each character on this phone has its own five slots. Stop a running script before you equip.")
.Section("Option rows", "New rows in the game's Options")
.P("Open the game's *Options*, then *Controls*. These rows carry the [tag|gold MVS tag]:")
.Bullets(
"*Chat*, *Bag* and *Quests* switch MVS's phone-friendly look for that game window on or off.",
"*Bigger option rows* makes the rows in the Options window taller, so they are easier to tap.",
"*Floating icons* shows the Chat, Guild and Loadouts buttons over the game.")
.Note("Turning off *MVS UI* turns all of these off too.")
.Section("Drops", "Drops")
.P("Loot waits in the Drops panel instead of popping up in the middle of a fight.")
.Steps(
"Tap *Drops* on the right side.",
"Tap *Accept* or *Decline* on each item.")
.Section("Controller", "Controller and gamepad")
.P("Play AQW with a Bluetooth or USB controller: Xbox, PlayStation, Switch or a generic one. Phones with built-in game controls, like the Retroid Pocket, work without any setup.")
.Steps(
"Connect the controller to the phone. MVS shows *Controller connected*.",
"Tap the *MVS crest*, then *Controller / Gamepad*. You can also tap the MVS menu button, then *Controller / Gamepad*.",
"Pick a ready-made layout under *PRESETS*.",
"To change one button, find its row, tap it, then press the new button on the controller. Tap × to clear it.")
.Bullets(
"*Move and aim*: the left stick walks, the right stick moves a mouse cursor, and pressing the right stick clicks.",
"*Default layout*: A is Auto Attack, X, Y, B and RB are skills 1 to 4, RT is the potion in slot 5, LB picks the next target, LT is the dash. The D-pad opens Quests, Bag and Drops.",
"*ArglaxDefault layout*: the four face buttons are skills 1 to 4, R1 attacks the nearest monster, R2 is the potion, a click of the left stick dashes. A click of the right stick targets the nearest monster and the next click attacks it; push that stick left or right to pick another monster.",
"*In a game window* like the Bag the D-pad moves a ring, the bottom button selects, the right one goes back, L1 and R1 change the category, the left button equips and the top one unequips or hides. Close the window to get your skills back.",
"*Share a layout*: under *SHARE THIS MAPPING* type a name, then tap *Copy code*, *Share* or *Save file*. To use someone else's, tap *Paste code* or *Open file*.",
"*Stick deadzone*, *Trigger threshold* and *Virtual cursor speed* fine-tune how it feels.",
"The *MVS BOT and ARMY* group lets you start scripts and switch clients from the controller.")
.Note("Your layout is saved by itself and shared by all your Army clients.")
.Section("Performance", "Graphics and performance")
.P("Use this page when the game is choppy, the phone gets hot or the battery drains fast.")
.Steps(
"Tap the *MVS crest* twice to show the bot tools.",
"Tap *Menu*, then *Graphics & Performance*. You can also tap the crest once, then *Graphics*.",
"Tap *Battery* for a cool phone, *Balanced* for most phones, *Quality* for looks, or *Ultra* on a strong phone.")
.P("Other switches on that page:")
.Bullets(
"*Target FPS* sets the frame rate you want: 30, 45, 60 or 90 where your screen allows it. Higher looks smoother and uses more battery.",
"*Show game FPS* shows how smoothly the game runs. An [fps|FPS] of 30 or more is good.",
"[auto|Auto smooth] lowers the graphics only while the game struggles.",
"*Hide other players*, *Optimize other players* and *Disable skill effects* make a crowded map lighter.",
"*Lag killer* hides the whole world. Bots keep playing.",
"*Performance Guard* and *Cool down when hot* lower the frame rate when the phone warms up.",
"*Free RAM / Boost* closes background apps to give MVS more memory. *Auto boost on return* does it each time you come back.",
"*Allow portrait rotation* lets you turn the phone upright without loading the game again.",
"*Game SWF and WebView cache* keeps game files so the game loads faster and uses less data.")
.Note("*Pause app activity if unused* is an Android setting. Keep it off for MVS, or Android can freeze your bot and Scheduled Login when MVS is in the background. The button *Open Settings* takes you there.")
.Section("Headless", "Headless mode")
.P("Turns the picture off to save battery and keep the phone cool, while the game and your bot keep running.")
.Steps(
"Tap the *MVS crest* once, then *Headless mode*. Or tap the MVS menu button, then *Headless mode (tap to wake)*.",
"The screen goes black. You stay logged in.",
"Tap anywhere to bring the picture back.")
.Note("See [headless|Headless mode] for the short version.")
.Section("Game options", "Game options and renderer")
.P("The game's own Advanced Options, as big tiles, plus the choice of how the game is drawn.")
.Steps(
"Tap the MVS menu button, then *Game options*.",
"Tap a tile to switch it. Hold a tile to read what it does.",
"Under *Performance*, tap *Graphics renderer* to step through Auto, WebGL compatibility and Canvas.")
.Note("A new [renderer|graphics renderer] takes effect after the game view reloads. If the screen stays black, try WebGL compatibility first.")
.Section("Problems", "Black screen, crash or stuck")
.P("Let MVS try the usual fixes first:")
.Steps(
"Tap the *MVS crest* once to open *Support MVS*.",
"Tap *AutoFix Problems*, then *Yes*.",
"Wait for the game to load again, then log in.")
.Bullets(
"AutoFix checks your connection, stops a running script, clears the game cache and loads the game again.",
"It tells you what it found, like no internet or an old Android System WebView.",
"Your accounts, scripts and settings stay.")
.P("Still broken? Tell us:")
.Steps(
"On *Support MVS*, type what went wrong in the box.",
"Tap *Report a problem*, then *Yes* to send it.")
.Note("The report carries your words, MVS's own log and your phone's specs. Never your name, login or chat.")
.Section("Back button", "Back and Exit")
.Bullets(
"Something is open: *Back* closes it. The keyboard, a menu or a page goes first.",
"Nothing is open: *Back* asks *Exit MVS?*. *Exit* closes MVS completely and stops a running script.",
"To keep a bot running, leave with the *Home* button instead. You stay connected.",
"*Exit MVS* is also on *Support MVS*.")
.Section("Bots", "Let MVS play for you")
.P("MVS can run ready-made bots, called [script|scripts], that farm, quest and fight for you. It can also run many accounts at once.")
.Buttons(true, ("Open the bot tools guide", vm.OpenBotGuideCommand))
.Section("Privacy", "Privacy")
.P("MVS sends [stats|anonymous usage numbers]. Never your name, login or chat.")
.P("If MVS crashes, it tells you what happened and sends a [report|crash report] when you press OK. To turn reports off:")
.Steps(
"Tap the *MVS crest* once.",
"Switch off *Send crash reports*.")
.Note("With that off, MVS sends only bare minimum info: the error and where it happened, nothing about your phone.")
.Buttons(false, ("Bot tools", vm.SwitchRailsCommand), ("Support MVS", vm.OpenSupportCommand));
public static GuideDoc Bot(BotGuideViewModel vm) => new GuideDoc("Bot Tools")
.Section("First bot", "Your first bot")
.P("A [script|script] is a ready-made bot. You only pick one and start it.")
.Steps(
"Tap the *MVS crest* twice to show the bot tools.",
"Log in to your character first. See Accounts and login below if you have not.",
"Tap *Repo*, then *Download all*. Wait until the bar at the bottom finishes.",
"Find a script and tap its {g|Start}.",
"Tap {r|Stop} at the bottom left to end it.")
.Note("While a bot runs, a small window over the game shows what it is doing.")
.Section("Bot tools", "Showing the bot tools")
.Steps(
"Tap the *MVS crest* twice, quickly. The Sidebar now shows the bot tools.",
"Tap twice again to get the game's buttons back.")
.Note("Going back to the game's buttons closes any open bot page.")
.Section("Side buttons", "The side buttons")
.P("With the bot tools showing, each side button opens one page. Tap the same button again to close the page.")
.Bullets(
"*Left side, top to bottom*: *Menu*, *Accounts*, *Scripts*, *Repo*, *Logs*, *Army*, then *Start* at the bottom. *Start* turns into *Stop* while a script runs.",
"*Right side, top to bottom*: *Auto*, *Jump*, *Loader*, *Grabber*, *Options* and *Streamer*.",
"*Menu* opens the MVS menu. See the next section.",
"*Logs* shows what MVS has been doing, line by line. Useful when you report a problem.")
.Section("Menu", "The MVS menu")
.P("The list of everything that has no side button of its own.")
.Steps(
"Show the bot tools.",
"Tap *Menu* at the top left.",
"Tap an entry. Tap *Menu* again to close the list.")
.Bullets(
"*Scripts*: *Script Loader* and *Scheduler*, the queue of scripts.",
"*Fight*: *Skills*, *Stats* and *Runtime*.",
"*Items*: *Loadouts Manager*, *Quick loadouts (5 slots)*, *Loader*, *Grabber*, *Current Drops*, *Junk Items* and *Fast Travel*.",
"*Accounts and Army*: *Scheduled Login (Daily AC)*.",
"*Game*: *Game options*, *Quick actions & travel*, *Open Bank*, *Headless mode (tap to wake)*, *Controller / Gamepad* and *Graphics & Performance*.",
"*Help*: *Bot tools guide*, *What's new*, *Logs* and *Notification Center*.",
"*More*: *Application*, *CoreBots* (your classes and gear for scripts), *Application Themes* and *Calendar*.",
"*Plugins*: *Manage Plugins* and add-ons such as Butler.",
"*Exit MVS* closes the app.")
.Note("Most scripts change classes by themselves. Set your classes once under *More*, then *CoreBots*.")
.Section("Accounts", "Accounts and login")
.P("Save a login once, then log in with one tap. You need this for the Army and for Scheduled Login.")
.Steps(
"Tap *Accounts*, then *Add account*.",
"Type the username and password. Tap the eye to check what you typed.",
"Pick a server.",
"Tap *Save & log in*. Or tap *Save* to keep it for later.")
.Bullets(
"*Log in* on a saved account logs in with it. *Log out* logs you out.",
"*Log back in after a disconnect* makes MVS log you in again and keep your script running.",
"To remove an account, open it and tap *Remove from this phone*.",
"*Login All* and *Login Selected* open several accounts at once. See the Army section.")
.Note("Saved accounts stay on this phone only, encrypted.")
.Section("Scheduled Login", "Scheduled Login (Daily AC)")
.P("MVS opens by itself once a day, logs in, joins a private room and does the small daily task for AC gifting. Handy for daily login rewards.")
.Steps(
"Tap *Menu*, then *Scheduled Login (Daily AC)*. You can also tap *Configure* at the bottom of *Accounts*.",
"Switch on *Enable daily Scheduled Login*.",
"Pick the *Daily time*, the *Account* and the *Server*. Save the account on *Accounts* first.",
"Tap *Run Now* once to test it. *Cancel* stops the test.")
.Bullets(
"*Wi-Fi only* and *Min battery* skip a day when the phone is not ready.",
"*Private room* is the room number it joins. Leave it empty for the default.",
"*Next run*, *Last run* and *Last result* tell you what happened.",
"*Android readiness* lists what Android still blocks, with a button to fix each one.")
.Note("Android pauses apps you rarely open. Keep *Pause app activity if unused* off for MVS, or the schedule stops.")
.Section("Scripts", "Scripts page")
.P("The page for the script you loaded: its settings, its buttons and its log.")
.Steps(
"Tap *Scripts* on the left.",
"Tap *Load Script* and pick a script file you already have. It also takes a .zip, or several files at once.",
"Tap *Edit Script Options* to change its settings, like how many of an item to farm.",
"Tap *Start Script*, or {g|Start} at the bottom left, to run it. It becomes {r|Stop}.")
.Bullets(
"*Pause Script* holds the bot. It becomes *Resume Script*.",
"*Search Scripts* opens the Repo.",
"The *SCRIPT LOG* lists every step the bot took. If a script stops early, the reason is in the last lines. You can copy it, save it to a file or clear it.",
"*Report issues to Arglax* at the bottom opens the MVS issue page.")
.Section("Unofficial script", "The Unofficial script question")
.P("MVS asks this when you start a script that is not an exact copy of one from the Repo.")
.Bullets(
"It lists the files it does not recognize, and what they reach for, like your saved logins or the internet.",
"A script can do anything the app can. A bad one could read your saved logins and send them away.",
"Say yes only if you wrote the script or fully trust who gave it to you. Say no and nothing starts.")
.Note("MVS remembers your answer for that exact file. If the file changes, it asks again. [unofficial|Read more].")
.Section("Repo", "Repo")
.P("The library of scripts made by the community. Download them here, then start them.")
.Steps(
"Tap *Repo* on the left.",
"Tap *Download all* once, so every script is on your phone.",
"Type in the search box to find a script by name, path or tag.",
"Tap {g|Start} on the script to run it now.")
.Bullets(
"*Start* runs a script now. *Load* only gets it ready in *Scripts*.",
"*Queue* adds it to the Scheduler list. See the next section.",
"*Download all* gets every script you do not have. *Update all* gets the newest version of the ones you have.",
"The count line shows how many scripts there are, how many are on your phone, how many are pinned and how many have updates.",
"The dots button on a script has *Pin*, *Download* and *Delete*.",
"The dots button at the bottom has *Import script or .zip pack...* and *Import scripts folder...*.")
.Note("The buttons grey out until a script is downloaded.")
.Section("Scheduler", "Scheduler: run scripts in a row")
.P("Use it to run several [queue|scripts one after another], like farming one item, then another, while you sleep.")
.Steps(
"Tap *Menu*, then *Scripts*, then *Scheduler*.",
"Tap *Add scripts*. The Repo opens. Tap *Queue* on each script you want. You can add the same one twice.",
"Go back to the Scheduler. The list shows each script in order.",
"Tap *Start queue*. The first script starts. When it ends, the next one starts.",
"Tap *Stop queue* to end it.")
.P("What the Status column tells you:")
.Bullets(
"*Queued*: waiting its turn.",
"*Running*: working on it now. *Running (try 2/3)* means the first try failed and this is the second.",
"*Completed*: it finished.",
"*Skipped: ...*: it failed 3 times, or got stuck, so the queue gave up on it and moved on. The reason follows the colon.",
"*Paused: stopped by user*: you stopped the script yourself, so the queue waits on that script.")
.P("How it behaves:")
.Bullets(
"A script that fails or gets stuck is run again, up to 3 [try|tries]. Then it is skipped.",
"If you stop a script yourself, the queue pauses on it. Tap *Start queue* and it continues from there.",
"The queue is kept when you close MVS. Open it again and tap *Start queue* to continue from where it stopped.",
"If you get disconnected, the queue waits for your account to come back.",
"While the queue runs, you cannot add, move or remove scripts.")
.P("Each row has a dots button with *Move up*, *Move down*, *Script options* and *Remove*. Double tap a name to rename it.")
.P("To keep a list for later:")
.Steps(
"Tap *Save* and name your playlist.",
"Another time, tap *Load* and pick it.")
.Section("Script packs", "Script packs (.zip)")
.P("A [pack|script pack] is a .zip with many scripts, like a set of ultra boss scripts. MVS unpacks it for you.")
.Steps(
"Copy the .zip into this phone folder: Android/data/com.arglax.movibeskua/files/Import",
"Close MVS completely, then open it again.",
"MVS unpacks the scripts into its Scripts folder. The .zip moves to a folder named Done inside Import.",
"Open *Repo* or *Scripts* and start the new scripts.")
.Note("You can also tap *Load Script* on the Scripts page and pick a .zip there.")
.Section("Auto", "Auto: fight without a script")
.P("Use it when you just want to kill the monsters in front of you, with no script.")
.Steps(
"Walk to the monsters you want.",
"Tap *Auto* on the right.",
"Check the class box. It shows the class you have on. Tap it to pick another, or search by name.",
"Pick a mode in the box next to it.",
"Tap *Auto Attack* or *Auto Hunt*.",
"Tap *Stop Automation* to end it.")
.Bullets(
"*Auto Attack* fights in the [cell|cell] you are in.",
"*Auto Hunt* moves between cells to find monsters. It is best when the monsters are spread out.",
"The sort buttons *A-Z*, *Farming*, *Solo*, *Bossing*, *Ultra* and *PvP* put the best classes for that job first.",
"The mode is how the class fights: *Base* is the normal order, *Atk* hits hard, *Def* survives, *Farm* saves mana against many monsters, *Solo* heals and shields, *Supp* helps a team, *Dodge* avoids heavy hits, *Ultra* is for ultra bosses.",
"After you die, *Auto Hunt* waits for you to come back (up to 20 seconds), then goes back to the monster.")
.Note("Changed class in the game? Open *Auto* again and the list follows.")
.Section("Pick a monster", "Fight one monster only")
.P("By default Auto picks any monster. You can tell it which one.")
.Steps(
"On *Auto*, open *Monsters in this map*.",
"Tap *Refresh*. The monsters standing in the map are listed.",
"Tap one. Its numbers fill the *Manual MapIDs* box.",
"Tap *Auto Attack* or *Auto Hunt*. It fights only that monster.",
"Tap *Clear target* to go back to any monster.")
.Bullets("You can also type [mapid|MapIDs] by hand in *Manual MapIDs*, separated by commas. The first one that is alive is attacked.")
.Section("Quick Swap", "Quick Swap: change class in a fight")
.P("Use it when you need another class while the boss is still up. The game does not let you change gear in a fight, so MVS steps you out, changes, and steps you back in.")
.Steps(
"Tap *Auto*, then open *Quick Swap: change class mid-fight*.",
"Pick a class, or one of your five loadouts.",
"Tap *Swap now*. The line below tells you when it is done.")
.Bullets(
"It takes a few seconds. Your party keeps the boss busy meanwhile.",
"*Auto Attack* and *Auto Hunt* stop for the swap and start again with the new class.",
"It works on an account that follows through Butler. The follow waits during the swap.",
"If the leader swaps, its followers stay in the fight.",
"*Refresh list* reads your classes and loadouts again.")
.Note("This is an early version. Alone, the boss resets when you step out, so use it with a party.")
.Section("Ultra Pubs", "Ultra Pubs: Auto Taunt and Potions")
.P("Use it for ultra bosses, where a [taunt|taunt] at the right moment decides the fight. It does the timing for you.")
.Steps(
"Put a Scroll of Enrage in slot 5 of your skills, or let *Auto-equip Scroll of Enrage* do it.",
"Tap *Auto*, then open *Ultra Pubs: Auto Taunt & Potions*.",
"Pick a preset under *Auto-Taunt Preset*. Pick the one that matches your boss.",
"Tap *Auto Attack* or *Auto Hunt*, and it runs along. Or tap *Start Taunt & Potion Only* to use it while you play by hand.",
"Tap *Stop Taunt & Potion* to end it.")
.P("The presets:")
.Bullets(
"*Off* does nothing.",
"*Focus Loop (Generic)* works for any boss.",
"*Champion Drakath (every 10% HP)*, *Ultra Warden (every 5% HP)*, *Ultra Avatar Tyndarius*, *Ultra Nulgath* and *Ultra Ezrajal (Counter-Safe)* match those bosses.",
"*Custom HP %* lets you type your own steps in *Custom HP % Thresholds*, like 90, 80, 70.")
.Bullets(
"A [hpband|HP band] is a step on the boss's health. For Champion Drakath, the taunt goes out about 0.2M HP before each band, and about 0.1M once the boss is at 8M HP or lower.",
"*Pause attacks on Counter-Attack (Ultra Ezrajal)* holds your attacks while the boss counters.",
"*Auto-use Combat Potion in Slot 5 (when Taunt is Off)* drinks your potion by itself.",
"The *Status* line at the top says what it is doing: *Off*, *Starting*, or the next taunt it waits for.")
.P("To drink your buffs before the fight:")
.Steps(
"Tap *Refresh Potions* so the lists show what you own.",
"Pick a *Tonic*, an *Elixir* and a *Combat Potion*.",
"Tap *Drink Pre-Buffs*. It equips and drinks both, then puts your Scroll of Enrage or potion back in slot 5.")
.Section("Army", "Army: many accounts at once")
.P("Use it to play several accounts together. Each one runs in its own copy of the game, called a [client|client].")
.Steps(
"Tap *Army*.",
"Tap *+ Add client*. A new client opens.",
"Log in on the new client with another account. Or use *Login all accounts (background)* below.",
"Tap *Switch* on a client in the list to move to it. The × button closes a client.")
.Bullets(
"Only the client on screen draws the game. The others keep playing without a picture, and stay silent.",
"The line *Phone memory free* shows how much memory is left. Watch it as you add clients.",
"*How many clients*: one needs a 4 GB phone. An 8 GB phone may run 2 to 3, and 2 is recommended. A 12 GB phone may run 4 to 7, and 4 is recommended. 16 GB may handle more but is not tested, so stay at 4.",
"A yellow warning appears when you have more clients than your phone handles well. How many that is depends on your phone's memory. Beyond it the phone may get hot, or Android may close some clients.",
"At most 12 clients can run at once.")
.P("To log in many saved accounts at once:")
.Steps(
"Save your accounts on *Accounts* first.",
"On *Army*, tap *Login all accounts (background)*. You can also tick accounts on *Accounts* and tap *Login Selected*.",
"Watch the status line. Each account opens a client, joins your server and goes to its own house.",
"Tap *Cancel background login* to stop.")
.Note("The more clients, the more memory MVS needs. MVS checks free memory before it opens each one.")
.Section("Run on all", "Run on all clients")
.P("Starts one script on every account at once.")
.Steps(
"On *Army*, tap *Run on all clients*.",
"Under *1. SCRIPT*, tap a recent script, or tap *Search scripts...* to pick another.",
"Under *2. ARMY TEAM*, tick the accounts to use. Accounts not in game get a new client.",
"Tap *Start*. The clients start the script a few seconds apart.",
"Tap *Stop on all* to stop the script everywhere.",
"If some clients failed, tap *Retry failed*.")
.Bullets(
"Each client uses its own script options.",
"*Animations off* turns off monster, skill and weapon animations in every client.",
"*Same graphics for all* copies your *Graphics* settings to every client.",
"*Free graphics of hidden clients* (on by default) lets hidden clients give their graphics memory back, so more of them can run on your phone.")
.Note("Why that switch exists: in 2.4.0 a client brought back to the screen could run very slowly (down to a few FPS) until it changed map. 2.4.1 keeps client 1's graphics when it runs alone. If you switch between clients a lot and have memory to spare, turn the switch off. If a client is slow after you come back, change its map.")
.Note("Butler following is turned off while a script is starting, so accounts do not walk off.")
.Section("Butler", "Butler: accounts that follow")
.P("Makes your accounts follow one [leader|leader] and fight together.")
.Steps(
"Tap *Army*, then *Butler*.",
"Tap *Settings* and turn on *Enable Butler*.",
"On the account that leads, tap *Summon all*. The others come to it.")
.Bullets(
"*Follow* on an account row makes you follow that account. *Stop* ends it.",
"*Summon* on a row makes that account follow you. *Release* lets it go.",
"*Stop following* ends it on a follower. *Release all* lets the leader's followers go.",
"*Send to player* walks you and every available butler to a player you type. Tap *Send*. *Recent* lists names you used.")
.Note("An account that is running a script cannot follow. Stop the script first.")
.Section("Streamer", "Streamer Mode")
.P("Hides who you are, for streams and screenshots.")
.Steps(
"Tap *Streamer* on the right to switch it {g|On}.",
"Tap it again to switch it off.")
.Bullets(
"Account names turn into an [alias|alias]. Your main client is *MVS VibeLord*. Army clients are *VibeLord 1*, *VibeLord 2* and so on, by client number.",
"Page headers show *MVS User* and your guild shows *MVS*.",
"It also hides names in the Army page, Butler, Scheduled Login and login progress lines.",
"The game chat and your gold count are hidden while it is on, so you cannot type in chat. The room number is left off the area name.",
"The login screen's keyboard stays shut, so a password cannot show up on stream.",
"In Butler's *Send to player*, you can type an alias like *VibeLord 3*. MVS understands which account you mean.")
.Note("You cannot edit saved accounts while Streamer Mode is on.")
.Section("Jump", "Jump")
.P("Travel without walking, and keep the places you use often.")
.Steps(
"Tap *Jump*.",
"Tap *Save where I stand*, or type a map and a [room|room] and tap *Add*.",
"Tap *Jump* on a saved spot to go there.")
.Bullets("*Sort* and *Edit* tidy your list.")
.Section("Loader", "Loader and Grabber")
.P("Open a shop or a quest from anywhere:")
.Steps(
"Tap *Loader*.",
"Pick *Shop* or *Quests*.",
"Type its [id|ID] and tap *Load*.")
.Bullets("*Grabber* lists what the game has open: the items in a shop, quests and their rewards, your bag and bank, the monsters on the map. Tap *Grab* to fill a list.")
.Section("Options", "Options: best enhancements")
.P("Puts the best [enh|enhancements] for your class on your gear.")
.Steps(
"Tap *Options*.",
"Open *Best enhancements* and pick Farming, Bossing or Ultra, then tap *Read my gear*.",
"Tick the pieces you want changed.",
"Tap *Enhance ticked items now*.")
.Bullets(
"*Before each script* does this by itself every time a script starts.",
"*Game options*, on the same page, has game tweaks the bot can apply, like making the game lighter or hiding other players.")
.Note("Unticked pieces are never touched.")
.Section("Best ping", "Find Best Ping")
.P("Picks the server that answers fastest for you, so the game lags less.")
.Steps(
"Tap *Repo*, then type FindBestPing in the search box.",
"Download it if needed, then tap {g|Start}.",
"Read its log on *Scripts*. It lists the servers by speed. Log in on the best one.")
.Section("Background", "Running in the background")
.P("A bot keeps running when you leave MVS for another app.")
.Bullets(
"A notification shows the script, how long it has run and what it earned.",
"Its buttons: *Pause*, {r|Stop}, *Bot only* and *Close*.",
"[botonly|Bot only] hides the game to save battery. The moon button on the script window does the same.")
.Note("The first time you start a script, Android asks to allow notifications. Say yes, or you will not see this.")
.Section("Reporting", "Reporting a problem")
.Steps(
"For an app problem, tap the *MVS crest* once, type what went wrong, then tap *Report a problem*.",
"For a script problem, open *Scripts* and tap *Report issues to Arglax* at the bottom, or ask the script team on their Discord.")
.Note("Copy the last lines of the script log first. They usually name the cause.")
.Section("Good to know", "Good to know")
.Bullets(
"Botting can go against AQW's rules, and accounts can get banned. You use it at your own risk.",
"Scripts are made by the script team (Skua, VibeSkua, Tato), not by MVS. A script problem goes to their Discord.",
"A problem with the app itself goes to the MVS Discord: tap the crest once.")
.Buttons(false, ("Show the bot tools", vm.ShowBotToolsCommand), ("Script team Discord", vm.OpenAuqwDiscordCommand));
}
