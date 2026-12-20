# MVS v2.4.0

## What's New

### 📱 Game Screens Made for Phones
The game's windows were made for a mouse. MVS now makes the hard-to-tap parts bigger, in the game's own style. You can turn each one off.
- **Where:** tap **Settings** on the left, then **Advanced Options**. MVS options have a gold **MVS** tag and a **?** button that explains them.
- **What you get:**
  - **Big quest window:** a wide, easy-to-read quest list. See the items you need (how many you have) and your rewards. **Turn In** is green when you are ready and gray when not. **Abandon** is red. For quests you can repeat, MVS asks how many to turn in.
  - **Taller option rows:** easier to tap, with a search box on top.
  - **Big bag:** a bigger search box and tabs. Slide the tabs with your finger.
  - **Bigger chat:** larger text. The chat log always stays on screen.
  - **Floating buttons:** three round shortcuts. **Chat** opens the keyboard (Enter sends). **Guild** opens your guild. **Loadouts** opens your outfits. Drag them anywhere. They hide when a game window is open.
- **One tap:** tap the MVS crest, then **Use Arglax's settings** to turn on the whole recommended MVS look, or **Back to stock game UI** to turn it all off. Both are also first in the menu.

<details><summary>Screenshots</summary>

![AQW quest window on Android in MoVibeSkua, sized for touch](docs/readme/img/quest-window.png)
![Big AQW bag with search and tabs on a phone](docs/readme/img/bag-controls.png)
![Floating Chat, Guild and Loadouts buttons and the potion spot beside the skills](docs/readme/img/floating-icons.png)
![Use Arglax's settings and Back to stock game UI buttons](docs/readme/img/mvs-look-buttons.png)

</details>

#### More in the quest window
- **Two tabs:** **Loaded** shows quest givers, **In Progress** shows the quests you started.
- **Pick several quests:** tap **Select**, tick quests, then accept, abandon or turn them in together. **Turn In All** shows a progress bar.
- **Pin Quest:** keep your favorite quests in a **Pinned** list.
- **Drag to reorder:** drag the gold grip to move a quest or a quest giver. The order and your pins are saved.
- **Where to get it:** each needed item shows where it drops, in gray next to its name.
- **Item details:** tap the small **i** next to an item to read about it. Member-only rewards show the member badge.
- **Load by ID:** type quest numbers to open quests without walking to the quest giver.

<details><summary>Screenshots</summary>

![Quest givers on the Loaded tab of the MVS quest window](docs/readme/img/quest-loaded-tab.png)
![Picking several AQW quests at once in MVS](docs/readme/img/quest-multiselect.png)
![Progress bar while MVS handles several quests](docs/readme/img/quest-progress.png)
![Pinned quests in the MVS quest window, with item sources](docs/readme/img/quest-pinned.png)
![Item Details popup in the MVS quest window](docs/readme/img/quest-item-details.png)

</details>

#### Also on the game screen
- **Potion beside your skills:** your potion button sits next to skill 1. An empty socket shows there when no potion is equipped.
- **Bigger gold count** in the middle of the bottom bar.
- **Bag search:** an **X** clears what you typed.

### 👕 Loadouts: Five Outfits, One Tap
Save up to five outfits (class, armor, helm, weapon, cape and potion) and swap without opening your bag.
1. Tap the **shirt icon** at the top right of the game (or **Quick, Windows, Loadouts**).
2. On a slot, tap **Save current gear**. Or tap any piece to pick one from your bag.
3. Tap **Equip**.

Tap **?** in the panel for help. If the game refuses an item (for example a member-only class on a free account), MVS tells you which one and equips the rest.

<details><summary>Screenshots</summary>

![AQW gear loadouts on mobile, empty slots in MVS](docs/readme/img/loadouts-empty.png)
![AQW gear loadouts on mobile, a saved preset in MVS](docs/readme/img/loadouts-saved.png)
![Picking an AQW class for a loadout on Android](docs/readme/img/loadouts-class-picker.png)

</details>

### 🔁 Quick Swap: Change Class in the Middle of a Fight (early version)
Need another class while the boss is still up? Swap without ending the fight.
1. Tap **Auto**, then open **Quick Swap: change class mid-fight**.
2. Pick a class, or one of your five **Loadouts**.
3. Tap **Swap now**.

Your character steps out to the map entrance, changes, steps back in and keeps fighting. It takes a few seconds, and your party keeps the boss busy meanwhile. It works with **Auto Attack** running and on accounts that follow through **Butler**. This is a first version: use it with a party, since a boss you fight alone resets when you step out.

### ⚡ New Quick Panel
**Quick** on the right now has four big tabs:
- **Fight**: target, untarget, rest, jump, decline all drops.
- **Show**: see who is here, show HP bars, hide players or monsters, hide the screen clutter.
- **Windows**: open chat, friends, character, quests, options and loadouts.
- **Travel**: type a map name or tap a place.

<details><summary>Screenshots</summary>

![MVS Quick panel with Fight, Show, Windows and Travel buttons for AQW on a phone](docs/readme/img/quick-panel.png)

</details>

### 🗓️ Script Queue: Run Scripts One After Another
Line up scripts and MVS runs them in order while you sleep or step away. If a script fails, MVS tries again, then moves on to the next one.
1. Open **Repo**, find a script and tap **Queue**. A message confirms it was added.
2. Open **Menu, Scripts, Scheduler**, check your list and tap **Start**.

- Each script gets up to 3 tries. If it still fails, MVS skips it and shows why.
- If you stop a script yourself, the queue pauses.
- Your queue is saved if the app closes. Tap **Start** to continue.
- The page is easier to read on a phone, with a summary line such as *"Running 2 of 3, try 1/3, last: Completed"*.

<details><summary>Screenshots</summary>

![Script Repo page in MVS with search and Start](docs/readme/img/scripts-repo.png)
![Scheduler page in MVS with a queued script](docs/readme/img/scheduler.png)

</details>

### 🎮 Controller: See It, Feel It, Use It in Menus
The controller support from 2.3.0 grew up. Open it from **Menu**, then **Controller / Gamepad**.
- **Your buttons, your icons:** MVS shows the shapes or letters printed on your controller (PlayStation, Xbox, Nintendo, or a plain layout). It picks them by itself; change them under **Button icons**.
- **Live controller picture:** a drawing of your controller on the Controller page. A button turns gold while you hold it and keeps a green rim once MVS has seen it. The sticks move with your thumbs. Tap **Test buttons** to press everything without moving around the page; it ends 8 seconds after your last press.
- **Detect:** tap **Detect** and your controller gives one strong buzz, so you know which one MVS is using.
- **Vibration:** a short buzz when a controller connects, when you set a button and when you use a skill. A small pulse when your health drops under 25%, and a long strong one when you die. Turn it off with **Controller vibration**.
- **Menus with the D-pad:** on any MVS page, the D-pad moves a gold ring, the bottom button selects, the right button goes back, and L1 / R1 scroll. A strip at the bottom shows the buttons.
- **Game windows with the D-pad:** the same works inside the game's own windows, like the Bag: move the ring over rows and tabs, select, scroll, and close the window. When the window closes, your buttons go back to their normal jobs.
- **In the Bag, Bank and shops:** L1 / R1 change the category, the left face button equips and the top one unequips the selected item (or hides it, where the game offers Hide instead). An open window always owns these buttons, so close it to get your skills back.
- **New preset, ArglaxDefault:** the four face buttons are skills 1 to 4, R1 attacks the nearest monster, R2 uses the potion, the left stick walks and its click dashes. Click the right stick to target the nearest monster and click again to attack; with a monster targeted, push that stick left or right to pick another one. The D-pad is kept for windows and the side buttons.
- **Share your mapping:** name your layout, then **Copy code**, **Share** or **Save file**. Others use **Paste code** or **Open file**. A shared mapping holds only the buttons, the stick layout and its name.
- **Auto Attack finds a monster:** with nothing targeted, the Auto Attack button now picks the nearest monster first.

### 👥 How Many Accounts Fit on Your Phone
One account needs a phone with at least **4 GB** of memory. For several accounts at once (Army):

| Phone memory (RAM) | Accounts that may run | Recommended |
|---|---|---|
| 4 GB (minimum) | 1 | 1 |
| 8 GB | 2 to 3 | 2 |
| 12 GB | 4 to 7 | 4 |
| 16 GB or more | may handle more, not tested | 4 |

The Army page warns you when you go past the recommended number for your phone.

### ⭐ "Only in MVS" in the Menu
The Menu now starts with what MVS adds on top of Skua and VibeSkua: Controller, Quick loadouts, Quick actions & travel, Game options, Scheduled Login, Headless mode, and Graphics & Performance.

### 📦 Script Packs: Drop in a .zip
Got a pack of scripts from the community, such as an Ultra boss pack? Put the `.zip` file into the app's `Import` folder (`Android/data/com.arglax.movibeskua/files/Import`) and reopen MVS. It sets everything up and moves the zip to `Import/Done`.

### ❓ Help and What's New
- Every MVS page has a **?** button that explains it.
- **Guide** opens with a grid of topics. Tap **Contents** in any section to go back to it.
- After an update, a short **What's New** screen shows once.

<details><summary>Screenshots</summary>

![MVS Guide with quick jump buttons](docs/readme/img/guide.png)
![What's new window in MVS 2.4.0](docs/readme/img/whats-new.png)

</details>

### 💛 New Support Page
Tap the **MVS shield** once to open it.
- **Thank you:** the page thanks the people keeping MVS alive: **Josiewu** (VIP) and **alqueza** (Premium).
- **Support the developer:** a **Buy me a coffee** button and an **InstaPay QR** you can show big and scan with any bank or e-wallet app. MVS is free and stays free. Tips are optional and unlock nothing.
- **Claim your supporter goodies:** already supported? Fill in your Discord name, how you paid, and the reference number or a screenshot. Only what you type there is sent, never your game login.
- **MVS look:** the two one-tap buttons, **Use Arglax's settings** and **Back to stock game UI**, are at the top.

<details><summary>Screenshots</summary>

![MVS Support page with the MVS look buttons and Buy me a coffee](docs/readme/img/support-page.png)

</details>

---

## Fixes and Improvements

- **Login**
  - MVS remembers your server even when its name is spelled a little differently or it is briefly offline.
  - Servers that share an address now connect to the one you picked.
- **Loading the game**
  - The game gets past the loading screen more reliably on slow connections.
  - If loading takes longer than about 25 seconds, a **Still loading** banner with **Retry** shows. It goes away by itself when the game is in.
  - When login hangs on **Joining Lobby**, MVS tries again after 12 seconds instead of waiting much longer.
- **Smoother FPS counter**: it no longer jumps between 53 and 60 when the game is steady.
- **Typing**: after you send a chat line, the keyboard bar closes cleanly.
- **Auto Hunt after dying**: it waits for you to come back and returns to the monster.
- **Several accounts (Army)**
  - Hidden accounts use much less memory, so more of them fit on one phone.
  - **Add Client** ignores double taps, no longer reopens the one you are on, and tells you if Android blocks it.
  - A new account slot no longer shows the last account's name or map.
  - Accounts you add are visible to accounts that were already open.
  - **Login All / Login Selected** checks that your phone has enough free memory before each account and tells you clearly if it does not. **Cancel** no longer gets stuck.
  - An account running a script is no longer sent to its house.
- **Streamer Mode**
  - Account names are hidden in all login messages and logs.
  - Butler's **Send to player** works with the fake names (for example "VibeLord 3").
  - Followers no longer follow but forget to attack.
- **Controller**
  - Handheld gaming phones (Retroid Pocket and similar) work without setup.
  - The controller no longer stops working after you type in a text box.
  - Holding the left stick keeps walking.
  - Plugging in a controller no longer reloads the game.
  - On an MVS page, the left stick no longer acts as the D-pad.
  - Picking a ready-made layout keeps your vibration and icon choices.
- **Ultra bosses**
  - **Champion Drakath:** the auto taunt is better timed, and a false taunt when you join a fight is gone.
  - A missing Scroll of Enrage no longer pauses your skills.
  - **Drink Pre-Buffs** always puts your slot 5 item back.
- **Find Best Ping**: the number is now correct. It was showing about double.
- **Auras and wiki links**
  - Scripts no longer treat an expired aura as active.
  - Aura info is updated for 269 classes, Forge enhancements, consumables and 44 Ultra bosses.
  - Wiki links from the game (quests, items, monsters) open the right page.
- **Travel and download size**: **Quick, Travel** suggests from 1,300+ maps as you type. The download is about 550 KB smaller.
- **Guide rewritten**: it now explains every feature in plain words.

*Install over the old version. Your accounts, settings and scripts stay.*

---

# MVS v2.3.0

## What's New

### 🎮 Controller / Gamepad Support (Bluetooth & USB)
Play AQW with Xbox, PlayStation (DualShock / DualSense), Nintendo Switch, or generic Bluetooth and USB controllers. Walk smoothly with the left stick, cast skills, cycle targets, open game menus, and move an on-screen mouse cursor with the right stick. All of it can be changed.
- **How to set it up:**
  1. Connect your controller via Bluetooth or USB.
  2. Tap the **MVS crest → Controller / Gamepad** (or open **Menu → Controller / Gamepad**).
  3. Choose a ready-made layout (**Action RPG** or **Cursor + Skills**), adjust stick deadzone or cursor speed, or tap any action and press a controller button/trigger to bind it.
  4. Your layout saves automatically and is shared across all your Army clients.

### 👥 Background Multi-Account Login (`Login All` & `Login Selected`)
Launch and log in multiple saved accounts in the background one after another. Each account automatically joins your main client's server and goes to its own house, with live progress and a Cancel button.
- **How to use it:**
  1. Double-tap the **MVS crest** to switch to Bot tools, then open **Accounts**.
  2. Tick the accounts you want and tap **Login Selected**, or tap **Login All** (also on the **Army** page).

### ⚔️ Ultra Pubs: Auto Taunt, Auto Potion & One-Tap Pre-Buffs
A built-in combat helper for Ultra bosses and farming so you don't have to time taunts, potions, or pre-buffs manually.
- **Includes:**
  - **Auto-Taunt presets** (uses **Scroll of Enrage** on slot 5): *Focus Loop*, *Champion Drakath (every 10% HP)*, *Ultra Warden (every 5% HP)*, *Ultra Avatar Tyndarius*, *Ultra Nulgath*, *Ultra Ezrajal (Counter-Safe)*, and *Custom HP %*.
  - **Auto-Potion (Slot 5):** Automatically uses your equipped combat potion when Taunt is off.
  - **One-Tap Pre-Buffs:** Pick a Tonic and Elixir and tap **Drink Pre-Buffs** to equip and drink both, then automatically switch back to your Scroll of Enrage or combat potion.
- **How to use it:**
  1. Double-tap the **MVS crest** → tap **Auto** → open the **Ultra Pubs: Auto Taunt & Potions** section.
  2. Pick your preset or potion options. It runs automatically with **Auto Attack / Auto Hunt**, or tap **Start Taunt & Potion Only** to use it while playing manually.

---

## Improvements & Fixes

- **Smoother Gameplay & New FPS Options (30 / 45 / 60 / 90 FPS)**
  - Pick **30, 45, 60, or 90 FPS** (on screens that support it) under **Menu → Graphics & Performance**. Frame pacing is steadier and matches your screen refresh rate better.
- **Better Compatibility & Black-Screen Protection**
  - Added a **Graphics renderer** choice (**Auto**, **WebGL compatibility**, **Canvas fallback**) under **Menu → Game options** (plus automatic fallback if the screen fails to draw). Works on more older Android devices and recovers faster from freezes.
- **Much Lower RAM & Battery Usage for Army / Multi-Client**
  - Clients running in the background now slow down safely to save battery and free up **~850 MB to 1.2 GB of RAM** when running 7 clients at once, while keeping bots and Butler followers running smoothly.
  - Fixed switching back to a client sometimes showing a blank/grey screen or staying stuck at low FPS.
- **ButlerV5 Improvements**
  - Followers now handle locked maps and jump to the leader's exact room and cell more reliably, work cleanly with Streamer Mode turned on, and no longer spam *"Slow down server..."* messages.
- **Easier Script Pack & Folder Importing (including Ultra packs)**
  - Import a whole folder of scripts while keeping its subfolders via **Repo → ••• → Import scripts folder...**, and browse or delete imported packs under **Repo → Local**.
  - Multi-script `.zip` packs now let you pick which script to run, Ultra packs work even if folders were renamed or flattened, and **Army → Run on all clients** no longer gets blocked by Script Options popups on background clients.
- **Streamer Mode Privacy Fixes**
  - Fixed your real character name briefly flashing during combat or Auto Battle, covered party portraits, and hid real names in Scheduled Login summaries and the Butler roster.
- **Private Room Settings Stay in Sync**
  - Changing **Private Rooms** or **Private Number** in **Game Options** now automatically syncs with your account's CoreBots settings and stops repeating the Public Room warning after you confirm it.
- **General Crash & UI Fixes**
  - Fixed crashes when cancelling Grabber searches, tapping lists in Grabber, searching the Script Repo, or running multiple Army clients at once.
  - Fixed side-rail buttons occasionally shifting vertically on some phones.

*Install over the old version; your accounts, settings and scripts stay.*

---

# MVS v2.2.0

## New
- **AutoFix Problems.** A new button on the Support page for a black screen, a game that will not load, or a game that crashed. It checks your connection, the game server, your WebView and free storage, stops a running script, clears the game cache and loads the game again. Accounts, scripts and settings stay.
- **Report a problem, with your own words.** Write what went wrong in the new box, then tap Report a problem. The report carries your description, the last 30 minutes of MVS's activity log and how the phone and app looked at that moment. Nothing personal: no names, logins or chat.
- **Guide updated.** New sections for Auto-Turn In, Problems and Scheduled Login, plus class modes, zip import, the Army All Clients switches, Free RAM / Boost and portrait rotation.

## Fixes
- **Black screen after the game view is rebuilt.** When MVS rebuilt the game view, for example after the WebView crashed, the game could stay black and frozen. It now comes back.
- **Reports from the Support page.** A second report on the same day was dropped without being sent. Every report you send now goes through, and it asks "Send your report?" instead of saying MVS ran into a problem.
- **Bot options.** The Background & Scheduled Login section no longer appears twice.

*Install over the old version; your accounts, settings and scripts stay.*

---

# MVS v2.1.0

## New
- **Army: ALL CLIENTS controls**: two switches on the Army page that apply to every client, running or started later.
  - **Animations off**: turns off monster, skill and weapon animations in every client.
  - **Same graphics for all**: resolution, anti-aliasing, colors and FPS from the Graphics page follow to every client.

- **Import a zip or several scripts at once**: the Load button in Scripts now accepts a .zip, or several files picked together, not just one script. The files are unpacked into their own folder (only scripts and plain data files are kept; nothing can land outside it), and before anything is kept you are asked **"Do you trust the source of this import?"** with the file list and what the scripts reach for. Saying no removes it again. A GitHub zip (one top folder, like `UltrasLW-main/`) is unpacked under the pack's own name, so scripts that include `Scripts/UltrasLW/...` find their files. The entry script is the one that defines `ScriptMain` (the one named like the pack first, then the shallowest).

## Fixes
- **FPS stuck at 6 after minimizing (2.0.0)**: coming back from the background no longer leaves the game at 6 FPS; its own frame rate is restored.
- **Empty skills file crash**: an empty or blank user skills file no longer throws; defaults are restored.
- **Startup crashes**: the keep-alive service no longer crashes when Android refuses a foreground service, and the app no longer fails when setup throws before the window is created.
- **Graphics page**: no crash when a choice is still loading; the shell is no longer attached twice.

---

# MVS v2.0.0 (Major Update)

**MVS v2.0.0** is a major release combining the full BattleOnEngine 8.1.0 & AQWorlds 1.1.0 engine/UX overhaul with new daily automation, Android background hibernation protection, clean process exit, and strict privacy guarantees (built on top of MVS 1.0.8.2 / Avalonia 12 / Skua 2.1.6).

## New Features
- **Scheduled Login (Daily AC Gifting Eligibility)**:
  - Daily `AlarmManager` scheduler (`setExactAndAllowWhileIdle` / `setAndAllowWhileIdle`) with automatic re-arming across `BOOT_COMPLETED`, `MY_PACKAGE_REPLACED`, `TIME_SET`, `TIMEZONE_CHANGED`, and exact alarm permission changes.
  - Dedicated foreground service (`ScheduledLoginService`) launches MVS automatically, logs into your saved account and server (Keystore-encrypted), joins `battleontown-69696`, locates and kills the low-HP Frogzard with server kill confirmation and a 4-minute hard safety timeout, logs `lastRunAt` & `lastStatus`, re-arms the next day's alarm, and terminates cleanly.
  - Full UI controls in **Menu -> Scheduled Login**, **Accounts**, **Options**, and **Support MVS**: ON/OFF toggle, 24-hour time picker, account/server picker (defaulting to saved login), Wi-Fi-only & minimum-battery conditions, Android readiness checks, next-run / last-run readout, and a **Run Now** test button.
- **"Pause App Activity If Unused" (Hibernation) Permission Prompt**:
  - Detects Android 11+ (`IsAutoRevokeWhitelisted`) unused-app hibernation and surfaces a clear, dismissible startup prompt plus live status/action controls in **Graphics & Performance**, **Options**, and **Scheduled Login** opening Android's auto-revoke settings (with App Info fallback).
- **Back Button Exit Confirmation & Clean Process Termination**:
  - Preserves Back priority (dismisses soft keyboard, exits Headless/WebSheet, closes popups, modal dialogs, slide-out menu drawer, tool pages, and in-game overlays first).
  - Prompts `"Exit MVS?"` (Cancel / Exit) at the root level and via explicit **Exit MVS** buttons in the menu and Support page.
  - On confirm: preserves armed Scheduled Login alarms, stops active scripts and `KeepAliveService` cleanly, flushes logs, preferences, and usage telemetry, tears down `RuffleHost` and WebView cleanly, calls `FinishAndRemoveTask()`, and terminates the process cleanly.

## BattleOnEngine 8.1.0 & AQWorlds 1.1.0 QoL Overhaul
- **Allow Portrait Orientation**: Live toggle in Graphics & Performance switching `SensorLandscape` ↔ `FullUser` with portrait stacked layout and zero game reload.
- **System Proxy Watcher, Classified Load Failure UI & Atomic SWF Cache**: Live Android proxy tracking (`SystemProxyWatcher`), classified load-failure recovery banner (`no-connection`, `proxy`, captive-portal `not-a-game`, `certificate-date`, `certificate`, `status`), SWF header validation (`FWS`/`CWS`/`ZWS`) with atomic `.tmp` cache writes, and **Clear cache** with live MB readout.
- **4-Tier MemoryPressure & Scene-Change Trim**: `FINE` / `TIGHT` / `FULL` / `SHED` state machine with 30s hold/ease, `availMem` threshold polling, transient page purging, JS cache trimming, and map-change GC shedding.
- **Touch Ergonomics & Keyboard UX**: Tap hold-still jitter lock inside `touchscroll.js`, SoftKeys-inspired compact typing bar (hold-repeat Backspace, Send, Hide) + focus-bounce grace, and Android 8–10 IME display-frame height fallback.
- **Battery Saver, Live Refresh Rate Listener & Idle Background Conservation**: `PowerManager.IsPowerSaveMode` + `DisplayManager.DisplayListener` pacing and 6 FPS idle background conservation (preserving active scripts, bot-only, headless, and follower saver).
- **Audio Focus, Phone-Call Auto-Mute, WebGL Context Recovery & Stuck-Key Release**: `AudioFocusWatcher` + `AudioContext` suspend/mute during calls and focus loss, `webglcontextlost`/`webglcontextrestored` recovery with redraw nudge, and automatic held-key release on blur/background/coverage.

## Privacy & Telemetry
- **Strict Artix Blindness**: Zero Artix telemetry, crash reporting, launcher identifiers, IAP, billing, or payment code.
- **ArgSense Firebase Telemetry Only**: Crash reports (`ProblemReports`) and anonymous usage counts (`UsageSync`) go exclusively to ArgSense's `movibeskua` Firebase project with automatic scrubbing of account names, passwords, tokens, and paths.

---

# VibeSkua v2.1.6

## What's New in 2.1.6

### Quick Account Launch (New Feature)
Launch one account, several, or a whole account group straight from the client's tab bar.
- **Searchable Multi-Account Picker**: Find accounts or account groups by name and launch them in one go, with batch progress and live status for each account.
- **Tabs or New Windows**: Launch accounts into tabs, or into separate VibeSkua windows.
- **Default Hotkey**: Open Quick Launch from anywhere with `Ctrl+Shift+L`.
- **Duplicate Protection**: An account that is already logged in or launching (in any VibeSkua window, including manually logged-in tabs) is not launched a second time.
- **Reliable Queueing**: Closing a tab or window finishes its queued launch, failed new-window launches can be retried, and a stuck "Launching" status clears when the window closes.

### Hotkey Editor
- Every registered action can now be bound, with **Browse All Actions** showing the full list.
- Assigned hotkeys show a description of what they do.
- Adding a hotkey is a single **Add** button, and unassigned or empty default hotkeys are kept and repaired.

### OMNISCOPE Plugin (New)
A live game intelligence plugin bundled with the client.
- **Live Telemetry**: Entities with search, filtering and an inspector, XP progress, active quests, inventory (equipped and favourited items), and drop, kill, quest and shop events, with a configurable polling rate.
- **Game Data Workspace**: Searchable catalogs of quests, shops, map items, drops and entities, including read-only shop purchase requirements.
- **Game and Map SWFs**: Downloads the live AQW client and map SWFs, decompiles them with FFDec and indexes the source. Data can be exported.

### Server Latency in the Manager
- Server names in the Manager's server list are coloured by measured latency (good, approaching the limit, high), with a tooltip explaining the colour.
- Latency thresholds can be changed in Manager Options, which now scrolls and has proper editors for each option type.

### Watchdog Improvements
- The relogin watchdog waits for a fully established session before carrying on.
- The script watchdog counts your own hits as progress, its rescues no longer reset their own stall timer, and it re-checks for progress before stepping in, so fewer false rescues.

### Avalonia 12 & Window Fixes
- The UI is upgraded to Avalonia 12 (window decorations, tab drag and drop, Army Queue drag and drop, clipboard).
- Embedded game resizing is fixed, the login screen fills the window when resizing, and clients in tabs no longer show a resize gutter.

### Other Fixes
- FFDec now ships with its own portable Java runtime, so no separate Java install is needed, and it launches correctly from paths with spaces.
- The Cosmetics and OMNISCOPE plugin windows report launch errors instead of failing.

**Full Changelog**: https://github.com/NinjaXz/VibeSkua/compare/v2.1.5...v2.1.6

# VibeSkua v2.1.5

## What's New in 2.1.5

### ⏱️ Manager Task Scheduler (New Feature)
A complete, built-in task automation and recurring job scheduler directly inside VibeSkua Manager.
- **Flexible Scheduling Modes**: Run automated botting tasks with customizable minute/hour intervals, or at precise daily scheduled times.
- **Multi-Account & Multi-Script Queueing**: Assign single accounts, multiple saved accounts, or account groups to execute an ordered queue of scripts sequentially.
- **Client Restart Between Scripts**: Optional setting to cleanly terminate and relaunch the game client between scripts or accounts, eliminating memory bloat, stale cache, and memory leaks during multi-hour schedules.
- **Windows Startup Integration**: Toggle option to automatically launch VibeSkua Manager and start the Task Scheduler on system boot so your schedules run uninterrupted.
- **12h / 24h Time Display & Next Run Countdowns**: Easily switch between 12-hour AM/PM and 24-hour military time formats across all scheduled jobs, with dynamic countdown timers showing exact time until the next scheduled trigger.
- **Interactive Run History & Live Diagnostics**: View detailed execution history for each job run, including script status, account progression, exit codes, and a live output log reader styled to match your client theme.

### 🛡️ Autonomous Script Watchdog
An intelligent background monitoring system for the game client that keeps farming scripts running without manual intervention.
- **Automatic Hang & Freeze Detection**: Continuously observes player state, combat flow, and script responsiveness to detect when a script is stuck.
- **Tiered Autonomous Recovery**: Automatically escalates through progressive recovery actions to unfreeze gameplay:
  - Clears stale packet and cell states.
  - Resets combat locks and targets.
  - Re-joins and repositions to the target room/cell.
  - Gracefully restarts the active script if the instance becomes unresponsive.
- **Customizable Watchdog Options**: Configure timeout thresholds and toggle the watchdog on or off in Application Options, complete with detailed descriptive tooltips.

### 📱 Android Remote Controller
Major updates and stability improvements for the VibeSkua Android Controller app (`skua-remote.apk`).
- **Robust Item Actions**: Fixed inventory/bank actions (equipping items, moving to bank, withdrawing to inventory) by accepting both item ID and item name seamlessly across remote endpoints.
- **Enhanced Vault (Bag & Bank)**:
  - Fixed incomplete item loading in Bag and Bank tabs.
  - Restored full category navigation tabs: All, Weapons, Classes, Armors, Helms, Capes, Pets, Misc, and AC-tagged items.
  - Restored a dedicated, persistent **OPEN BANK** button in the Vault header to easily open and refresh your bank in-game at any time.
- **Army Script Scheduler Upgrades**:
  - Multi-script queueing: Queue multiple scripts sequentially from the script repository without the dialog closing after each pick.
  - Dynamic queue reordering: Move queued scripts up (`▲`) or down (`▼`) to fine-tune the exact playlist execution order before starting.
- **Clean Account Launching**: Saved accounts launched from the Army tab now launch cleanly into tabbed windows without inherited or unwanted auto-loaded scripts.

**Full Changelog**: https://github.com/NinjaXz/VibeSkua/compare/v2.1.4...v2.1.5

# VibeSkua v2.1.4

# Fix ButlerV5 hang and Auto-Relogin issues
shoutout jonjon and lil peezer 🙏 rest in peace
## What's Changed
* fix relogin by @l0newolf12 in https://github.com/NinjaXz/VibeSkua/pull/63
* compatibvility update with new FlashUtil cahanges by @l0newolf12 in https://github.com/NinjaXz/VibeSkua/pull/64
* bump ver number by @l0newolf12 in https://github.com/NinjaXz/VibeSkua/pull/65


**Full Changelog**: https://github.com/NinjaXz/VibeSkua/compare/v2.1.3...v2.1.4

# VibeSkua: 2.1.3

## New
- **Calendar** (Tools & Helpers): daily and weekly reset countdowns plus the current AQW boosts
- **Notification Center**: a feed of game and script events with category filters, running all session
- **Advanced Stats**: live gold/XP/item/CP rates, level and rank progress bars (shows max level/rank), rate units, and a manual rate history table you can clear
- **Inventory**: item quantity goals with progress, highlights for equipped, stack and status items, and filters for them
- **ButlerV5**: copy master's walking, quest sync (incl. reward choices), Send All goto for outside players with target history, roster refresh, tidier roster window
- **Auto-jump** on map position changes (Application Options)
- **Grandpa Mode**: bigger text in logs and packet output
- **Hotkeys**: new Pause Script action
- **Army Control**: Show FPS option
- Search Scripts order cycles name/date
- Fast Travel defaults to private rooms
- New monocle icons (gold for Manager, platinum for client)
- Buttons shrink on press with a hover glow
- Scripts: favorite-aware inventory checks and a safe BankAll helper

## Fixes
- Quest Loader resumes after a disconnect or relogin and scans more reliably
- Relogin stops after an account lockout instead of retrying
- Capture proxy and packet logger start/stop more safely
- Packet Interceptor filters now match real packets
- Hotkeys fire once per key press
- Scripts start unpaused; start notice comes before the script runs
- Script options: removed enum choices reset to default instead of crashing
- CoreBots presets/class picks kept across tab switches
- Fast Travel editor dialog fixed
- Settings kept if a reload fails
- Dialogs opened from menus take the first click; tool windows stay on screen
- Bad saved map cache recovers instead of breaking
- Boost search in inventory/bank fixed
