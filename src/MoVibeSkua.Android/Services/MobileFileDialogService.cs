using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.DependencyInjection;
using MoVibeSkua.Android.Platform;
using MoVibeSkua.Android.Views;
using Skua.Core.Interfaces;
using Skua.Core.Models;
using Skua.Core.Models.GitHub;
using Skua.Core.Scripts;
namespace MoVibeSkua.Android.Services;
public class MobileFileDialogService : IFileDialogService
{
private static string ImportDirectory => Path.Combine(ClientFileSources.SkuaDIR, "Imported");
public static string ExportDirectory
{
get
{
string? external = global::Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath;
string dir = Path.Combine(external ?? ClientFileSources.SkuaDIR, "Exports");
Directory.CreateDirectory(dir);
return dir;
}
}
public string? OpenFile() => PickFiles(false)?.FirstOrDefault();
public string? OpenFile(string filters) => IsScriptFilter(filters) ? OpenScript() : OpenFile();
public string? OpenFile(string initialDirectory, string filters) => OpenFile(filters);
private static bool IsScriptFilter(string filters) => filters.Contains("*.cs", StringComparison.OrdinalIgnoreCase);
private const int MaxBundleFiles = 500;
private const long MaxBundleBytes = 50L * 1024 * 1024;
private static readonly string[] BundleExtensions = { ".cs", ".json", ".txt", ".md", ".xml", ".csv" };
private static string? OpenScript()
{
string staging = Path.Combine(ImportDirectory, ".staging-" + Guid.NewGuid().ToString("N")[..8]);
try
{
List<string>? picked = PickFiles(true, staging);
if (picked is null || picked.Count == 0)
return null;
List<string> zips = picked.Where(f => f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)).ToList();
List<string> loose = picked.Except(zips).ToList();
if (zips.Count == 0 && loose.Count == 1)
{
string single = Path.Combine(ImportDirectory, Path.GetFileName(loose[0]));
File.Move(loose[0], single, true);
return single;
}
string bundleName = SafeName((zips.Count > 0 ? ZipRootName(zips[0]) : null) ?? Path.GetFileNameWithoutExtension(zips.Count > 0 ? zips[0] : loose[0]));
string bundleDir = Path.Combine(ImportDirectory, bundleName);
if (Directory.Exists(bundleDir))
Directory.Delete(bundleDir, true);
Directory.CreateDirectory(bundleDir);
int skipped = 0;
foreach (string zip in zips)
skipped += ExtractZip(zip, bundleDir);
foreach (string file in loose)
File.Move(file, Path.Combine(bundleDir, Path.GetFileName(file)), true);
List<string> scripts = Directory.EnumerateFiles(bundleDir, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
if (scripts.Count == 0)
{
Directory.Delete(bundleDir, true);
Toast("No script (.cs) files in that import.");
return null;
}
if (!ConfirmTrust(bundleName, bundleDir, scripts, skipped))
{
Directory.Delete(bundleDir, true);
return null;
}
string main = PickMainScript(scripts, bundleName);
Toast($"Imported {scripts.Count} script file(s). Loaded {Path.GetFileName(main)}.");
return main;
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine("[Import] script import failed: " + ex.Message);
Toast("Could not import that: " + ex.Message);
return null;
}
finally
{
try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch { }
}
}
private static string PickMainScript(List<string> scripts, string bundleName)
{
List<string> entries = scripts.Where(f =>
{
try { return File.ReadAllText(f).Contains("ScriptMain", StringComparison.Ordinal); }
catch { return false; }
}).ToList();
if (entries.Count == 0)
entries = scripts;
return entries
.OrderBy(f => string.Equals(Path.GetFileNameWithoutExtension(f), bundleName, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
.ThenBy(f => f.Count(c => c == Path.DirectorySeparatorChar))
.ThenBy(f => f, StringComparer.OrdinalIgnoreCase)
.First();
}
private static bool ConfirmTrust(string name, string dir, List<string> scripts, int skipped)
{
List<ScriptTrust.Finding> findings = new();
try
{
IGetScriptsService? repo = Ioc.Default.GetService<IGetScriptsService>();
findings = ScriptTrust.Check(scripts, repo is null ? null : ScriptInfo.Snapshot(repo.Scripts));
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine("[Import] trust check failed: " + ex.Message);
}
int total = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Count();
StringBuilder text = new();
text.AppendLine($"You are importing \"{name}\": {total} file(s), {scripts.Count} of them scripts.");
text.AppendLine();
foreach (string script in scripts.Take(6))
text.AppendLine("  • " + Path.GetRelativePath(dir, script));
if (scripts.Count > 6)
text.AppendLine($"  • and {scripts.Count - 6} more");
List<string> reaches = findings.SelectMany(f => f.Reaches).Distinct().ToList();
if (reaches.Count > 0)
{
text.AppendLine();
text.AppendLine("These scripts use:");
foreach (string reach in reaches)
text.AppendLine("  • " + reach);
}
if (skipped > 0)
{
text.AppendLine();
text.AppendLine($"{skipped} file(s) of other kinds were left out.");
}
text.AppendLine();
text.AppendLine("A script can do anything the app can, including reading your saved AQW logins and sending them to someone else.");
text.AppendLine();
text.Append("Do you trust the source of this import?");
IDialogService? dialogs = Ioc.Default.GetService<IDialogService>();
bool? answer = dialogs?.ShowMessageBox(text.ToString(), "Import scripts", true);
if (answer != true)
{
System.Diagnostics.Trace.WriteLine("[Import] the player did not trust the source; removed");
return false;
}
ScriptTrust.Approve(findings);
return true;
}
private static int ExtractZip(string zipPath, string destination)
{
int skipped = 0, written = 0;
long bytes = 0;
string root = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
string? wrapper = SingleRoot(zipPath);
using ZipArchive archive = ZipFile.OpenRead(zipPath);
foreach (ZipArchiveEntry entry in archive.Entries)
{
string name = entry.FullName.Replace((char)92, '/');
if (string.IsNullOrEmpty(entry.Name) || name.StartsWith("__MACOSX/", StringComparison.Ordinal))
continue;
if (wrapper is not null)
name = name[(wrapper.Length + 1)..];
if (!BundleExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()) || name.Split('/').Any(part => part == ".." || part.StartsWith('.') && part.Length > 1 && part != "."))
{
skipped++;
continue;
}
string target = Path.GetFullPath(Path.Combine(destination, name));
if (!target.StartsWith(root, StringComparison.Ordinal))
{
skipped++;
continue;
}
if (++written > MaxBundleFiles)
throw new InvalidDataException($"The zip holds more than {MaxBundleFiles} files.");
Directory.CreateDirectory(Path.GetDirectoryName(target)!);
using Stream input = entry.Open();
using FileStream output = File.Create(target);
byte[] buffer = new byte[81920];
int read;
while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
{
bytes += read;
if (bytes > MaxBundleBytes)
throw new InvalidDataException("The zip is larger than 50 MB when unpacked.");
output.Write(buffer, 0, read);
}
}
return skipped;
}
private static string? ZipRootName(string zipPath)
{
string? root = SingleRoot(zipPath);
if (root is null)
return null;
foreach (string suffix in new[] { "-main", "-master" })
{
if (root.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && root.Length > suffix.Length)
return root[..^suffix.Length];
}
return root;
}
private static string? SingleRoot(string zipPath)
{
using ZipArchive archive = ZipFile.OpenRead(zipPath);
string? root = null;
foreach (ZipArchiveEntry entry in archive.Entries)
{
string name = entry.FullName.Replace((char)92, '/');
if (name.StartsWith("__MACOSX/", StringComparison.Ordinal) || string.IsNullOrEmpty(entry.Name))
continue;
int slash = name.IndexOf('/');
if (slash <= 0)
return null;
string first = name[..slash];
if (root is not null && !string.Equals(root, first, StringComparison.Ordinal))
return null;
root = first;
}
return root;
}
private static string SafeName(string name)
{
string clean = new(name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ' ' or '.' ? c : '_').ToArray());
clean = clean.Trim(' ', '.');
return string.IsNullOrEmpty(clean) ? "import-" + Guid.NewGuid().ToString("N")[..6] : clean;
}
private static void Toast(string message)
{
global::Android.App.Application.SynchronizationContext.Post(_ =>
global::Android.Widget.Toast.MakeText(global::Android.App.Application.Context, message, global::Android.Widget.ToastLength.Long)?.Show(), null);
}
public string? OpenFolder() => ImportFolder();
public string? OpenFolder(string initialDirectory) => ImportFolder();
public Task<string?> OpenFolderAsync() => Task.Run(ImportFolder);
public Task<string?> OpenFolderAsync(string initialDirectory) => Task.Run(ImportFolder);
public IEnumerable<string>? OpenText()
{
string? path = OpenFile();
return path is null ? null : File.ReadAllLines(path);
}
public string? Save() => Save("Text|*.txt");
public string? Save(string filters) => Save(ExportDirectory, filters);
public string? Save(string initialDirectory, string filters)
{
string ext = ExtensionFromFilter(filters);
string path = Path.Combine(ExportDirectory, $"skua-{DateTime.Now:yyyyMMdd-HHmmss}{ext}");
Notify(path);
return path;
}
public void SaveText(string contents)
{
string? path = Save();
if (path is not null)
File.WriteAllText(path, contents);
}
public void SaveText(IEnumerable<string> contents)
{
string? path = Save();
if (path is not null)
File.WriteAllLines(path, contents);
}
private static string? ImportFolder()
{
List<string>? files = PickFiles(true);
if (files is null || files.Count == 0)
return null;
return Path.GetDirectoryName(files[0]);
}
private static List<string>? PickFiles(bool multiple, string? directory = null)
{
directory ??= ImportDirectory;
TopLevel? top = Platform.ArmyShell.Shell() is { } shell ? TopLevel.GetTopLevel(shell) : null;
if (top is null)
return null;
return Modal.Await(async () =>
{
IReadOnlyList<IStorageFile> picked = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
{
AllowMultiple = multiple,
Title = multiple ? "Choose files to import" : "Choose a file"
});
if (picked.Count == 0)
return null;
Directory.CreateDirectory(directory);
List<string> paths = new();
foreach (IStorageFile file in picked)
{
string name = Path.GetFileName((file.Name ?? string.Empty).Replace((char)92, '/'));
if (string.IsNullOrWhiteSpace(name) || name is "." or "..")
name = "imported-" + Guid.NewGuid().ToString("N")[..8];
string destination = Path.Combine(directory, name);
await using Stream input = await file.OpenReadAsync();
await using FileStream output = File.Create(destination);
await input.CopyToAsync(output);
paths.Add(destination);
}
return paths;
});
}
private static string ExtensionFromFilter(string filters)
{
int star = filters.IndexOf("*.", StringComparison.Ordinal);
if (star < 0)
return ".txt";
string ext = new(filters[(star + 1)..].TakeWhile(c => c != ';' && c != '|' && c != ')').ToArray());
return ext == ".*" || ext.Length < 2 ? ".txt" : ext;
}
private static void Notify(string path)
{
global::Android.App.Application.SynchronizationContext.Post(_ =>
global::Android.Widget.Toast.MakeText(global::Android.App.Application.Context, $"Saved: {System.IO.Path.GetFileName(path)}", global::Android.Widget.ToastLength.Long)?.Show(), null);
}
}
