using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Android.Content;
using Skua.Core.Models;
namespace MoVibeSkua.Android.Platform;
public static class ScriptPackImport
{
private const long MaxEntryBytes = 8L * 1024 * 1024;
private const long MaxPackBytes = 64L * 1024 * 1024;
private const int MaxEntries = 4000;
private static readonly string[] AllowedExtensions = { ".cs", ".json", ".txt", ".md", ".xml", ".csv" };
public static string? ImportDirectory(Context context)
{
string? root = context.GetExternalFilesDir(null)?.AbsolutePath;
return root is null ? null : Path.Combine(root, "Import");
}
public static int ImportPending(Context context)
{
int imported = 0;
try
{
string? dir = ImportDirectory(context);
if (dir is null)
return 0;
Directory.CreateDirectory(dir);
string done = Path.Combine(dir, "Done");
foreach (string zip in Directory.GetFiles(dir, "*.zip"))
{
try
{
int files = ImportZip(zip, ClientFileSources.SkuaScriptsDIR);
Directory.CreateDirectory(done);
string target = Path.Combine(done, Path.GetFileName(zip));
if (File.Exists(target))
File.Delete(target);
File.Move(zip, target);
imported++;
Trace.WriteLine($"[ScriptPack] imported {Path.GetFileName(zip)}: {files} files");
}
catch (Exception ex)
{
Trace.WriteLine($"[ScriptPack] {Path.GetFileName(zip)} not imported: {ex.Message}");
}
}
}
catch (Exception ex)
{
Trace.WriteLine($"[ScriptPack] import failed: {ex.Message}");
}
return imported;
}
public static int ImportZip(string zipPath, string scriptsDir)
{
string root = Path.GetFullPath(scriptsDir);
Directory.CreateDirectory(root);
string rootPrefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
int written = 0;
long total = 0;
using ZipArchive archive = ZipFile.OpenRead(zipPath);
if (archive.Entries.Count > MaxEntries)
throw new InvalidDataException($"too many files ({archive.Entries.Count})");
foreach (ZipArchiveEntry entry in archive.Entries)
{
string name = entry.FullName.Replace('\\', '/').TrimStart('/');
if (name.Length == 0 || name.EndsWith('/'))
continue;
if (name.StartsWith("Scripts/", StringComparison.OrdinalIgnoreCase))
name = name["Scripts/".Length..];
if (!AllowedExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase))
continue;
if (entry.Length > MaxEntryBytes)
{
Trace.WriteLine($"[ScriptPack] skipped (too large): {name}");
continue;
}
total += entry.Length;
if (total > MaxPackBytes)
throw new InvalidDataException("pack is larger than 64 MB unpacked");
string target = Path.GetFullPath(Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar)));
if (!target.StartsWith(rootPrefix, StringComparison.Ordinal))
{
Trace.WriteLine($"[ScriptPack] skipped (outside Scripts): {entry.FullName}");
continue;
}
Directory.CreateDirectory(Path.GetDirectoryName(target)!);
entry.ExtractToFile(target, overwrite: true);
written++;
}
return written;
}
}
