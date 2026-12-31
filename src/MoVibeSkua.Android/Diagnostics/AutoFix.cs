using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.Diagnostics;
public static class AutoFix
{
private const int OldWebViewMajor = 109;
private const int LowStorageMb = 300;
public static bool Running { get; private set; }
public static async Task<IReadOnlyList<string>> RunAsync()
{
List<string> found = new();
List<string> done = new();
if (Running)
return new[] { "AutoFix is already running." };
Running = true;
try
{
Trace.WriteLine("[AutoFix] started");
string connection = StateSnapshot.Connection();
(bool reached, long _, string detail) = await StateSnapshot.ReachGameAsync().ConfigureAwait(false);
Trace.WriteLine($"[AutoFix] connection: {connection}; game server: {(reached ? detail : "NOT reached: " + detail)}");
if (connection == "none")
found.Add("No internet connection. Turn on Wi-Fi or mobile data: the game cannot load without it.");
else if (!reached)
found.Add("The game's server did not answer. Try another network (Wi-Fi or mobile data), and turn off any VPN, private DNS or ad blocker.");
(string webView, int major) = StateSnapshot.WebView();
Trace.WriteLine($"[AutoFix] webview: {webView}");
if (major > 0 && major < OldWebViewMajor)
found.Add($"Android System WebView is old (version {major}). Update it in the Play Store, then open MVS again.");
long freeMb = StateSnapshot.FreeStorageMb();
Trace.WriteLine($"[AutoFix] storage free: {freeMb} MB");
if (freeMb >= 0 && freeMb < LowStorageMb)
found.Add($"Only {freeMb} MB of storage is free. Free up some space: the game files need room.");
bool hadEngineError = FreezeWatch.LastEngineError is { } engineErr && DateTime.UtcNow - FreezeWatch.LastEngineErrorAt < TimeSpan.FromMinutes(15);
if (hadEngineError)
found.Add($"The game engine stopped responding ({FreezeWatch.LastEngineError}). AutoFix is reloading the game view.");
await Step("stop script", done, async () =>
{
if (Ioc.Default.GetService<IScriptManager>() is not { ScriptRunning: true } scripts)
return null;
await scripts.StopScript().ConfigureAwait(false);
return "Stopped the running script.";
}).ConfigureAwait(false);
await Step("release keys", done, () =>
{
Controls.GameView.ReleaseKeys();
return Task.FromResult<string?>(null);
}).ConfigureAwait(false);
await Step("clear cache", done, () =>
{
Skua.Flash.Ruffle.RuffleHost? host = Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleHost>();
long bytes = host?.GetGameCacheSizeBytes() ?? 0;
int files = host?.ClearGameCache() ?? 0;
Controls.GameView.ClearCache();
return Task.FromResult<string?>(files > 0
? $"Cleared the game file cache ({files} files, {bytes / 1048576.0:0.0} MB) and the WebView cache."
: "Cleared the WebView cache.");
}).ConfigureAwait(false);
await Step("free memory", done, () =>
{
GC.Collect();
GC.WaitForPendingFinalizers();
return Task.FromResult<string?>(null);
}).ConfigureAwait(false);
await Step("reload game", done, () =>
{
bool legacy = Platform.DeviceProfile.Current.IsLegacyWebView;
if (hadEngineError)
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleHost>()?.ArmCanvasFallback(sticky: legacy);
FreezeWatch.ClearLastEngineError();
Controls.GameView.Restart("AutoFix");
return Task.FromResult<string?>(hadEngineError && legacy
? "Switched graphics renderer to Canvas fallback and loaded the game again in a new game view."
: "Loaded the game again in a new game view.");
}).ConfigureAwait(false);
Trace.WriteLine($"[AutoFix] finished: {found.Count} found, {done.Count} done");
Usage.UsageTracker.Feature(found.Count > 0 ? "autoFixFound" : "autoFixClean");
}
catch (Exception ex)
{
Trace.WriteLine("[AutoFix] failed: " + ex);
done.Add("AutoFix stopped early: " + ex.Message);
}
finally
{
Running = false;
}
List<string> lines = new();
if (found.Count > 0)
{
lines.Add("FOUND");
lines.AddRange(found);
lines.Add(string.Empty);
}
lines.Add("DONE");
lines.AddRange(done);
lines.Add(string.Empty);
lines.Add("The game is loading again. The first load after this can take a minute. Then log in.");
lines.Add("Still broken? Tell us what happens in the box below and tap Report a problem.");
return lines;
}
private static async Task Step(string name, List<string> done, Func<Task<string?>> step)
{
try
{
string? result = await step().ConfigureAwait(false);
Trace.WriteLine($"[AutoFix] {name}: {result ?? "ok"}");
if (result is not null)
done.Add(result);
}
catch (Exception ex)
{
Trace.WriteLine($"[AutoFix] {name} failed: {ex.GetType().Name}: {ex.Message}");
}
}
}
