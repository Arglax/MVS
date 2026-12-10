using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using Android.Content;
using Android.Net;
using Android.OS;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.Diagnostics;
public static class StateSnapshot
{
private const string GameHost = "https://game.aq.com/game/api/data/gameversion";
private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
private static Context Ctx => global::Android.App.Application.Context;
public static async Task<(bool Ok, long Ms, string Detail)> ReachGameAsync()
{
Stopwatch watch = Stopwatch.StartNew();
try
{
using HttpRequestMessage request = new(HttpMethod.Get, GameHost);
using HttpResponseMessage response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
return (true, watch.ElapsedMilliseconds, $"answered {(int)response.StatusCode} in {watch.ElapsedMilliseconds} ms");
}
catch (Exception ex)
{
string why = ex is TaskCanceledException ? "no answer in 10 s" : ex.GetType().Name + ": " + ex.Message;
return (false, watch.ElapsedMilliseconds, why.Length > 160 ? why[..160] : why);
}
}
public static string Connection()
{
try
{
if (Ctx.GetSystemService(Context.ConnectivityService) is not ConnectivityManager manager || manager.ActiveNetwork is not { } network
|| manager.GetNetworkCapabilities(network) is not { } caps)
return "none";
List<string> parts = new();
if (caps.HasTransport(TransportType.Wifi)) parts.Add("wifi");
if (caps.HasTransport(TransportType.Cellular)) parts.Add("mobile data");
if (caps.HasTransport(TransportType.Ethernet)) parts.Add("ethernet");
if (caps.HasTransport(TransportType.Vpn)) parts.Add("vpn");
if (parts.Count == 0) parts.Add("other");
parts.Add(caps.HasCapability(NetCapability.Validated) ? "working" : "not working (Android could not reach the internet)");
parts.Add(caps.HasCapability(NetCapability.NotMetered) ? "unmetered" : "metered");
return string.Join(", ", parts);
}
catch (Exception ex)
{
return "unknown (" + ex.GetType().Name + ")";
}
}
public static (string Text, int Major) WebView()
{
try
{
if (global::Android.Webkit.WebView.CurrentWebViewPackage is not { } package)
return ("unknown", 0);
string version = package.VersionName ?? "?";
int dot = version.IndexOf('.');
int.TryParse(dot > 0 ? version[..dot] : version, out int major);
return ($"{package.PackageName} {version}", major);
}
catch
{
return ("unknown", 0);
}
}
public static long FreeStorageMb()
{
try
{
using StatFs stat = new(Ctx.FilesDir!.AbsolutePath);
return stat.AvailableBytes / 1048576;
}
catch
{
return -1;
}
}
public static async Task<string> TextAsync()
{
List<string> lines = new();
void Add(string name, Func<string?> value)
{
try
{
if (value() is { Length: > 0 } text)
lines.Add($"[State] {name}: {text}");
}
catch (Exception ex)
{
lines.Add($"[State] {name}: not read ({ex.GetType().Name})");
}
}
(bool ok, long _, string detail) = await ReachGameAsync().ConfigureAwait(false);
Add("app", () => $"MVS {AppLog.AppVersion()}, army client {Platform.Army.Slot}, up {(SystemClock.ElapsedRealtime() - global::Android.OS.Process.StartElapsedRealtime) / 1000} s");
Add("connection", Connection);
Add("game server", () => ok ? detail : "NOT reached: " + detail);
Add("webview", () => WebView().Text);
Add("storage free", () => FreeStorageMb() + " MB");
Add("game cache", () => Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleHost>() is { } host
? $"{host.GetGameCacheSizeBytes() / 1048576.0:0.0} MB, local server port {host.Port}" : "no game host");
Add("game view", () => Controls.GameView.WebView is null ? "no WebView"
: $"WebView present{(Controls.GameView.IsParked ? ", parked" : "")}, last load reason: {Controls.GameView.LoadReason ?? "none pending"}");
Add("engine", () => $"last fps {Usage.PerfStats.LastFps}, engine memory {Usage.PerfStats.LastWasmMb} MB"
+ (Usage.PerfStats.LastFps <= 0 ? " (no frame seen yet: the game engine may not have started)" : ""));
Add("game", () =>
{
Task<string> ask = Task.Run(() =>
{
bool loggedIn = Ioc.Default.GetService<IScriptPlayer>()?.LoggedIn ?? false;
string map = loggedIn ? Ioc.Default.GetService<IScriptMap>()?.Name ?? "" : "";
return loggedIn ? $"logged in, map {(string.IsNullOrEmpty(map) ? "?" : map)}" : "not logged in";
});
return ask.Wait(3000) ? ask.Result : "the game did not answer in 3 s";
});
Add("script", () => Ioc.Default.GetService<IScriptManager>() is { } scripts ? (scripts.ScriptRunning ? "running" : "none running") : null);
Add("battery", () =>
{
int percent = Ctx.GetSystemService(Context.BatteryService) is BatteryManager battery ? battery.GetIntProperty((int)BatteryProperty.Capacity) : -1;
bool saver = Ctx.GetSystemService(Context.PowerService) is PowerManager power && power.IsPowerSaveMode;
return $"{percent}%, battery saver {(saver ? "ON" : "off")}, heat status {Services.ThermalMonitor.LastStatus}";
});
Add("memory", () => $"phone free {Usage.PerfStats.DeviceFreeMb()} MB, managed {GC.GetTotalMemory(false) / 1048576} MB");
Add("modes", () => $"headless {(Platform.Headless.Active ? "on" : "off")}, bot only {(Platform.BotControl.BotOnly ? "on" : "off")}");
return string.Join("\n", lines);
}
}
