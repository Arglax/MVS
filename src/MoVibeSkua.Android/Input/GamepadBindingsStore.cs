using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Input;
public static class GamepadBindingsStore
{
private static readonly JsonSerializerOptions JsonOptions = new()
{
WriteIndented = true,
PropertyNameCaseInsensitive = true,
};
private static readonly object Gate = new();
public static string DefaultConfigPath
=> Path.Combine(global::Android.App.Application.Context.FilesDir!.AbsolutePath, "gamepad_config.json");
public static GamepadConfig Load(string? path, out DateTime lastWriteUtc)
{
string file = path ?? DefaultConfigPath;
lock (Gate)
{
lastWriteUtc = DateTime.MinValue;
try
{
if (File.Exists(file))
{
lastWriteUtc = File.GetLastWriteTimeUtc(file);
string raw = File.ReadAllText(file);
GamepadConfig? parsed = Deserialize(raw);
if (parsed is not null)
return parsed;
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] config load failed, using defaults: {ex.Message}");
}
return GamepadCatalog.CreatePreset(GamepadCatalog.PresetActionRpg);
}
}
public static DateTime Save(GamepadConfig config, string? path = null)
{
string file = path ?? DefaultConfigPath;
GamepadConfig clean = Sanitize(config);
string json = Serialize(clean);
lock (Gate)
{
try
{
string? dir = Path.GetDirectoryName(file);
if (!string.IsNullOrEmpty(dir))
Directory.CreateDirectory(dir);
string temp = $"{file}.{Environment.ProcessId}.tmp";
File.WriteAllText(temp, json);
File.Move(temp, file, true);
return File.GetLastWriteTimeUtc(file);
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] config save failed: {ex.Message}");
return DateTime.UtcNow;
}
}
}
public static string Serialize(GamepadConfig config)
=> JsonSerializer.Serialize(Sanitize(config), JsonOptions);
public static GamepadConfig? Deserialize(string json)
{
if (string.IsNullOrWhiteSpace(json))
return null;
GamepadConfig? parsed = JsonSerializer.Deserialize<GamepadConfig>(json, JsonOptions);
return parsed is null ? null : Sanitize(parsed);
}
private const string SharePrefix = "MVSPAD1.";
public static string ToShareCode(GamepadConfig config)
{
byte[] raw = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Sanitize(config)));
using MemoryStream packed = new();
using (System.IO.Compression.DeflateStream z = new(packed, System.IO.Compression.CompressionLevel.SmallestSize, leaveOpen: true))
z.Write(raw, 0, raw.Length);
return SharePrefix + Convert.ToBase64String(packed.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
public static GamepadConfig? FromShareText(string? text, out string problem)
{
problem = string.Empty;
string t = (text ?? string.Empty).Trim();
if (t.Length == 0)
{
problem = "There is no mapping there.";
return null;
}
if (t.Length > 60000)
{
problem = "That text is too long to be a controller mapping.";
return null;
}
try
{
int at = t.IndexOf(SharePrefix, StringComparison.Ordinal);
if (at >= 0)
{
int end = at + SharePrefix.Length;
while (end < t.Length && (char.IsLetterOrDigit(t[end]) || t[end] is '-' or '_'))
end++;
string b64 = t.Substring(at + SharePrefix.Length, end - at - SharePrefix.Length).Replace('-', '+').Replace('_', '/');
b64 = b64.PadRight(b64.Length + ((4 - (b64.Length % 4)) % 4), '=');
using MemoryStream packed = new(Convert.FromBase64String(b64));
using System.IO.Compression.DeflateStream z = new(packed, System.IO.Compression.CompressionMode.Decompress);
using MemoryStream plain = new();
byte[] buffer = new byte[4096];
int n;
while ((n = z.Read(buffer, 0, buffer.Length)) > 0)
{
plain.Write(buffer, 0, n);
if (plain.Length > 200000)
{
problem = "That code does not hold a controller mapping.";
return null;
}
}
t = System.Text.Encoding.UTF8.GetString(plain.ToArray());
}
else if (!t.StartsWith('{'))
{
problem = "That is not a controller mapping. A code starts with MVSPAD1.";
return null;
}
GamepadConfig? parsed = Deserialize(t);
if (parsed is null || parsed.Bindings.Count == 0)
{
problem = "That mapping has no buttons set.";
return null;
}
return parsed;
}
catch (JsonException)
{
problem = "That mapping was made with a newer MVS, or the text is cut off. Update MVS or copy the whole code again.";
}
catch (Exception ex) when (ex is FormatException or InvalidDataException or IOException)
{
problem = "That code is cut off or changed. Copy the whole code again.";
}
return null;
}
public static string CleanName(string? name)
{
System.Text.StringBuilder sb = new();
foreach (char c in (name ?? string.Empty).Trim())
{
if (sb.Length >= 32)
break;
if (char.IsLetterOrDigit(c) || c is ' ' or '-' or '_')
sb.Append(c);
}
return sb.ToString().Trim();
}
public static GamepadConfig Sanitize(GamepadConfig config)
{
GamepadConfig copy = config.Clone();
copy.Name = CleanName(copy.Name);
copy.Deadzone = Math.Clamp(copy.Deadzone, 0.05, 0.45);
copy.TriggerThreshold = Math.Clamp(copy.TriggerThreshold, 0.15, 0.85);
copy.CursorSensitivity = Math.Clamp(copy.CursorSensitivity, 0.3, 3.0);
if (string.IsNullOrWhiteSpace(copy.PresetId))
copy.PresetId = GamepadCatalog.PresetCustom;
HashSet<GamepadInputCode> used = new();
List<GamepadAction> toRemove = new();
foreach (KeyValuePair<GamepadAction, GamepadInputCode> pair in copy.Bindings)
{
if (pair.Value == GamepadInputCode.None || !used.Add(pair.Value))
toRemove.Add(pair.Key);
}
foreach (GamepadAction key in toRemove)
copy.Bindings.Remove(key);
return copy;
}
}
