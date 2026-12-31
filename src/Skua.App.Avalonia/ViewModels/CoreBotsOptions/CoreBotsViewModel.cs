using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Skua.Core.Interfaces;
using Skua.Core.Models;
using Skua.Shared.Avalonia.ViewModels;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Skua.App.Avalonia.ViewModels.CoreBotsOptions;
public partial class CoreBotsViewModel : BotControlViewModelBase
{
public CoreBotsViewModel(List<TabItemViewModel> tabs, IScriptPlayer player, IDialogService dialogService)
: base("CoreBots Options", 800, 608)
{
CoreBotsTabs = tabs;
_selectedTab = CoreBotsTabs[0];
_player = player;
_dialogService = dialogService;
RoomOptionsUpdated += OnRoomOptionsUpdated;
}
private void OnRoomOptionsUpdated(string cboName) => _readValues.Remove(cboName);
protected override void OnActivated()
{
_ = LoadSafeAsync();
}
private async Task LoadSafeAsync()
{
try
{
await LoadInternalAsync(showDialog: false);
}
catch (Exception ex)
{
Trace.WriteLine($"[CoreBots] load failed: {ex.Message}");
}
}
protected override void OnDeactivated()
{
if (!string.IsNullOrEmpty(_cachedUsername))
{
SaveToDisk(_cachedUsername, _cachedCboName, showDialog: false);
}
base.OnDeactivated();
}
private readonly IScriptPlayer _player;
private readonly IDialogService _dialogService;
private Dictionary<string, Dictionary<string, string>> _readValues = new();
private string _cachedUsername = string.Empty;
private string _cachedCboName = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(IsOptionsTabSelected))]
private TabItemViewModel _selectedTab;
public CBOptionsViewModel? OptionsTab => CoreBotsTabs.Select(t => t.Content).OfType<CBOptionsViewModel>().FirstOrDefault();
public bool IsOptionsTabSelected => SelectedTab?.Content is CBOptionsViewModel;
[ObservableProperty]
private string _currentPlayer = string.Empty;
public List<TabItemViewModel> CoreBotsTabs { get; }
[RelayCommand]
private Task SaveAsync() => SaveInternalAsync(showDialog: true);
private async Task SaveInternalAsync(bool showDialog)
{
(string username, string cboName) = await Task.Run(ReadPlayerIdentityFromGame);
_cachedUsername = username;
_cachedCboName = cboName;
if (string.IsNullOrEmpty(username))
{
if (showDialog)
{
_dialogService.ShowMessageBox("Login first so that we can fetch your username for the save file", "Save");
CurrentPlayer = string.Empty;
}
return;
}
CurrentPlayer = username;
SaveToDisk(username, cboName, showDialog);
}
private void SaveToDisk(string username, string name, bool showDialog)
{
if (string.IsNullOrEmpty(username))
return;
if (string.IsNullOrEmpty(name))
name = username.ToLowerInvariant();
StringBuilder bob = new();
foreach (TabItemViewModel tab in CoreBotsTabs)
{
if (tab.Content is IManageCBOptions cbo)
cbo.Save(bob);
}
string optionsDir = ClientFileSources.SkuaOptionsDIR;
if (!Directory.Exists(optionsDir))
Directory.CreateDirectory(optionsDir);
string filePath = CboPath(name);
File.WriteAllText(filePath, bob.ToString());
Dictionary<string, string> saved = ReadValues(File.ReadAllLines(filePath));
_readValues[name] = saved;
SyncLiveScriptRoomOptions(saved);
if (showDialog)
{
_dialogService.ShowMessageBox($@"Saved to \options\CBO_Storage({name}).txt", "Save Successful!");
}
}
private static void SyncLiveScriptRoomOptions(Dictionary<string, string> saved)
{
IScriptOption? scriptOpt = Ioc.Default.GetService<IScriptOption>();
if (scriptOpt is null)
return;
if (saved.TryGetValue("PrivateRooms", out string? privRaw) && bool.TryParse(privRaw, out bool priv))
scriptOpt.PrivateRooms = priv;
if (saved.TryGetValue("PrivateRoomNr", out string? nrRaw) && int.TryParse(nrRaw, out int nr))
scriptOpt.PrivateNumber = nr;
}
private static event Action<string>? RoomOptionsUpdated;
public static bool TryUpdateRoomOptionsOnDisk(bool? privateRooms, int? privateRoomNr)
{
try
{
IScriptPlayer? player = Ioc.Default.GetService<IScriptPlayer>();
string username = string.Empty;
try { username = player?.Username ?? string.Empty; } catch { }
if (string.IsNullOrWhiteSpace(username))
return false;
string cboName = string.Empty;
try
{
string? raw = Ioc.Default.GetService<IFlashUtil>()?.GetGameObject("sfc.myUserName");
if (!string.IsNullOrEmpty(raw) && raw.Length > 2 && raw[0] == '"')
cboName = raw[1..^1];
}
catch { }
if (string.IsNullOrWhiteSpace(cboName))
cboName = username.ToLowerInvariant();
string dir = ClientFileSources.SkuaOptionsDIR;
Directory.CreateDirectory(dir);
string path = CboPath(cboName);
List<string> lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
if (privateRooms.HasValue)
SetOrAddLine(lines, "PrivateRooms", privateRooms.Value.ToString());
if (privateRoomNr.HasValue)
SetOrAddLine(lines, "PrivateRoomNr", privateRoomNr.Value.ToString());
File.WriteAllLines(path, lines);
RoomOptionsUpdated?.Invoke(cboName);
return true;
}
catch (Exception ex)
{
Trace.WriteLine($"[CoreBots] room sync failed: {ex.Message}");
return false;
}
}
private static void SetOrAddLine(List<string> lines, string key, string value)
{
string prefix = key + ":";
for (int i = 0; i < lines.Count; i++)
{
if (lines[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
{
lines[i] = $"{key}: {value}";
return;
}
}
lines.Add($"{key}: {value}");
}
[RelayCommand]
private Task LoadAsync() => LoadInternalAsync(showDialog: true);
private async Task LoadInternalAsync(bool showDialog)
{
(string username, string name) = await Task.Run(ReadPlayerIdentityFromGame);
_cachedUsername = username;
_cachedCboName = name;
if (string.IsNullOrEmpty(username))
{
if (showDialog)
_dialogService.ShowMessageBox("Login first so that we can fetch your username to load the options file.", "Load");
CurrentPlayer = string.Empty;
return;
}
CurrentPlayer = username;
await RefreshLoadoutFromGameAsync();
if (_readValues.TryGetValue(name, out Dictionary<string, string>? cached))
{
SetValues(cached);
return;
}
string filePath = CboPath(name);
if (!File.Exists(filePath) && Directory.Exists(ClientFileSources.LegacySkuaDIR))
{
string legacyPath = Path.Combine(ClientFileSources.LegacySkuaDIR, "options", $"CBO_Storage({name}).txt");
if (File.Exists(legacyPath))
filePath = legacyPath;
}
if (!File.Exists(filePath))
return;
Dictionary<string, string> optionsDict = ReadValues(File.ReadAllLines(filePath));
SetValues(optionsDict);
_readValues[name] = optionsDict;
}
private (string Username, string CboName) ReadPlayerIdentityFromGame()
{
string username = string.Empty;
try { username = _player.Username ?? string.Empty; } catch { }
if (string.IsNullOrEmpty(username))
return (string.Empty, string.Empty);
string cboName = string.Empty;
try
{
string? raw = Ioc.Default.GetService<IFlashUtil>()?.GetGameObject("sfc.myUserName");
if (!string.IsNullOrEmpty(raw) && raw.Length > 2 && raw[0] == '"')
cboName = raw[1..^1];
}
catch { }
if (string.IsNullOrEmpty(cboName))
cboName = username.ToLowerInvariant();
return (username, cboName);
}
private static string CboPath(string name)
{
string dir = ClientFileSources.SkuaOptionsDIR;
string path = Path.Combine(dir, $"CBO_Storage({name}).txt");
try
{
if (!File.Exists(path) && Directory.Exists(dir))
{
string? other = Directory.GetFiles(dir, "CBO_Storage(*).txt")
.FirstOrDefault(f => string.Equals(Path.GetFileName(f), Path.GetFileName(path), StringComparison.OrdinalIgnoreCase));
if (other is not null)
File.Move(other, path);
}
}
catch { }
return path;
}
[RelayCommand]
private async Task ImportAsync()
{
(string username, string name) = await Task.Run(ReadPlayerIdentityFromGame);
_cachedUsername = username;
_cachedCboName = name;
if (string.IsNullOrEmpty(username))
{
_dialogService.ShowMessageBox("Login first, so the options are saved for this account.", "Import");
return;
}
string? path = Ioc.Default.GetService<IFileDialogService>()?.OpenFile("Text|*.txt");
if (string.IsNullOrEmpty(path) || !File.Exists(path))
return;
string[] lines = File.ReadAllLines(path);
if (!lines.Any(l => l.StartsWith("SoloClassSelect:") || l.StartsWith("FarmClassSelect:") || l.StartsWith("PrivateRooms:")))
{
_dialogService.ShowMessageBox("That file isn't a CoreBots options file (CBO_Storage(name).txt).", "Import");
return;
}
string target = CboPath(name);
Directory.CreateDirectory(Path.GetDirectoryName(target)!);
File.WriteAllLines(target, lines);
_readValues.Remove(name);
await LoadInternalAsync(showDialog: false);
_dialogService.ShowMessageBox($"Imported {lines.Length} settings as CBO_Storage({name}).txt. Scripts use them from now on.", "Import");
}
[RelayCommand]
private async Task LoadCharacterAsync()
{
(string username, string name) = await Task.Run(ReadPlayerIdentityFromGame);
_cachedUsername = username;
_cachedCboName = name;
if (string.IsNullOrEmpty(username))
{
_dialogService.ShowMessageBox("Login first so that we can read your character's classes and equipment.", "Load Character");
return;
}
CurrentPlayer = username;
StringBuilder current = new();
foreach (TabItemViewModel tab in CoreBotsTabs)
{
if (tab.Content is IManageCBOptions cbo)
cbo.Save(current);
}
Dictionary<string, string> selections = ReadValues(current.ToString().Split(Environment.NewLine));
await RefreshLoadoutFromGameAsync();
SetValues(selections);
}
private async Task RefreshLoadoutFromGameAsync()
{
foreach (TabItemViewModel tab in CoreBotsTabs)
{
if (tab.Content is CBOLoadoutViewModel loadout)
{
await loadout.ClassSelectViewModel.EnsureClassesLoadedAsync();
await loadout.ClassEquipmentViewModel.EnsureInventoryLoadedAsync();
}
else if (tab.Content is CBOClassSelectViewModel classSelect)
{
await classSelect.EnsureClassesLoadedAsync();
}
else if (tab.Content is CBOClassEquipmentViewModel equipment)
{
await equipment.EnsureInventoryLoadedAsync();
}
}
}
private Dictionary<string, string> ReadValues(IEnumerable<string> lines)
{
Dictionary<string, string> optionsDict = new();
foreach (string option in lines)
{
ReadOnlySpan<string> value = option.Split(_separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (value.Length == 2)
optionsDict.Add(value[0], value[1]);
}
return optionsDict;
}
private void SetValues(Dictionary<string, string> options)
{
foreach (TabItemViewModel tab in CoreBotsTabs)
{
if (tab.Content is IManageCBOptions setable)
setable.SetValues(options);
}
}
private readonly char _separator = ':';
}
internal interface IManageCBOptions
{
StringBuilder Save(StringBuilder builder);
void SetValues(Dictionary<string, string> values);
}
