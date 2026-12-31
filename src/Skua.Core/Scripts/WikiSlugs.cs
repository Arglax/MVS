using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace Skua.Core.Scripts;
public static class WikiSlugs
{
private const string Resource = "WikiSlugs.wiki-slugs.json.gz";
private static readonly string[] Prefixes = { "https://aqwwiki.wikidot.com/", "http://aqwwiki.wikidot.com/" };
private static readonly Regex SlugShape = new("^[a-z0-9-]+(:[a-z0-9-]+)?$", RegexOptions.Compiled);
private static readonly Regex CategoryShape = new(@"^([A-Za-z0-9_-]+):(?=\S)", RegexOptions.Compiled);
private static readonly Regex NonSlug = new("[^a-z0-9]+", RegexOptions.Compiled);
private static readonly Lazy<IReadOnlyDictionary<string, string>> _map = new(Load);
public static string Canonicalize(string url)
{
string? prefix = Prefixes.FirstOrDefault(p => url.StartsWith(p, StringComparison.OrdinalIgnoreCase));
if (prefix is null)
return url;
string path = url.Substring(prefix.Length);
if (path.Length == 0 || path.Contains('/'))
return url;
try
{
string name = Uri.UnescapeDataString(path).Trim();
string slug = ToSlug(name);
return slug.Length == 0 ? url : "https://aqwwiki.wikidot.com/" + slug;
}
catch (Exception ex) when (ex is UriFormatException or ArgumentException)
{
Trace.WriteLine($"[WikiSlugs] could not canonicalize '{url}': {ex.Message}");
return url;
}
}
public static string ToSlug(string name)
{
string trimmed = name.Trim().Replace('\u2019', '\'').Replace('\u2018', '\'').Replace('\u02BC', '\'');
if (SlugShape.IsMatch(trimmed))
return trimmed;
if (_map.Value.TryGetValue(Normalize(trimmed), out string? known))
return known;
string category = string.Empty;
string rest = trimmed;
Match m = CategoryShape.Match(trimmed);
if (m.Success)
{
category = m.Groups[1].Value.ToLowerInvariant() + ":";
rest = trimmed.Substring(m.Length);
}
return category + NonSlug.Replace(rest.ToLowerInvariant(), "-").Trim('-');
}
private static string Normalize(string name)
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
private static IReadOnlyDictionary<string, string> Load()
{
Dictionary<string, string> result = new(StringComparer.Ordinal);
try
{
using Stream? raw = typeof(WikiSlugs).Assembly.GetManifestResourceStream(Resource);
if (raw is null)
{
Trace.WriteLine($"[WikiSlugs] resource '{Resource}' not found; using the Wikidot rule only.");
return result;
}
using GZipStream gzip = new(raw, CompressionMode.Decompress);
if (JsonNode.Parse(gzip) is JsonObject root)
{
foreach (KeyValuePair<string, JsonNode?> entry in root)
{
if (entry.Value is JsonValue v && v.TryGetValue(out string? slug) && !string.IsNullOrEmpty(slug))
result[Normalize(entry.Key)] = slug;
}
}
}
catch (Exception ex)
{
Trace.WriteLine($"[WikiSlugs] failed to load '{Resource}': {ex.Message}; using the Wikidot rule only.");
}
return result;
}
}
