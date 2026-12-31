# MVS plugin prompt

For MVS 2.5. This prompt helps an AI (LLM) write a plugin for MVS, the Android app for AdventureQuest Worlds. You bring the idea.

**How to use it**
1. Copy everything below the line into your AI.
2. Replace the text in [brackets] after "My idea" with what you want.
3. Turn the code into one DLL on a PC with the free .NET 10 SDK. A coding AI that can open files and run commands on your PC can do this step for you. An AI that only chats can write the code, but it cannot check it.
4. Copy the DLL to your phone. In MVS, open Menu, Manage Plugins, and tap **Load...**

**Before you load a plugin**
- An AI can get things wrong. Test on a spare account first.
- A plugin can do anything MVS can do. Only load one from a person you trust.
- MVS does not start added plugins by itself. Load it again after each start, and in each army client that needs it.
- Botting is against AQW's rules and can get an account banned.

---

# TASK: build a plugin for MVS (MoVibeSkua, Android)

**My idea:** [WRITE WHAT THE PLUGIN SHOULD DO HERE]

Build it as ONE separate DLL that MVS loads. Follow every rule below. They come from MVS's own code; where your memory of Skua or VibeSkua says something else, these rules win.

## What you must not do
1. Never change, patch, copy or ask for MVS's own source. No reflection into its private members, no Harmony or other hooks, no replaced services. If the idea needs that, stop and tell me why.
2. Never read `bot.Player.Password`, `bot.Accounts`, saved logins or files outside your own folder. Send nothing over the internet unless my idea asks for it; then list what is sent and where.
3. Never change `bot.Options` or a player's setting, unless that is the idea. Then remember the old value and put it back in `Unload` and on errors.
4. Never start or stop a script yourself. If your plugin moves, fights, buys or sells, first check `bot.Manager.ScriptRunning` and do nothing while it is true.
5. No extra NuGet package and no second DLL: MVS picks up one file. Use only what is in the reference folder and .NET itself. No WinForms, WPF, `Process`, registry, P/Invoke or Windows paths.
6. Do not guess names. If a type or member is not in the reference DLLs, it does not exist: look it up there or ask me.

## How MVS plugins work
- **Target:** `net10.0`, not `net10.0-android`. Avalonia 12.1.6, not 11.
- **References:** an MVS APK is a zip. The folder `assets/refs` inside it holds every DLL to compile against. Take it from the MVS version I use (rename a copy of the `.apk` to `.zip` to open it), set `Private=false`, and never ship those DLLs. (They are for compiling only.)
- **Entry:** exactly one non-abstract class in the DLL implements `ISkuaPlugin`, with a public constructor without parameters that does nothing. Use an assembly name nobody else has, such as `MyName.PluginName`.
- **`Load` runs when the plugin is added:** register listeners, add a menu button, return. No game calls, no waiting, no network. If it throws, the plugin is refused.
- **Options:** `Options` is read before `Load`, but saved VALUES arrive only after `Load` has returned. Read a value when you need it, through `IPluginManager.GetContainer(this).OptionContainer.Get<T>("name")`. Never in `Load` or the constructor.
- **`Unload` undoes everything:** listeners, menu button, timers, tasks, page. It must survive being called twice, or after a failed `Load`.

## Threads (where most plugins break)
- **UI thread:** a game read there gets NO answer and returns null, 0 or false. Never read or drive the game in a click handler or view. Use `Task.Run`, then `Dispatcher.UIThread.Post` to show the result.
- **Message handlers run on the game's thread:** count or note something, hand the rest to a task, and return at once. Never sleep, wait or call the game inside one.
- **Every task, timer callback and `async void` needs its own try/catch.** An error that escapes can close the whole app. Log with `Trace.WriteLine("[PluginName] ...")`.
- Loops: `CancellationToken`, at least 250 ms between rounds, stop in `Unload`. Hidden army clients run slowly, so never assume that something is done after a fixed time. Wait for the state, with a limit.

