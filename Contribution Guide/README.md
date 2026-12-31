# Contribution Guide

Thank you for helping MVS! You don't need to be a programmer. Open the topic you're interested in and skip the rest.

## I want to...

<details>
<summary><b>Report a bug or suggest a feature</b> (no coding)</summary>

**A bug:** right after it happens, open **Support MVS** in the app, tap **Report a problem**, then **Send report and open Discord**.

You can also open an [issue](https://github.com/Arglax/MVS/issues). Please write:

1. Your MVS version and phone model.
2. What you did, what you expected and what happened.
3. The script name, if a script was running.
4. A screenshot or part of the log, if you have one. Remove account names first.

**A feature:** tell me in the [Discord](https://discord.gg/Dwb7XMkpSh) or open an issue.

**A script problem:** scripts don't belong here. Please go to the Skua script community (see the credits in the [main README](../README.md)).

</details>

<details>
<summary><b>Make a plugin</b> (an AI can write it for you)</summary>

A plugin is one DLL file that adds something to MVS, such as a new page or a counter. It doesn't change MVS itself.

**What you need**
- MVS 2.5 on your phone, and the APK file of that same version on your PC.
- The free [.NET 10 SDK](https://dotnet.microsoft.com/download) on your PC.
- An AI, if you don't write code. One that can open files and run commands on your PC is the easiest, because it can build the plugin and fix its own errors.

**Steps**
1. Open the [MVS plugin prompt](MVS-plugin-prompt.md), copy it into your AI and write your idea in it. Start small: one page or one button. If you code yourself, read it too: it has the rules and a working example.
2. Make a copy of the MVS APK and rename it from `.apk` to `.zip`. Open it and copy the folder `assets/refs` next to the plugin's `.csproj` file, so the folder there is called `refs`.
3. Build with `dotnet build -c Release`. Your DLL is in `bin/Release/net10.0`. If you see errors, paste them into your AI and ask it to fix them.
4. Copy the DLL to your phone. In MVS, open Menu, Manage Plugins, and tap **Load...**

**Test it before you share it**
- Use a spare account.
- Try it after a map change, after a script stops and after you log in again.
- Unload it on the Manage Plugins page and check that its button is gone.

**Stay safe**
- A plugin can do anything MVS can do. Only load one from a person you trust.
- Never type your password into a plugin.
- MVS does not start added plugins by itself. Load yours again after each start, and in each army client that needs it.
- Botting is against AQW's rules and can get an account banned.

**Share it** in the [Discord](https://discord.gg/Dwb7XMkpSh) with its source code, what it does, and the MVS version you tested it on. Leave account names, passwords and the files from `refs` out of it.

</details>

<details>
<summary><b>Work on the core</b> (scripts, quests, combat)</summary>

This is what scripts talk to. Good first fixes: a wrong result, a crash, or something that works on a PC but not on Android, such as upper and lower case in file names.

| Folder | What it does |
|---|---|
| [`Skua.Core`](../src/Skua.Core) | Runs scripts, and handles quests, combat, items and services |
| [`Skua.Core.Interfaces`](../src/Skua.Core.Interfaces) | What scripts and plugins can call |
| [`Skua.Core.Models`](../src/Skua.Core.Models) | Items, quests, monsters and other data |
| [`Skua.Core.Utils`](../src/Skua.Core.Utils), [`Skua.Core.Generators`](../src/Skua.Core.Generators) | Helpers |

You can build this part without the Android tools:

```bash
dotnet build src/Skua.Core -c Release
```

Thousands of community scripts use these names. Please don't rename or remove anything they call. [`ScriptCompileCheck`](../src/tools/ScriptCompileCheck) compiles a folder of scripts and lists what broke.

</details>

<details>
<summary><b>Improve skill rotations</b> (little coding)</summary>

The skill orders of MVS are in [`MvsCoreSkills.json`](../src/Skua.Core/Skills/MvsCoreSkills.json). It's a text file, so you can change a class without knowing C#.

In your pull request, write which class you changed, where you tested it (farming or a boss), and what got better. Real numbers help, like the kill time before and after.

</details>

<details>
<summary><b>Work on the app</b> (pages, menus, Army)</summary>

| Folder | What it does |
|---|---|
| [`MoVibeSkua.Android`](../src/MoVibeSkua.Android) | The Android app: menus, pages, Army and reports |
| [`Skua.App.Avalonia`](../src/Skua.App.Avalonia), [`Skua.Shared.Avalonia`](../src/Skua.Shared.Avalonia) | Pages shared with VibeSkua on PC |
| `Skua.Plugin...` folders in [`src`](../src) | The plugins that come with MVS, such as Butler and Daily Tracker |

- Check your change on a phone held sideways and upright.
- What a player sets must stay set after a restart, a new login and a script stop.
- Add before and after screenshots to your pull request. Hide the names of other players.

</details>

<details>
<summary><b>Work on the game screen</b> (overlays, auras, in-game windows)</summary>

| Folder | What it does |
|---|---|
| [`Skua.Flash.Ruffle`](../src/Skua.Flash.Ruffle) | The page that runs the game. The overlays, aura window and quick panel are JavaScript files in `web`. |
| [`Skua.AS3`](../src/Skua.AS3) | `skua.swf`, the windows inside the game |

The `.as` files in `Skua.AS3` are older than the finished `skua.swf`, so building from them loses features. The finished file is changed with FFDec (JPEXS). Ask me in the [Discord](https://discord.gg/Dwb7XMkpSh) before you start on this one.

</details>

## Before you send code

<details>
<summary><b>Build MVS yourself</b></summary>

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) with the Android workload, the Android SDK, JDK 21, and Git Bash if you're on Windows.

1. **Make your own signing key.** Put a keystore and a `signing.properties` file (`storeFile`, `storePassword`, `keyAlias`, `keyPassword`) in `src/signing/`. Never upload them.
2. **Create `src/MoVibeSkua.Android/firebase.json`** with only `{}` in it. The build asks for this file. With `{}`, your build sends no usage statistics or reports.
3. **Build:**

```bash
cd src
./build-android.sh Release
```

If your tools are somewhere else, set `DOTNET`, `JAVA_SDK` and `ANDROID_SDK` first.

Android will not install your build over the official MVS, because the keys are different. You have to uninstall one first, and that deletes its saved accounts and settings.

</details>

<details>
<summary><b>Send your change</b> (pull requests)</summary>

1. Fork the repository and make a branch from `main`.
2. Keep it to one fix or feature.
3. Follow the style of the code around it. Comments are welcome.
4. Make sure it builds without errors.
5. Write what it does and how you tested it.

**Why the code looks so compact:** `src/` is made from my own working copy, with comments and blank lines removed. I add accepted changes to that copy, and they show up here with the next update. Your pull request is then closed with a link to that commit. You are credited by name there and in the release notes.

By sending a pull request, you agree that your work is under the [MIT License](../LICENSE).

</details>

<details>
<summary><b>Rules for everyone</b></summary>

- **No account data.** Never add code that sends, copies or logs account names, passwords, tokens or chat. Never post them in an issue either.
- **Credits stay.** Keep the [NOTICE](../NOTICE) file and the credits on the Support page. If you make your own version, add your name next to them.
- **Using an AI on the code?** Let it read [AGENTS.md](../AGENTS.md) first.
- **Be kind.** Harassment, account selling and help with stealing accounts are not allowed.

</details>

Questions? Ask in the [MVS Discord](https://discord.gg/Dwb7XMkpSh).
