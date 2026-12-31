using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
namespace Skua.Core.Skills;
public sealed record UltraBossInfo(
string Name,
IReadOnlyList<int> HpBands,
bool IgnoresFocus,
bool HasCounterAttack,
IReadOnlyList<string> TelegraphMessages,
IReadOnlyList<string> AuraNames);
public sealed record ConsumableInfo(string Name, string Category, int DurationSec);
public static class UltraPubData
{
private const string BossesResource = "UltraPub.ultrabosses.json.gz";
private const string ConsumablesResource = "UltraPub.consumables.json.gz";
private static readonly Lazy<IReadOnlyDictionary<string, UltraBossInfo>> _bosses = new(LoadBosses);
private static readonly Lazy<IReadOnlyDictionary<string, ConsumableInfo>> _consumables = new(LoadConsumables);
public static bool BossesLoaded => _bosses.Value.Count > 0;
public static bool ConsumablesLoaded => _consumables.Value.Count > 0;
public static bool TryGetBoss(string? name, out UltraBossInfo? boss)
{
boss = null;
if (string.IsNullOrWhiteSpace(name))
return false;
return _bosses.Value.TryGetValue(Normalize(name), out boss);
}
public static bool TryGetConsumable(string? name, out ConsumableInfo? item)
{
item = null;
if (string.IsNullOrWhiteSpace(name))
return false;
return _consumables.Value.TryGetValue(Normalize(name), out item);
}
public static string Normalize(string name)
{
StringBuilder sb = new(name.Length);
bool pendingSpace = false;
foreach (char raw in name.Trim())
{
char c = raw is '\u2019' or '\u2018' or '\u02BC' ? '\'' : raw;
if (char.IsWhiteSpace(c))
{
pendingSpace = true;
continue;
}
if (pendingSpace && sb.Length > 0)
sb.Append(' ');
pendingSpace = false;
sb.Append(char.ToLowerInvariant(c));
}
return sb.ToString();
}
private static IReadOnlyDictionary<string, UltraBossInfo> LoadBosses()
{
Dictionary<string, UltraBossInfo> result = new(StringComparer.Ordinal);
JsonObject? root = ReadResource(BossesResource);
if (root is null)
return result;
foreach (KeyValuePair<string, JsonNode?> entry in root)
{
if (entry.Value is not JsonObject boss)
continue;
try
{
int[] bands = (boss["hpBands"] as JsonArray)?
.Select(n => n?.GetValue<int>() ?? 0)
.Where(v => v is >= 1 and <= 99)
.Distinct()
.OrderByDescending(v => v)
.ToArray() ?? Array.Empty<int>();
string[] telegraphs = (boss["telegraphMessages"] as JsonArray)?
.Select(n => n?.GetValue<string>())
.Where(s => !string.IsNullOrWhiteSpace(s))
.Select(s => s!)
.ToArray() ?? Array.Empty<string>();
string[] auras = (boss["auras"] as JsonObject)?
.Select(a => a.Key)
.ToArray() ?? Array.Empty<string>();
UltraBossInfo info = new(
entry.Key,
bands,
ReadBool(boss, "ignoresFocus"),
ReadBool(boss, "hasCounterAttack"),
telegraphs,
auras);
result[Normalize(entry.Key)] = info;
}
catch (Exception ex) when (ex is InvalidOperationException or FormatException)
{
Trace.WriteLine($"[UltraPubData] skipped boss '{entry.Key}': {ex.Message}");
}
}
return result;
}
private static IReadOnlyDictionary<string, ConsumableInfo> LoadConsumables()
{
Dictionary<string, ConsumableInfo> result = new(StringComparer.Ordinal);
JsonObject? root = ReadResource(ConsumablesResource);
if (root is null)
return result;
foreach (KeyValuePair<string, JsonNode?> entry in root)
{
if (entry.Value is not JsonObject item)
continue;
try
{
string category = (item["category"] as JsonValue)?.GetValue<string>() ?? string.Empty;
int dur = (item["dur"] as JsonValue)?.GetValue<int>() ?? 0;
result[Normalize(entry.Key)] = new ConsumableInfo(entry.Key, category, dur);
}
catch (Exception ex) when (ex is InvalidOperationException or FormatException)
{
Trace.WriteLine($"[UltraPubData] skipped consumable '{entry.Key}': {ex.Message}");
}
}
return result;
}
private static bool ReadBool(JsonObject obj, string key)
{
try
{
return (obj[key] as JsonValue)?.GetValue<bool>() ?? false;
}
catch (InvalidOperationException ex)
{
Trace.WriteLine($"[UltraPubData] '{key}' is not a bool: {ex.Message}");
return false;
}
}
private static JsonObject? ReadResource(string resourceName)
{
try
{
using Stream? raw = typeof(UltraPubData).Assembly.GetManifestResourceStream(resourceName);
if (raw is null)
{
Trace.WriteLine($"[UltraPubData] resource '{resourceName}' not found; using hardcoded fallbacks.");
return null;
}
using GZipStream gzip = new(raw, CompressionMode.Decompress);
return JsonNode.Parse(gzip) as JsonObject;
}
catch (Exception ex)
{
Trace.WriteLine($"[UltraPubData] failed to load '{resourceName}': {ex.Message}; using hardcoded fallbacks.");
return null;
}
}
}