## Events
Do NOT use `bot.Events`. It works only while a script runs, and MVS clears it when the script stops. Use `StrongReferenceMessenger.Default.Register<TMe, TMessage, int>(this, (int)MessageChannels.GameEvents, ...)` with the records in `Skua.Core.Messaging`, such as `LoginMessage`, `LogoutMessage`, `MapChangedMessage`, `CellChangedMessage`, `MonsterKilledMessage`, `PlayerDeathMessage`, `QuestAcceptedMessage`, `QuestTurninMessage`, `ItemDroppedMessage`. `ScriptStartedMessage` and `ScriptStoppedMessage` use the channel `MessageChannels.ScriptStatus`.

## Pages
- Never create a `Window` or a dialog: that fails on Android. Open a control with `PluginWindow.Show(view, title, width, height)` from `Skua.Shared.Avalonia.Services`, on the UI thread, once. A second tap calls `Activate()`.
- Build the view in C# code, not AXAML. Phone width is about 400 units: one column, buttons at least 48 high, long text wraps, lists scroll. Set no fixed colors, so MVS's themes keep working.

## Files and several clients
- Save only under `Path.Combine(ClientFileSources.SkuaPluginsDIR, "data", "<your assembly name>")`. Create the folder first and expect a missing or broken file.
- Every army client is its own process and shares that folder: put the client's own data in its own file, and write to a temporary file first, then move it into place. Never put a character name in a log.

## Working example: start from this
It compiles against the APK's files and was loaded, used and unloaded with MVS's own plugin manager on a PC, and it loaded and counted kills in MVS 2.5 on a phone. Keep its structure and replace the kill counter with my idea.

**KillCounter.csproj**
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AssemblyName>MyName.KillCounter</AssemblyName>
    <RootNamespace>MyName.KillCounter</RootNamespace>
    <Version>1.0.0</Version>
    <!-- The folder "assets/refs" taken out of the MVS APK -->
    <MvsRefs Condition="'$(MvsRefs)' == ''">$(MSBuildProjectDirectory)\refs</MvsRefs>
  </PropertyGroup>
  <ItemGroup>
    <MvsRef Include="Skua.Core;Skua.Core.Interfaces;Skua.Core.Models;Skua.Core.Utils;Skua.Shared.Avalonia" />
    <MvsRef Include="Avalonia;Avalonia.Base;Avalonia.Controls;Avalonia.Markup.Xaml" />
    <MvsRef Include="CommunityToolkit.Mvvm;Microsoft.Extensions.DependencyInjection.Abstractions;Newtonsoft.Json" />
    <Reference Include="@(MvsRef)">
      <HintPath>$(MvsRefs)\%(Identity).dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
```

**Plugin.cs**
```csharp
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Options;
using Skua.Shared.Avalonia.Services;

namespace MyName.KillCounter;

// The ONLY class in this DLL that implements ISkuaPlugin. No constructor work.
public sealed class Plugin : ISkuaPlugin
{
    private const string Tag = "[KillCounter]";
    private const string MenuText = "Kill Counter";

    public string Name => "Kill Counter";
    public string Author => "MyName";
    public string Description => "Counts monsters you defeat.";

    public List<IOption>? Options { get; } =
    [
        new Option<int>("logEvery", "Log every N kills", "Writes a line to the log after this many kills. 0 = never.", 10),
    ];

    private IServiceProvider? _services;
    private IPluginHelper? _helper;
    private CancellationTokenSource? _stop;
    private PluginWindow? _window;
    private TextBlock? _label;
    private int _kills;

    // Quick, no game calls, no waiting. Option values are NOT loaded yet here.
    public void Load(IServiceProvider provider, IPluginHelper helper)
    {
        _services = provider;
        _helper = helper;
        _stop = new CancellationTokenSource();
        StrongReferenceMessenger.Default.Register<Plugin, MonsterKilledMessage, int>(
            this, (int)MessageChannels.GameEvents, static (me, _) => me.OnKill());
        helper.AddMenuButton(MenuText, () => Dispatcher.UIThread.Post(ShowPage));
    }

