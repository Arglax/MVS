using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Flash.Ruffle;
namespace MoVibeSkua.Android.Platform;
public static class ArmyGlobal
{
public sealed class Settings
{
public long Rev { get; set; }
public bool On { get; set; }
public bool? AnimationsOff { get; set; }
public bool? FreeHiddenGraphics { get; set; }
public int? TargetFps { get; set; }
public string? Dpr { get; set; }
public string? Quality { get; set; }
public string? Filter { get; set; }
}
private static readonly string[] AnimationOptions =
{
"Disable Monster Animations", "Disable Skill Animations", "Disable Weapon Animations"
};
private static readonly object Gate = new();
private static Timer? _timer;
private static long _appliedRev = -1;
private static DateTime _lastFileWriteUtc = DateTime.MinValue;
private static int _applying;
private static bool _animationsPending;
private static string PathOf => Path.Combine(global::Android.App.Application.Context.FilesDir!.AbsolutePath, "army", "global.json");
public static bool Applying => Volatile.Read(ref _applying) != 0;
public static Settings Load()
{
try
{
string path = PathOf;
if (File.Exists(path))
{
string text = File.ReadAllText(path);
if (!string.IsNullOrWhiteSpace(text))
return JsonSerializer.Deserialize<Settings>(text) ?? new Settings();
}
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyGlobal] read failed: {ex.Message}");
}
return new Settings();
}
public static void Update(Action<Settings> change)
{
lock (Gate)
{
Settings next = Load();
change(next);
next.Rev = DateTime.UtcNow.Ticks;
try
{
string path = PathOf;
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
string temp = path + "." + Environment.ProcessId + ".tmp";
File.WriteAllText(temp, JsonSerializer.Serialize(next));
File.Move(temp, path, true);
_appliedRev = next.Rev;
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyGlobal] write failed: {ex.Message}");
return;
}
_animationsPending = true;
}
_ = ThreadPool.QueueUserWorkItem(_ => ApplyAnimations());
}
public static bool IsOn => Load().On;
public static bool? AnimationsOff => Load().AnimationsOff;
public static void SetAnimationsOff(bool off) => Update(s => s.AnimationsOff = off);
public static bool FreeHiddenGraphics => Load().FreeHiddenGraphics != false;
public static void SetFreeHiddenGraphics(bool on) => Update(s => s.FreeHiddenGraphics = on);
public static void SetSameForAll(bool on, ViewModels.GraphicsViewModel graphics)
{
Update(s =>
{
s.On = on;
if (on)
Capture(s, graphics);
});
}
public static void Capture(Settings s, ViewModels.GraphicsViewModel g)
{
s.Dpr = g.Resolution?.Value;
s.Quality = g.AntiAlias?.Value;
s.Filter = g.ColourStyle?.Value;
s.TargetFps = int.TryParse(g.TargetFps?.Value, out int fps) ? fps : null;
}
public static void GraphicsChanged(ViewModels.GraphicsViewModel g)
{
if (Applying)
return;
Settings now = Load();
if (!now.On)
return;
Update(s => Capture(s, g));
}
public static void Start()
{
if (_timer is not null)
return;
_timer = new Timer(_ => Tick(), null, TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(4));
}
public static void OnLogin()
{
_animationsPending = true;
_ = System.Threading.Tasks.Task.Delay(4000).ContinueWith(_ => ApplyAnimations());
}
private static void Tick()
{
try
{
string path = PathOf;
if (!File.Exists(path))
return;
DateTime writeUtc = File.GetLastWriteTimeUtc(path);
if (writeUtc == _lastFileWriteUtc)
return;
_lastFileWriteUtc = writeUtc;
Settings s = Load();
if (s.Rev == 0 || s.Rev == _appliedRev)
return;
_appliedRev = s.Rev;
_animationsPending = true;
if (s.On)
{
Dispatcher.UIThread.Post(() =>
{
Interlocked.Exchange(ref _applying, 1);
try { Ioc.Default.GetService<ViewModels.GraphicsViewModel>()?.ApplyGlobal(s); }
catch (Exception ex) { Trace.WriteLine($"[ArmyGlobal] graphics apply failed: {ex.Message}"); }
finally { Interlocked.Exchange(ref _applying, 0); }
});
}
ApplyAnimations();
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyGlobal] tick failed: {ex.Message}");
}
}
private static void ApplyAnimations()
{
try
{
if (!_animationsPending)
return;
bool? off = Load().AnimationsOff;
if (off is null)
{
_animationsPending = false;
return;
}
RuffleFlashUtil? flash = Ioc.Default.GetService<RuffleFlashUtil>();
string? json = flash?.Call("mvsGameOptions");
if (flash is null || string.IsNullOrEmpty(json))
return;
json = json.Trim();
if (json.StartsWith('"'))
json = JsonSerializer.Deserialize<string>(json) ?? "";
using JsonDocument doc = JsonDocument.Parse(json);
if (doc.RootElement.ValueKind != JsonValueKind.Object
|| !doc.RootElement.TryGetProperty("rows", out JsonElement rows)
|| rows.ValueKind != JsonValueKind.Array)
return;
foreach (JsonElement row in rows.EnumerateArray())
{
string name = row.TryGetProperty("n", out JsonElement n) ? n.GetString() ?? "" : "";
if (Array.IndexOf(AnimationOptions, name) < 0)
continue;
bool isOn = row.TryGetProperty("on", out JsonElement on) && on.ValueKind == JsonValueKind.True;
if (isOn != off.Value)
flash.Call("mvsGameOption", name);
}
_animationsPending = false;
Trace.WriteLine($"[ArmyGlobal] animations {(off.Value ? "off" : "on")}");
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyGlobal] animations failed: {ex.Message}");
}
}
}
