# MoVibeSkua (MVS): AQW on Android, Skua for your phone

**MVS is a free way to play AdventureQuest Worlds (AQW) on your Android phone, with the Skua bot built in.** The buttons are big and easy to tap, and the game keeps its own look. You can also run scripts (ready-made bots) without a PC.

> Vibe coded, like the project it ports.

Latest version: **2.4.0**. See [RELEASE_NOTES.md](RELEASE_NOTES.md). Download the AQW Android APK (the app file) from [Releases](../../releases).

## What is MVS?

MoVibeSkua (MVS) is AQW on Android with the Skua bot tools, made for phones by Arglax. It is based on VibeSkua, a Skua bot for AdventureQuest Worlds. It makes the game's windows bigger so they are easy to use with your fingers, and it adds the bot tools PC players use: a script library, auto attack, playing with several accounts at once, and a script queue. It is free. You do not need a PC or root. You install it like any other app.

---

## Features

### Easy-to-tap game screens

Hold your phone sideways. The game is in the middle and the buttons are on both sides. To turn any of these on or off, tap **Settings**, then **Advanced Options**. MVS options have a gold **MVS** tag and a **?** button that explains them.

- **Big quest window**: easy-to-read quest list, items needed, and rewards. **Turn In** turns green when you are ready. **Abandon** is red.
  - **Two tabs**: **Loaded** shows quest givers, **In Progress** shows the quests you started.
  - **Pick several quests** with **Select**, then accept, abandon or turn them in together. **Turn In All** shows a progress bar.
  - **Pin Quest** keeps your favorite quests in a **Pinned** list. Pins and the order you drag things into are saved.
  - **Where to get it**: each needed item shows where it drops, in gray next to its name. Tap the small **i** to read about an item. Member-only rewards show the member badge.
  - **Load by ID**: type quest numbers to open quests without walking to the quest giver.
- **Big bag**: bigger search box and tabs. Slide the tabs with your finger. An **X** clears the search.
- **Taller option rows**: easier to tap, with a search box on top.
- **Bigger chat**: larger text. The keyboard only shows when you want to type.
- **Floating buttons**: round shortcuts for **Chat**, **Guild** and **Loadouts**. Drag them anywhere.
- **Potion beside your skills** and a **bigger gold count**, so both are easy to see and tap.
- **One tap for the whole look**: tap the **MVS shield**, then **Use Arglax's settings** to turn everything on, or **Back to stock game UI** to turn it all off.
- **Loadouts**: save five outfits (class, armor, helm, weapon, cape, potion). Tap **Equip** to swap.
- **Quick Swap** (early version): change class or loadout in the middle of a boss fight. Find it under **Auto**.
- **Quick panel**: big buttons for fighting, showing or hiding things, opening windows and traveling. Type a map name to go there.
- **Help everywhere**: tap **?** on any MVS page. **Guide** explains the basics. A short What's New screen shows after each update.

<details><summary>Screenshots: quest window</summary>

![AQW quest window on Android in MoVibeSkua, sized for touch](docs/readme/img/quest-window.png)
![Quest givers on the Loaded tab of the MVS quest window](docs/readme/img/quest-loaded-tab.png)
![Picking several AQW quests at once in MVS](docs/readme/img/quest-multiselect.png)
![Progress bar while MVS handles several quests](docs/readme/img/quest-progress.png)
![Pinned quests in the MVS quest window, with item sources](docs/readme/img/quest-pinned.png)
![Item Details popup in the MVS quest window](docs/readme/img/quest-item-details.png)

</details>

<details><summary>Screenshots: bag, floating buttons, loadouts and quick panel</summary>