    // Undoes everything Load and the page did. Safe to call twice, or after a failed Load.
    public void Unload()
    {
        _stop?.Cancel();
        StrongReferenceMessenger.Default.UnregisterAll(this);
        _helper?.RemoveMenuButton(MenuText);
        Dispatcher.UIThread.Post(() => { _window?.Close(); _window = null; _label = null; });
    }

    // Runs on the game's thread: count, hand the rest over, return at once.
    private void OnKill()
    {
        try
        {
            int kills = Interlocked.Increment(ref _kills);
            Dispatcher.UIThread.Post(Refresh);
            int every = Read("logEvery", 10);
            if (every > 0 && kills % every == 0)
                InBackground(bot => bot.Log($"{Tag} {kills} kills, now in {bot.Map.Name}"));
        }
        catch (Exception ex) { Trace.WriteLine($"{Tag} {ex.Message}"); }
    }

    // Everything that reads or drives the game goes through here, never on the UI thread.
    private void InBackground(Action<IScriptInterface> work)
    {
        if (_stop is not { IsCancellationRequested: false } stop || _services?.GetService<IScriptInterface>() is not { } bot)
            return;
        _ = Task.Run(() =>
        {
            try { if (bot.Player.LoggedIn) work(bot); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Trace.WriteLine($"{Tag} {ex.Message}"); }
        }, stop.Token);
    }

    // Asked for each time, so a change by the player counts at once.
    private int Read(string option, int fallback)
    {
        try { return _services?.GetService<IPluginManager>()?.GetContainer(this) is { } mine ? mine.OptionContainer.Get<int>(option) : fallback; }
        catch { return fallback; }
    }

    private void ShowPage()
    {
        try
        {
            if (_window is not null) { _window.Activate(); return; }
            _label = new TextBlock { FontSize = 22, TextWrapping = TextWrapping.Wrap };
            Button reset = new() { Content = "Reset", MinHeight = 48, MinWidth = 120 };
            reset.Click += (_, _) => { Interlocked.Exchange(ref _kills, 0); Refresh(); };
            StackPanel view = new() { Margin = new Thickness(16), Spacing = 12, Children = { _label, reset } };
            _window = PluginWindow.Show(view, MenuText, 360, 240);
            _window.Closed += (_, _) => { _window = null; _label = null; };
            Refresh();
        }
        catch (Exception ex) { _window = null; Trace.WriteLine($"{Tag} page: {ex.Message}"); }
    }

    private void Refresh() { if (_label is { } label) label.Text = $"Monsters defeated: {Volatile.Read(ref _kills)}"; }
}
```

## Build
```
dotnet build -c Release
```
Put `assets/refs` from the APK in a folder `refs` next to the .csproj first. The result is one DLL in `bin/Release/net10.0`.

## Before you answer, check each line and show me the list with yes or no
1. It builds with 0 errors and 0 warnings. If you cannot build it yourself, say so plainly and do not claim that it works.
2. One `ISkuaPlugin` class; nothing but registering in `Load`; no option value read there.
3. No game read or action on the UI thread or inside a message handler.
4. Every task, timer and handler catches its own errors.
5. `Unload` removes everything and can run twice.
6. No `bot.Events`, no `Window`, no extra DLL, no private members, no passwords, no changed settings.
7. Every type and member you used exists in the reference DLLs.

## Give me
1. All files in full, no "rest unchanged".
2. How to add it: copy the DLL to the phone, open MVS, Menu, Manage Plugins, tap **Load...** and pick the DLL. Tell me two things: **MVS on the phone does not start added plugins by itself, so it must be added again after each start and in each army client that needs it**, and after I rebuild it, MVS must be closed and opened before adding the new file.
3. A short test: what to tap, what I should see, and what to look for after a map change, after stopping a script, after a relogin, and after removing the plugin.
4. What you are not sure about.
