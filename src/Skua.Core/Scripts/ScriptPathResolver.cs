using Skua.Core.Interfaces.Services;
using Skua.Core.Models;
using Skua.Core.Models.Scripts;
using System.Collections.Concurrent;
namespace Skua.Core.Scripts;
public sealed class ScriptPathResolver : IScriptPathResolver
{
private readonly ICustomScriptService _customScripts;
private readonly string _repositoryRoot = Canonicalize(ClientFileSources.SkuaScriptsDIR);
private readonly ConcurrentDictionary<(string? ownerFile, string specifier), ScriptPathResolution> _resolutionCache = new();
public ScriptPathResolver(ICustomScriptService customScripts)
{
_customScripts = customScripts;
}
public void ClearCache() => _resolutionCache.Clear();
private static void AddImportedPackCandidates(List<string> candidates, string? ownerFile, string subPath)
{
if (string.IsNullOrWhiteSpace(ownerFile))
return;
string imported = Canonicalize(Path.Combine(ClientFileSources.SkuaDIR, "Imported"));
string importedPrefix = imported + Path.DirectorySeparatorChar;
string owner = Canonicalize(ownerFile);
if (!owner.StartsWith(importedPrefix, StringComparison.OrdinalIgnoreCase))
return;
string rest = owner[importedPrefix.Length..];
int slash = rest.IndexOf(Path.DirectorySeparatorChar);
string packRoot = slash > 0 ? Path.Combine(imported, rest[..slash]) : imported;
AddTailCandidates(candidates, packRoot, subPath);
}
private static void AddTailCandidates(List<string> candidates, string rootDir, string subPath)
{
string tail = subPath;
while (!string.IsNullOrEmpty(tail))
{
candidates.Add(Path.Combine(rootDir, tail));
int next = tail.IndexOf(Path.DirectorySeparatorChar);
if (next < 0)
break;
tail = tail[(next + 1)..];
}
}
public ScriptPathResolution Resolve(string? ownerFile, string specifier)
{
if (string.IsNullOrWhiteSpace(specifier))
return new(null, Array.Empty<string>());
var cacheKey = (ownerFile, specifier);
if (_resolutionCache.TryGetValue(cacheKey, out var cachedResolution) &&
(cachedResolution.SelectedPath is null || File.Exists(cachedResolution.SelectedPath)))
return cachedResolution;
string normalizedSpecifier = specifier.Trim()
.Replace('\\', Path.DirectorySeparatorChar)
.Replace('/', Path.DirectorySeparatorChar);
List<string> candidates = new();
if (Path.IsPathRooted(normalizedSpecifier))
{
candidates.Add(normalizedSpecifier);
}
else if (normalizedSpecifier.StartsWith($".{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
normalizedSpecifier.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
{
AddOwnerRelativeCandidate(candidates, ownerFile, normalizedSpecifier);
}
else if (normalizedSpecifier.StartsWith($"Scripts{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
{
string subPath = normalizedSpecifier[("Scripts".Length + 1)..];
AddImportedPackCandidates(candidates, ownerFile, subPath);
candidates.Add(Path.Combine(_repositoryRoot, subPath));
int firstSlash = subPath.IndexOf(Path.DirectorySeparatorChar);
if (firstSlash > 0)
{
string folderSegment = subPath[..firstSlash];
string relativeInFolder = subPath[(firstSlash + 1)..];
candidates.Add(Path.Combine(_repositoryRoot, $"{folderSegment}-main", relativeInFolder));
candidates.Add(Path.Combine(_repositoryRoot, $"{folderSegment}-master", relativeInFolder));
if (!string.IsNullOrWhiteSpace(ownerFile))
{
string? ownerDir = Path.GetDirectoryName(Canonicalize(ownerFile));
if (!string.IsNullOrEmpty(ownerDir))
{
candidates.Add(Path.Combine(ownerDir, relativeInFolder));
string? parentDir = Path.GetDirectoryName(ownerDir);
if (!string.IsNullOrEmpty(parentDir) && !parentDir.Equals(_repositoryRoot, StringComparison.OrdinalIgnoreCase))
{
candidates.Add(Path.Combine(parentDir, relativeInFolder));
}
candidates.Add(Path.Combine(ownerDir, Path.GetFileName(subPath)));
}
}
foreach (string customRoot in _customScripts.GetSearchRoots())
{
if (Directory.Exists(customRoot))
{
candidates.Add(Path.Combine(customRoot, subPath));
candidates.Add(Path.Combine(customRoot, $"{folderSegment}-main", relativeInFolder));
candidates.Add(Path.Combine(customRoot, $"{folderSegment}-master", relativeInFolder));
AddTailCandidates(candidates, customRoot, subPath);
}
}
}
else
{
foreach (string customRoot in _customScripts.GetSearchRoots())
{
if (Directory.Exists(customRoot))
AddTailCandidates(candidates, customRoot, subPath);
}
}
AddOwnerRelativeCandidate(candidates, ownerFile, subPath);
}
else if (_customScripts.IsCustomPath(ownerFile ?? string.Empty))
{
AddImportedPackCandidates(candidates, ownerFile, normalizedSpecifier);
AddOwnerRelativeCandidate(candidates, ownerFile, normalizedSpecifier);
foreach (string customRoot in _customScripts.GetSearchRoots())
{
if (Directory.Exists(customRoot))
AddTailCandidates(candidates, customRoot, normalizedSpecifier);
}
candidates.Add(Path.Combine(_repositoryRoot, normalizedSpecifier));
}
else
{
AddImportedPackCandidates(candidates, ownerFile, normalizedSpecifier);
candidates.Add(Path.Combine(_repositoryRoot, normalizedSpecifier));
AddOwnerRelativeCandidate(candidates, ownerFile, normalizedSpecifier);
}
if (normalizedSpecifier.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
{
candidates.Add(Path.Combine(AppContext.BaseDirectory, normalizedSpecifier));
string? runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
if (!string.IsNullOrEmpty(runtimeDir))
candidates.Add(Path.Combine(runtimeDir, normalizedSpecifier));
}
List<string> existing = candidates
.Select(Canonicalize)
.Distinct(StringComparer.OrdinalIgnoreCase)
.Where(File.Exists)
.ToList();
if (existing.Count == 0)
{
existing = candidates
.Select(c => FindIgnoringCase(Canonicalize(c)))
.OfType<string>()
.Distinct(StringComparer.Ordinal)
.ToList();
}
if (existing.Count == 0 && normalizedSpecifier.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
{
string localSpec = normalizedSpecifier.StartsWith($"Scripts{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
? normalizedSpecifier[("Scripts".Length + 1)..]
: normalizedSpecifier;
existing = FindInLocalRoots(ownerFile, localSpec);
}
ScriptPathResolution resolution = new(existing.FirstOrDefault(), existing);
if (resolution.SelectedPath != null)
_resolutionCache[cacheKey] = resolution;
return resolution;
}
private static void AddOwnerRelativeCandidate(List<string> candidates, string? ownerFile, string specifier)
{
if (!string.IsNullOrWhiteSpace(ownerFile))
candidates.Add(Path.Combine(Path.GetDirectoryName(Canonicalize(ownerFile))!, specifier));
}
private static string? FindIgnoringCase(string path)
{
if (File.Exists(path))
return path;
try
{
string? root = Path.GetPathRoot(path);
if (string.IsNullOrEmpty(root))
return null;
string current = root;
string[] parts = path[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
for (int i = 0; i < parts.Length; i++)
{
bool last = i == parts.Length - 1;
string exact = Path.Combine(current, parts[i]);
if (last ? File.Exists(exact) : Directory.Exists(exact))
{
current = exact;
continue;
}
if (!Directory.Exists(current))
return null;
IEnumerable<string> entries = last ? Directory.EnumerateFiles(current) : Directory.EnumerateDirectories(current);
string? match = entries.FirstOrDefault(e => string.Equals(Path.GetFileName(e), parts[i], StringComparison.OrdinalIgnoreCase));
if (match is null)
return null;
current = match;
}
return current;
}
catch
{
return null;
}
}
private List<string> FindInLocalRoots(string? ownerFile, string specifier)
{
string targetFileName = Path.GetFileName(specifier);
if (string.IsNullOrWhiteSpace(targetFileName))
return new List<string>();
string[] specSegments = specifier.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
List<string> roots = new();
HashSet<string> seenRoots = new(StringComparer.OrdinalIgnoreCase);
void AddRoot(string? dir)
{
if (string.IsNullOrWhiteSpace(dir))
return;
string canonical = Canonicalize(dir);
if (Directory.Exists(canonical) && seenRoots.Add(canonical))
roots.Add(canonical);
}
string importedRoot = Canonicalize(Path.Combine(ClientFileSources.SkuaDIR, "Imported"));
string importedPrefix = importedRoot + Path.DirectorySeparatorChar;
if (!string.IsNullOrWhiteSpace(ownerFile))
{
string owner = Canonicalize(ownerFile);
if (owner.StartsWith(importedPrefix, StringComparison.OrdinalIgnoreCase))
{
string rest = owner[importedPrefix.Length..];
int slash = rest.IndexOf(Path.DirectorySeparatorChar);
if (slash > 0)
AddRoot(Path.Combine(importedRoot, rest[..slash]));
}
string? ownerDir = Path.GetDirectoryName(owner);
string repoPrefix = _repositoryRoot + Path.DirectorySeparatorChar;
if (!string.IsNullOrEmpty(ownerDir)
&& !ownerDir.Equals(_repositoryRoot, StringComparison.OrdinalIgnoreCase)
&& !ownerDir.StartsWith(repoPrefix, StringComparison.OrdinalIgnoreCase))
{
AddRoot(ownerDir);
}
}
foreach (string customRoot in _customScripts.GetSearchRoots())
AddRoot(customRoot);
AddRoot(importedRoot);
foreach (string root in roots)
{
List<(string Path, int SuffixMatches, int Depth)> matches = new();
try
{
foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
{
string rel = Path.GetRelativePath(root, file);
if (rel.StartsWith(".staging-", StringComparison.OrdinalIgnoreCase))
continue;
if (!string.Equals(Path.GetFileName(file), targetFileName, StringComparison.OrdinalIgnoreCase))
continue;
string[] fileSegs = rel.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
int suffixMatches = 0;
for (int i = 1; i <= Math.Min(specSegments.Length, fileSegs.Length); i++)
{
if (!string.Equals(specSegments[^i], fileSegs[^i], StringComparison.OrdinalIgnoreCase))
break;
suffixMatches++;
}
matches.Add((Canonicalize(file), suffixMatches, fileSegs.Length));
}
}
catch (IOException) { }
catch (UnauthorizedAccessException) { }
if (matches.Count > 0)
{
return matches
.OrderByDescending(m => m.SuffixMatches)
.ThenBy(m => m.Depth)
.ThenBy(m => m.Path, StringComparer.OrdinalIgnoreCase)
.Select(m => m.Path)
.Distinct(StringComparer.Ordinal)
.ToList();
}
}
return new List<string>();
}
private static string Canonicalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
