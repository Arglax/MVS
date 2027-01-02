# MVS v2.5.1

**Download `MVS_v2-5-1.apk` below.** Install it over your current MVS. Your accounts, settings and scripts stay.

`MVS_v2-5-0.apk` is the older build, kept here for history. It had 104 downloads by January 1; its counter restarted when the file was uploaded again on January 2. Do not install it: it has the bug that 2.5.1 fixes.

## Fixes

<details>
<summary>What 2.5.1 fixes (tap to open)</summary>

- **MVS crashed and would not open again.** This hit players who had a drop option turned on (Accept AC drops, Accept all drops or Reject all drops). MVS now opens normally. Install 2.5.1 over your current MVS and your accounts stay.
- **Game would not load on a very old Android System WebView.** MVS now tells you to update WebView in the Play Store. Before, it only said to close MVS and open it again.
- **Better problem reports.** A report now says what went wrong just before a crash, so the next fixes come faster. No names or account data are in it.

</details>

> [!IMPORTANT]
> **Download:** `MVS_v2-5-1.apk` below, about 66 MB.
>
> **64-bit ARM phones only.** It does not install on 32-bit phones, x86 devices or PC emulators.
>
> | | Minimum | Recommended |
> | :--- | :--- | :--- |
> | **Android** | 8.0 | 12 or newer |
> | **Processor** | 64-bit ARM (arm64-v8a) | Upper mid-range or flagship chipset from 2022 or newer |
> | **Memory (RAM)** | 4 GB (one client) | 8 GB or more; about 1.5 GB per extra Army client |
> | **Free storage** | 500 MB | 1 GB |
> | **Other** | Up-to-date Android System WebView, internet connection | Stable Wi-Fi or mobile data |
>
> **Which look should you use?**
>
> | Phone memory (RAM) | Recommended look |
> | :--- | :--- |
> | **12 GB or more** | The normal, fancy look. It's already on. |
> | **8 GB or less** | **Basic UI**, the plain look. Go to **Menu, Graphics & Performance, Basic UI**, pick **All clients**, then restart MVS. |

## What's new

<details>
<summary><b>⚡ Faster in full rooms</b></summary>

MVS has a new game engine that skips work you never see on screen. Full rooms gain the most.

| Poco X6 Pro, Max FPS 60 | Frames per second |
|---|---|
| Full room of 10 players | 55 to 57 |
| 1 account in a quiet room | about 57 |
| 4 accounts farming gold | 52 to 54 |

Measured on December 25, 2026. Your phone may differ.

- **The frame rate you pick is the one you get.** Choose **Target FPS** on the Graphics page: 30, 45, 60, or up to your screen's fastest (90, 120, 144 or 165). MVS lowers it only to cool a hot phone or while you cannot see the game, and the page tells you when. (This one might need further testing since my limit is my phone)
- **No quest window during scripts** (on by default) keeps the quest window closed while a script runs. Quests still load and turn in.

</details>

<details>
<summary><b>🌙 Made for long farming</b></summary>

You find these in **Menu, Graphics & Performance**.

- **Free memory:** tap **Free** to clear what the game and MVS no longer need. You stay logged in and your script keeps running. **Free memory by itself** does it for you.
- **Refresh when memory is high** and **Refresh every few hours:** MVS loads the game again at a safe moment, then puts you back on your map and starts your script again. Both are off until you turn them on.
- **After a disconnect or crash:** MVS can take you back to your map, quests and script. Pick **Ask me**, **Always** or **Off**. It never does this after you log out or stop a script yourself.

</details>

<details>
<summary><b>👥 Army</b></summary>

- **Free graphics when out of sight** now works for every client you cannot see, Client 1 (dis one ur active/main client) too.
- Each army client keeps its own game options between starts.
- **Run on all** puts the team on one server and in one private room. Afterwards each account gets its own room settings back.
- Fixed: a client could get stuck loading its character after login. It then could not change maps or follow as a Butler.

</details>

<details>
<summary><b>🔤 Basic UI option for memory saving</b></summary>

Plain words on black instead of art and icons, so MVS loads less. Choose **Army clients** or **All clients** on the Graphics page. It starts the next time a client opens. If a client fails to start twice with it, MVS goes back to the normal look by itself.

</details>

<details>
<summary><b>🧭 New menu and Class AI page</b></summary>

- **Bot tools menu:** everything is sorted into sections with their own color, and a word at the right shows what is on.
- **Class AI:** see what it is doing and save a faster skill order with one tap. It now starts from rotations out of community guides. Farm learning and locked Farm orders start over once after this update.

</details>

<details>
<summary><b>✉️ MVS talks to you in the game</b></summary>

- News shows in the game chat: **gold** needs you, **green** is done, **blue** is just news.
- What's new comes as a letter in the game's Mailbox, next to one from me. Open the box in it :)
- Only you see these. Nothing is sent to other players.

</details>

## Your settings stay yours
A lot of options were forgotten or changed behind your back. We checked them one by one.
- When a script changes a game option, your own choice comes back when the script ends.
- Options are set again after a login, reload or map change.
- The boost switches on the Runtime page are kept for each account.

## 🔒 Your login is safer
- MVS checks a plugin before it loads. One that reaches for your login is blocked, and it asks you once about any other plugin you add.
- An unofficial script that tries to read your login is not started.
- No check finds everything, so only load scripts and plugins from people you trust.

## Make your own feature
Have an idea but can't code? The [MVS plugin prompt](https://github.com/Arglax/MVS/blob/main/Contribution%20Guide/MVS-plugin-prompt.md) helps an AI write a plugin for you. The [Contribution Guide](https://github.com/Arglax/MVS/tree/main/Contribution%20Guide) shows how to build and load it. You need a PC for the build step.

## Other changes
- **Streamer Mode** hides your account names in Scheduled Login too.
- The script log stays readable when you hold the phone sideways.
- Auto Turn-In and skills ask the game less often while you play.
- **Reports:** a report now also carries your MVS settings, so I can find the cause faster. Your username and password are never in it.

Found a bug? Right after it happens, open **Support MVS**, tap **Report a problem**, then **Send report and open Discord**. Or join us on [Discord](https://discord.gg/Dwb7XMkpSh).

## Support MVS
MVS is free. If it saves you time, a small tip keeps the updates coming.

[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-Support%20me-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/arglaxaqwv)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20me-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/arglaxgaming)

---

*MVS is a free fan project and is not affiliated with Artix Entertainment.*