![Big AQW bag with search and tabs on a phone](docs/readme/img/bag-controls.png)
![Floating Chat, Guild and Loadouts buttons and the potion spot beside the skills](docs/readme/img/floating-icons.png)
![Use Arglax's settings and Back to stock game UI buttons](docs/readme/img/mvs-look-buttons.png)
![AQW gear loadouts on mobile, empty slots in MVS](docs/readme/img/loadouts-empty.png)
![AQW gear loadouts on mobile, a saved preset in MVS](docs/readme/img/loadouts-saved.png)
![Picking an AQW class for a loadout on Android](docs/readme/img/loadouts-class-picker.png)
![MVS Quick panel with Fight, Show, Windows and Travel buttons for AQW on a phone](docs/readme/img/quick-panel.png)

</details>

### Bot tools

Double-tap the **MVS shield** at the bottom right to switch the side buttons to the bot tools. Double-tap again to go back. One tap opens Support.

| Left side | Right side |
| :--- | :--- |
| **Menu**: all the Skua tools | **Auto**: attack and hunt by itself |
| **Login**: log in and pick a server | **Jump**: move around the map |
| **Scripts**: load and start a script | **Loader / Grabber**: quests, shops, items |
| **Repo**: download scripts from the community | **Options**: game options |
| **Logs**, **Army** | **Streamer**: hide your name, guild, gold and chat |
| **Start / Stop**: run the loaded script | |

- **First time**: MVS offers to download community scripts. Tap yes, open **Repo**, then tap **Start** on any script.
- **Keeps running**: a notification keeps the bot going when your screen is off or you use another app.
- **Ultra bosses**: helpers for taunts, potions and pre-fight buffs.

<details><summary>Screenshots</summary>

![Bot buttons beside the game in MoVibeSkua](docs/readme/img/bot-rail.png)
![Script Repo page in MVS with search and Start](docs/readme/img/scripts-repo.png)

</details>

### Script queue and script packs

- **Script queue (Scheduler)**: line up scripts and they run one after another while you are away. If one fails, MVS tries again, then moves on. Your queue is saved if the app closes.
- **Script packs**: put a `.zip` pack into the app's `Import` folder and reopen MVS. It sets everything up for you.

<details><summary>Screenshots</summary>

![Scheduler page in MVS with a queued script](docs/readme/img/scheduler.png)
![Bot options page with Best Enhancements](docs/readme/img/script-options.png)

</details>

### Several accounts at once (Army)

- Play more than one account at the same time.
- **Login All** and **Login Selected** log your saved accounts in, one after another, in the background.
- **Run on all** starts the same script on every account.
- Accounts you are not looking at use less memory, so more of them fit on one phone.
- How many fit: 2 on an 8 GB phone and 4 on a 12 GB phone are the recommended numbers. See the table under Install.

<details><summary>Screenshots</summary>

![Army page in MVS for several accounts at once](docs/readme/img/army.png)
![Accounts page in MVS with saved logins](docs/readme/img/login-all.png)

</details>

### Controller

Play with an Xbox, PlayStation, Switch or most other Bluetooth or USB controllers. Handheld gaming phones work without setup. Pick a ready-made layout or set each button yourself.

<details><summary>Screenshots</summary>

![Controller / Gamepad page in MVS](docs/readme/img/controller.png)

</details>

### Smooth play and battery

- Choose **30, 45, 60 or 90 FPS** (how smooth the game looks) if your screen supports it.
- **Auto smooth** lowers the graphics a little when the game gets choppy, then raises them again.
- **Headless mode** (black-screen mode) turns the picture off to save battery. The game and bot keep running.
- If the screen goes black or glitchy, switch **Graphics renderer** under Menu, Game options.

<details><summary>Screenshots</summary>

![Graphics and Performance page with one-tap presets](docs/readme/img/graphics-performance.png)
![MVS 2.4.0 frame rate on a phone: idle, walking, quest window, bag and fight](docs/readme/img/perf-2.4.0.png)

</details>

### Privacy

- MVS does not collect your account name, character name, password or chat. Saved logins stay on your phone.
- Usage numbers are anonymous. A crash report is sent only if you tap OK.
- **Streamer Mode** hides your name and shows fake names such as VibeLord 1. It also hides your gold count and the game chat until you switch it off.

<details><summary>Screenshots</summary>

![Streamer Mode on in MVS: names are masked](docs/readme/img/streamer-mode.png)
![Crash report and usage switches on the Support page](docs/readme/img/privacy-report.png)

</details>

---

## Install

1. Open the [latest release](../../releases/latest) and download the file named at the top of the page. It starts with `MVS_v` and ends with `.apk`.
2. Open the file on your phone.
3. If Android asks, allow "Install unknown apps".
4. Tap **Install**, then open **MoVibeSkua**.

You need Android 8.0 or newer and a 64-bit (arm64) phone. Most phones from the last several years qualify.

**Memory and how many accounts at once:** one account needs a phone with at least 4 GB of memory. For more accounts (Army):

| Phone memory (RAM) | Accounts that may run | Recommended |
|---|---|---|
| 4 GB (minimum) | 1 | 1 |
| 8 GB | 2 to 3 | 2 |
| 12 GB | 4 to 7 | 4 |
| 16 GB or more | may handle more, not tested | 4 |

## Update

1. Open the [latest release](../../releases/latest) and download the file named at the top of the page.
2. Open it and tap **Install** over the old app.

Your accounts, settings and scripts stay.

## FAQ

**Can I play AQW on Android?**

> Yes. MVS lets you play AdventureQuest Worlds on Android phones and tablets. Install the APK from Releases, log in with your AQW account and pick a server.

**Does Skua work on mobile?**

> Yes. MVS is a Skua bot made for Android, so scripts, the script library, auto attack and multi-account play work on your phone.

**Is there an AQW bot for Android?**

> MVS is one. It has the Skua bot tools, a script queue, and it can keep botting with the screen off.

**Do I need root, a PC or an emulator?**

> No. MVS is a normal Android app.

**Is MVS free?**

> Yes. Supporting the project is optional.

**Is my account safe with MVS?**

> MVS does not collect your account name, password or chat. Saved logins stay on your phone. Botting is against AQW's rules, so you use it at your own risk. See the Disclaimer.

## Tips

- Tap a side button again to close its panel.
- Use **Login** instead of typing into the game. It is faster and reconnects for you.
- The Back button closes panels. On the game screen it sends MVS to the background and your script keeps running.
- Plug in a keyboard to use Skua's hotkeys.

## Differences from PC

- Several accounts run through the **Army** page instead of tabs.
- Scripts open in any code editor app on your phone, such as Acode.

## For AI agents

Working on this repository with an AI coding agent? Read [AGENTS.md](AGENTS.md) first.

## Credits

MoVibeSkua is a side project by **Arglax**. I couldn't find a bot that runs on a phone, so I made one. The Android side (running the game on a phone, the touch controls and side rails, class stars, the big in-game menus, the script window, loadouts, the quest window) was built for this app. Everything it stands on is other people's work, and I am grateful to every one of them.

**Built on the work of:**

- **Skua** ([auqw/skua](https://github.com/auqw/skua)): Breno_Henrike (creator, 0.1 to 1.2.3), Purple (maintainer, 1.2.4 to 1.4.3.0), Tato (script team manager), Bogali (secondary script manager), Vanilla99 (Ultras v1), Crow (script dev, Ultra v3), Lonewolf_12 (script dev), and the auqw script community (scripts and skill rotations). Support them: [Skua donations](https://auqw.github.io/Skua-and-Grim-Donations/).
- **VibeSkua** ([NinjaXz/VibeSkua](https://github.com/NinjaXz/VibeSkua)): Renoir Dessendre, creator of the VibeSkua branch this app builds on.
- **[ArrowDev](https://github.com/ArrowDev123/Skua)** (BlackArrow on Discord): early Avalonia port.
- **[Ruffle](https://github.com/ruffle-rs/ruffle)**: Flash emulation (MIT / Apache-2.0).
- **r/AQW Simplified Bosses Guide** (community sheet): the class star ratings.

**Special thanks:**

- **Josiewu**: for the working WebView 108 reference that made older phones possible.
- **Josiewu** (VIP) and **alqueza** (Premium): for keeping MVS alive.

Help and questions: [MVS Discord](https://discord.gg/Dwb7XMkpSh).

## Disclaimer

**Educational and personal use only.** MoVibeSkua is a derivative of auqw/skua and VibeSkua, provided as-is under the same terms VibeSkua states (MIT). No ownership is claimed over the game, its assets or its data.

Botting may break AdventureQuest Worlds' Terms of Service and can get accounts banned. You use this entirely at your own risk.

<details><summary>Keywords (for search)</summary>

AQW Android, AdventureQuest Worlds Android, AQW mobile, AQW on phone, AQW on mobile, play AQW on Android, AQW APK, AQW Android APK download, AQW Android client, AQW mobile client, AQW mobile bot, AQW bot Android, AQW bot for phone, AQW bot mobile, AQW botting Android, AQW auto farm Android, AQW grind bot, AQW auto attack, AQW auto hunt, AQW script Android, AQW scripts mobile, AQW script runner, AQW script library, AQW script queue, AQW scheduler, AQW ultra bosses bot, AQW ultra taunt, Champion Drakath bot, Ultra Warden, Ultra Nulgath, Ultra Ezrajal, Ultra Avatar Tyndarius, Scroll of Enrage, AQW loadouts, AQW gear presets, AQW class ratings, AQW class stars, AQW quest window, AQW turn in all quests, AQW touch controls, AQW controller support, AQW gamepad, AQW Xbox controller, AQW PlayStation controller, AQW Bluetooth controller, AQW multi account, AQW army, AQW multiple clients, AQW background login, AQW streamer mode, AQW low RAM, AQW battery saver, AQW screen off botting, Skua Android, Skua mobile, Skua for phone, Skua APK, Skua bot Android, Skua port, VibeSkua, VibeSkua Android, MoVibeSkua, MVS AQW, MVS Android, MVS bot, Tato AUQW, auqw skua, Ruffle Android, Ruffle AQW, Flash AQW Android, Flash game Android, Flash emulator Android, AQW without PC, AQW without emulator, AQW no root, AQW Poco, AQW Samsung, AQW Xiaomi, AQW Pixel, AQW tablet, AQW WebView 108, AQW old Android, Android 8 AQW, Android 16 AQW, Artix Entertainment, AdventureQuest Worlds mobile bot, free AQW bot, open source AQW bot, Avalonia Android, .NET Android app, Arglax.

</details>

## For developers: build it yourself

Needs the .NET 10 SDK with the `android` workload, JDK 21 and the Android SDK. Run `./build-android.sh Release`. The APK appears in `MoVibeSkua.Android/bin/Release/net10.0-android/`.
