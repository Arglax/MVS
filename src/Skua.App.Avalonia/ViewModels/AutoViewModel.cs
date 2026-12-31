using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.App.Avalonia.Services;
using Skua.Core.Models;
using Skua.Core.Models.Items;
using Skua.Core.Models.Monsters;
using Skua.Core.Models.Skills;
using Skua.Core.Scripts;
using Skua.Core.Skills;
using Skua.Shared.Avalonia.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
namespace Skua.App.Avalonia.ViewModels;
public partial class AutoViewModel : BotControlViewModelBase, IDisposable
{
private CancellationTokenSource? _autoCts;
public AutoViewModel(IScriptAuto auto, IScriptInventory inventory, IAdvancedSkillContainer advancedSkills, IScriptMonster monsters, IScriptMap map)
: base("Auto Attack")
{
StrongReferenceMessenger.Default.Register<AutoViewModel, StopAutoMessage>(this, async (r, m) => await r.StopAutoAsync());
StrongReferenceMessenger.Default.Register<AutoViewModel, StartAutoAttackMessage>(this, async (r, m) => await r.StartAutoAttack());
StrongReferenceMessenger.Default.Register<AutoViewModel, StartAutoHuntMessage>(this, async (r, m) => await r.StartAutoHunt());
Auto = auto;
_inventory = inventory;
_advancedSkills = advancedSkills;
_monsters = monsters;
_map = map;
_pinned = LoadPinned();
StopAutoAsyncCommand = new AsyncRelayCommand(StopAutoAsync);
StrongReferenceMessenger.Default.Register<AutoViewModel, MapChangedMessage, int>(this, (int)MessageChannels.GameEvents,
(r, _) =>
{
r.RefreshMonstersSoon();
r.SyncEquippedClassSoon();
});
ClassRatings.FocusChanged += OnRatingFocusChanged;
if (Assist is { } assist)
assist.StateChanged += OnAssistStateChanged;
}
private UltraPubAssistService? _assist;
private UltraPubAssistService? Assist => _assist ??= Ioc.Default.GetService<UltraPubAssistService>();
private void OnAssistStateChanged()
{
global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
{
OnPropertyChanged(nameof(IsAssistRunning));
OnPropertyChanged(nameof(AssistStatus));
});
}
private void RefreshMonstersSoon()
{
_ = Task.Run(async () =>
{
await Task.Delay(1500);
global::Avalonia.Threading.Dispatcher.UIThread.Post(() => RefreshMonstersCommand.Execute(null));
});
}
private void SyncEquippedClassSoon()
{
_ = Task.Run(async () =>
{
await Task.Delay(2500);
global::Avalonia.Threading.Dispatcher.UIThread.Post(() => SyncEquippedClassCommand.Execute(null));
});
}
private void OnRatingFocusChanged(string focus)
{
global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
{
OnPropertyChanged(nameof(ClassSort));
OnPropertyChanged(nameof(FilteredClasses));
OnPropertyChanged(nameof(UseCaseHint));
OnPropertyChanged(nameof(IsUltraFocus));
ApplyPreferredMode();
});
}
private readonly IScriptInventory _inventory;
private readonly IAdvancedSkillContainer _advancedSkills;
private readonly IScriptMonster _monsters;
private readonly IScriptMap _map;
[ObservableProperty]
private ClassUseMode? _selectedClassMode;
[ObservableProperty]
private string? _selectedClassModeString;
[ObservableProperty]
private string? _manualMapIDs;
private bool _syncingEquipped;
private async void OnSelectedClassStringChanged(string? value)
{
if (_syncingEquipped)
return;
await EquipSelectedClassAsync();
}
[RelayCommand]
private async Task SyncEquippedClass()
{
string? equipped = await Task.Run(() =>
{
try
{
return _inventory.Items?.FirstOrDefault(i => i.Category == ItemCategory.Class && i.Equipped)?.Name;
}
catch
{
return null;
}
});
if (string.IsNullOrWhiteSpace(equipped))
return;
if (string.Equals(equipped, _selectedClassString, StringComparison.Ordinal))
{
RefreshModes(keepMode: true);
return;
}
_syncingEquipped = true;
try
{
SelectedClass = equipped;
}
finally
{
_syncingEquipped = false;
}
}
async partial void OnSelectedClassModeStringChanged(string? value)
{
OnPropertyChanged(nameof(ModeHelp));
await LoadSelectedClassMode();
}
public string ModeHelp => SelectedClassModeString switch
{
null or "" => _selectedClassString is null
? "Mode: Auto uses your equipped class. Classes with skill sets offer modes here."
: $"{_selectedClassString} has no skill sets, so Auto uses the generic skill order. Add modes for it in Skills.",
"Base" => "Base: the class's normal skill order. Good for most fights.",
"Atk" => "Atk: most damage, little defence. Bosses that don't hit hard.",
"Def" => "Def: survival first. Monsters that hit hard or long fights.",
"Farm" => "Farm: area skills and mana saving. Many weak monsters.",
"Solo" => "Solo: damage plus self-heal and damage reduction. Bosses alone.",
"Supp" => "Supp: buffs and heals for the team. Groups and ultras.",
"Dodge" => "Dodge: dodge and evasion skills first. Heavy single hits.",
"Ultra" => "Ultra: the skill order for ultra bosses.",
_ => $"{SelectedClassModeString}: a custom skill set from Skills."
};
private static string[] PreferredModes(string useCase) => useCase switch
{
"Farm" => new[] { "Farm", "Atk", "Base" },
"Solo" => new[] { "Solo", "Def", "Base" },
"Boss" => new[] { "Atk", "Solo", "Base" },
"Ultra" => new[] { "Supp", "Def", "Base" },
"PvP" => new[] { "Atk", "Base" },
_ => new[] { "Base" }
};
private void ApplyPreferredMode()
{
if (_selectedClassString is null || CurrentClassModeStrings.Count == 0)
return;
string mode = PreferredModes(ClassRatings.Focus).FirstOrDefault(m => CurrentClassModeStrings.Contains(m))
?? CurrentClassModeStrings[0];
if (mode != SelectedClassModeString)
SelectedClassModeString = mode;
else
_ = LoadSelectedClassMode();
}
public string UseCaseHint => ClassRatings.UseCaseHint(ClassRatings.Focus);
public IReadOnlyList<string> UltraFights { get; } = ClassRatings.UltraFightNames;
public bool IsUltraFocus => ClassRatings.Focus == "Ultra";
private string _ultraFight = ClassRatings.AllUltras;
public string UltraFight
{
get => _ultraFight;
set
{
if (SetProperty(ref _ultraFight, value ?? ClassRatings.AllUltras))
OnPropertyChanged(nameof(FilteredClasses));
}
}
public IScriptAuto Auto { get; }
public List<string>? PlayerClasses => _classEntries?.Select(c => c.Name).ToList();
private List<ClassEntry>? _classEntries;
private string _classSearch = string.Empty;
public string ClassSearch
{
get => _classSearch;
set
{
if (SetProperty(ref _classSearch, value ?? string.Empty))
{
OnPropertyChanged(nameof(FilteredClasses));
OnPropertyChanged(nameof(ClassListHint));
}
}
}
public string? ClassListHint => FilteredClasses.Count > 0 ? null
: _classEntries is null || _classEntries.Count == 0 ? "No classes yet. Log in and get into the game, then open this list again."
: "No class matches that search.";
public List<ClassEntry> FilteredClasses
{
get
{
if (_classEntries is null)
return new();
string search = _classSearch.Trim();
IEnumerable<ClassEntry> list = search.Length == 0
? _classEntries
: _classEntries.Where(c => c.Name.Contains(search, System.StringComparison.OrdinalIgnoreCase));
string sort = ClassRatings.Focus;
string? fight = sort == "Ultra" && _ultraFight != ClassRatings.AllUltras ? _ultraFight : null;
list = list.Select(c => c with
{
Pinned = _pinned.Contains(c.Name),
Sort = sort,
FightStars = fight is null ? null : ClassRatings.FightStars(fight, c.Name)
});
IOrderedEnumerable<ClassEntry> ordered = list.OrderByDescending(c => c.Pinned);
if (fight is not null)
ordered = ordered.ThenByDescending(c => c.FightStars ?? -1).ThenByDescending(c => c.Rating?.Ultra ?? 0);
else if (sort != "A-Z")
ordered = ordered.ThenByDescending(c => c.Rating?.Score(sort) ?? 0).ThenByDescending(c => c.Rating?.Pve ?? 0);
return ordered.ThenBy(c => c.Name, System.StringComparer.OrdinalIgnoreCase).ToList();
}
}
private List<ClassEntry>? ReadPlayerClasses()
{
if (_inventory.Items is not { } items)
return null;
return items
.Where(item => item.Category == ItemCategory.Class)
.GroupBy(item => item.Name, System.StringComparer.OrdinalIgnoreCase)
.Select(g =>
{
return new ClassEntry(g.First().Name, g.Any(i => i.Upgrade), false, ClassRatings.Get(g.First().Name));
})
.OrderBy(c => c.Name, System.StringComparer.OrdinalIgnoreCase)
.ToList();
}
[ObservableProperty]
private List<string> _currentClassModeStrings = new();
partial void OnCurrentClassModeStringsChanged(List<string> value)
{
OnPropertyChanged(nameof(HasModes));
OnPropertyChanged(nameof(ModePlaceholder));
OnPropertyChanged(nameof(ModeHelp));
}
public bool HasModes => CurrentClassModeStrings.Count > 0;
public string ModePlaceholder => _selectedClassString is null ? "Equip a class first"
: HasModes ? "Select Mode..."
: "No modes (generic)";
private void RefreshModes(bool keepMode)
{
string? className = _selectedClassString;
string? previous = SelectedClassModeString;
List<ClassUseMode> useModes = new();
List<string> modes = new();
if (className is not null)
{
foreach (AdvancedSkill skill in _advancedSkills.LoadedSkills)
{
if (string.Equals(skill.ClassName, className, StringComparison.OrdinalIgnoreCase))
useModes.Add(skill.ClassUseMode);
}
foreach (KeyValuePair<string, List<string>> entry in _advancedSkills.GetAvailableClassModes())
{
if (string.Equals(entry.Key, className, StringComparison.OrdinalIgnoreCase))
{
modes = entry.Value.OrderBy(x => x).ToList();
break;
}
}
}
CurrentClassModes = useModes;
OnPropertyChanged(nameof(CurrentClassModes));
if (!modes.SequenceEqual(CurrentClassModeStrings))
CurrentClassModeStrings = modes;
OnPropertyChanged(nameof(ModePlaceholder));
OnPropertyChanged(nameof(ModeHelp));
if (modes.Count == 0)
{
SelectedClassMode = useModes.Count > 0 ? useModes[0] : null;
SelectedClassModeString = null;
return;
}
if (keepMode && previous is not null && modes.Contains(previous))
{
if (SelectedClassModeString != previous)
SelectedClassModeString = previous;
else
_ = LoadSelectedClassMode();
return;
}
if (SelectedClassMode is null && useModes.Count > 0)
SelectedClassMode = useModes[0];
ApplyPreferredMode();
}
private readonly HashSet<string> _pinned;
private static string PinnedFile => Path.Combine(ClientFileSources.SkuaDIR, "auto-pinned-classes.json");
public string ClassSort
{
get => ClassRatings.Focus;
set => ClassRatings.SetFocus(value);
}
[RelayCommand]
private void SetClassSort(string sort) => ClassRatings.SetFocus(sort);
[RelayCommand]
private void TogglePin(ClassEntry? entry)
{
if (entry is null)
return;
if (!_pinned.Remove(entry.Name))
_pinned.Add(entry.Name);
try
{
File.WriteAllText(PinnedFile, Newtonsoft.Json.JsonConvert.SerializeObject(_pinned.OrderBy(n => n)));
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[Auto] pins: {ex.Message}");
}
OnPropertyChanged(nameof(FilteredClasses));
}
private static HashSet<string> LoadPinned()
{
try
{
if (File.Exists(PinnedFile)
&& Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(PinnedFile)) is { } names)
return new HashSet<string>(names, System.StringComparer.OrdinalIgnoreCase);
}
catch { }
return new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
}
[ObservableProperty]
private List<MonsterRow> _mapMonsterRows = new();
[ObservableProperty]
private string? _mapMonstersHint = "Lists this map's monsters and their IDs; it refreshes when you join a map.";
[RelayCommand]
private async Task RefreshMonsters()
{
string? mapName = null;
List<Monster> monsters = await Task.Run(() =>
{
mapName = _map.Name;
return _monsters.MapMonsters ?? new List<Monster>();
});
MonsterIdLog.RecordAll(mapName, monsters);
MapMonsterRows = monsters
.GroupBy(m => (Name: m.Name?.Trim() ?? "?", m.ID))
.Select(g => new MonsterRow(
g.Key.Name,
g.Key.ID,
g.Select(m => m.MapID).OrderBy(i => i).ToArray(),
string.Join(", ", g.Select(m => m.Cell).Distinct()),
g.Count(m => m.Alive)))
.ToList();
MapMonstersHint = MapMonsterRows.Count == 0
? "No monsters here. Join a map with monsters, then tap Refresh."
: $"{mapName}: tap a monster to fight only it (fills Manual MapIDs). IDs are saved to monster-ids.json.";
}
[RelayCommand]
private void PickMonster(MonsterRow? row)
{
if (row is not null)
ManualMapIDs = string.Join(", ", row.MapIDs);
}
[RelayCommand]
private void ClearManualIDs() => ManualMapIDs = null;
private string? _selectedClassString;
public string? SelectedClass
{
get => _selectedClassString;
set
{
if (SetProperty(ref _selectedClassString, value) && value is not null)
{
RefreshModes(keepMode: false);
OnSelectedClassStringChanged(_selectedClassString);
}
}
}
private async Task EquipSelectedClassAsync()
{
try
{
await Task.Run(() => _inventory.EquipItem(_selectedClassString)).ConfigureAwait(false);
}
catch (OperationCanceledException)
{
}
catch
{
}
}
public List<ClassUseMode>? CurrentClassModes { get; private set; }
public IAsyncRelayCommand StopAutoAsyncCommand { get; }
[RelayCommand]
private async Task ReloadClasses()
{
string? selectedClass = _selectedClassString;
_classEntries = await Task.Run(ReadPlayerClasses);
OnPropertyChanged(nameof(PlayerClasses));
OnPropertyChanged(nameof(FilteredClasses));
OnPropertyChanged(nameof(ClassListHint));
if (selectedClass is not null && PlayerClasses?.Contains(selectedClass) == true)
{
_selectedClassString = selectedClass;
OnPropertyChanged(nameof(SelectedClass));
return;
}
CurrentClassModes = null;
CurrentClassModeStrings = new List<string>();
SelectedClass = null;
SelectedClassMode = null;
SelectedClassModeString = null;
}
private async Task LoadSelectedClassMode()
{
if (string.IsNullOrEmpty(SelectedClassModeString))
return;
AdvancedSkill? skill = _advancedSkills.GetClassModeSkills(_selectedClassString, SelectedClassModeString);
if (skill != null)
{
SelectedClassMode = skill.ClassUseMode;
}
}
[RelayCommand]
private async Task StartAutoHunt()
{
await SyncEquippedClass();
_autoCts?.Cancel();
_autoCts?.Dispose();
_autoCts = new CancellationTokenSource();
int[]? manualMapIDs = ParseManualMapIDs();
StartAssistIfConfigured(forceNoteIfNothingEnabled: false);
if (_selectedClassString is not null && SelectedClassMode is not null)
{
await Task.Factory.StartNew(
() => Auto.StartAutoHunt(_selectedClassString, (ClassUseMode)SelectedClassMode, manualMapIDs),
_autoCts.Token,
TaskCreationOptions.LongRunning,
TaskScheduler.Default);
return;
}
await Task.Factory.StartNew(
() => Auto.StartAutoHunt(null, ClassUseMode.Base, manualMapIDs),
_autoCts.Token,
TaskCreationOptions.LongRunning,
TaskScheduler.Default);
}
[RelayCommand]
private async Task StartAutoAttack()
{
await SyncEquippedClass();
_autoCts?.Cancel();
_autoCts?.Dispose();
_autoCts = new CancellationTokenSource();
int[]? manualMapIDs = ParseManualMapIDs();
StartAssistIfConfigured(forceNoteIfNothingEnabled: false);
if (_selectedClassString is not null && SelectedClassMode is not null)
{
await Task.Factory.StartNew(
() => Auto.StartAutoAttack(_selectedClassString, (ClassUseMode)SelectedClassMode, manualMapIDs),
_autoCts.Token,
TaskCreationOptions.LongRunning,
TaskScheduler.Default);
return;
}
await Task.Factory.StartNew(
() => Auto.StartAutoAttack(null, ClassUseMode.Base, manualMapIDs),
_autoCts.Token,
TaskCreationOptions.LongRunning,
TaskScheduler.Default);
}
private int[]? ParseManualMapIDs()
{
if (string.IsNullOrWhiteSpace(ManualMapIDs))
return null;
List<int> mapIds = new();
foreach (string part in ManualMapIDs.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
{
if (int.TryParse(part.Trim(), out int id))
mapIds.Add(id);
}
return mapIds.Count > 0 ? mapIds.ToArray() : null;
}
private async Task StopAutoAsync()
{
_autoCts?.Cancel();
if (Assist is { } assist)
await assist.StopAsync();
await Auto.StopAsync();
_autoCts?.Dispose();
_autoCts = null;
}
#region Quick Swap: change class or loadout in the middle of a fight
public sealed record SwapChoice(string Label, string ClassName, LoadoutProfile? Loadout)
{
public override string ToString() => Label;
}
public static Func<IReadOnlyList<LoadoutProfile>>? QuickLoadouts { get; set; }
[ObservableProperty]
private List<SwapChoice> _swapChoices = new();
[ObservableProperty]
private SwapChoice? _selectedSwapChoice;
[ObservableProperty]
private string _swapStatus = "Pick a class or a loadout, then tap Swap now. Works while Auto Attack is running.";
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSwap))]
private bool _isSwapping;
public bool CanSwap => !IsSwapping;
[RelayCommand]
private async Task RefreshSwapChoices()
{
string? keep = SelectedSwapChoice?.Label;
List<SwapChoice> list = await Task.Run(() =>
{
List<SwapChoice> rows = new();
try
{
foreach (LoadoutProfile profile in QuickLoadouts?.Invoke() ?? Array.Empty<LoadoutProfile>())
{
if (!string.IsNullOrWhiteSpace(profile.Class))
rows.Add(new SwapChoice($"Loadout: {profile.Name} ({profile.Class})", profile.Class, profile));
}
foreach (ClassEntry entry in (ReadPlayerClasses() ?? new List<ClassEntry>()).OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase))
rows.Add(new SwapChoice($"Class: {entry.Name}", entry.Name, null));
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[QuickSwap] list: {ex.Message}");
}
return rows;
});
SwapChoices = list;
SelectedSwapChoice = list.FirstOrDefault(c => c.Label == keep);
if (list.Count == 0)
SwapStatus = "Log in to a character first, then tap Refresh list.";
}
[RelayCommand]
private async Task QuickSwapNow()
{
SwapChoice? pick = SelectedSwapChoice;
if (pick is null)
{
SwapStatus = "Pick a class or a loadout first.";
return;
}
if (IsSwapping)
return;
IsSwapping = true;
try
{
SwapStatus = $"Swapping to {pick.Label}...";
IScriptInterface bot = IScriptInterface.Instance;
Func<List<string>>? equipLoadout = null;
if (pick.Loadout is { } profile)
{
ILoadoutService loadouts = Ioc.Default.GetRequiredService<ILoadoutService>();
equipLoadout = () => loadouts.EquipLoadoutAsync(profile, applyEnhancements: false).GetAwaiter().GetResult();
}
Skua.Core.Scripts.Helpers.QuickSwap.Result result =
await Task.Run(() => Skua.Core.Scripts.Helpers.QuickSwap.Run(bot, pick.Label, pick.ClassName, equipLoadout));
SwapStatus = result.Message;
if (result.AutoWasRunning)
{
if (result.AutoWasHunting)
await StartAutoHunt();
else
await StartAutoAttack();
}
else
await SyncEquippedClass();
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"[QuickSwap] {ex.GetType().Name}: {ex.Message}");
SwapStatus = "The swap stopped on a problem. Check your class, then try again.";
}
finally
{
IsSwapping = false;
}
}
#endregion
#region Ultra Pubs: Auto Taunt & Potions
public IReadOnlyList<string> TauntPresets { get; } = new[]
{
"Off",
"Focus Loop (Generic)",
"Champion Drakath (every 10% HP)",
"Ultra Warden (every 5% HP)",
"Ultra Avatar Tyndarius",
"Ultra Nulgath",
"Ultra Ezrajal (Counter-Safe)",
"Custom HP %"
};
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(IsCustomHpPreset))]
[NotifyPropertyChangedFor(nameof(IsTauntEnabled))]
private string _selectedTauntPreset = "Off";
partial void OnSelectedTauntPresetChanged(string value)
{
if (value == "Ultra Ezrajal (Counter-Safe)")
StopOnCounterAttack = true;
}
public bool IsCustomHpPreset => SelectedTauntPreset == "Custom HP %";
public bool IsTauntEnabled => SelectedTauntPreset != "Off";
[ObservableProperty]
private string _customTauntHps = "90, 80, 70, 60, 50, 40, 30, 20, 10";
[ObservableProperty]
private bool _autoEquipEnrage = true;
[ObservableProperty]
private bool _stopOnCounterAttack;
[ObservableProperty]
private bool _autoUseCombatPotion;
[ObservableProperty]
private string _selectedTonic = "(None)";
[ObservableProperty]
private string _selectedElixir = "(None)";
[ObservableProperty]
private string _selectedCombatPotion = "(None)";
public ObservableCollection<string> TonicOptions { get; } = new()
{
"(None)",
"Fate Tonic",
"Might Tonic",
"Sage Tonic",
"Body Tonic"
};
public ObservableCollection<string> ElixirOptions { get; } = new()
{
"(None)",
"Potent Malevolence Elixir",
"Potent Battle Elixir",
"Potent Destruction Elixir",
"Unstable Divine Elixir",
"Potent Revitalize Elixir"
};
public ObservableCollection<string> CombatPotionOptions { get; } = new()
{
"(None)",
"Scroll of Enrage",
"Potent Honor Potion",
"Potent Malice Potion",
"Felicitous Philtre"
};
public bool IsAssistRunning => Assist?.IsRunning == true;
public string AssistStatus => Assist?.StatusText ?? "Off";
[RelayCommand]
private async Task RefreshPotions()
{
if (Assist is not { } assist)
return;
IReadOnlyList<string> owned = await Task.Run(assist.GetInventoryConsumables);
foreach (string item in owned)
{
if (item.Contains("Tonic", StringComparison.OrdinalIgnoreCase))
{
if (!TonicOptions.Contains(item, StringComparer.OrdinalIgnoreCase))
TonicOptions.Add(item);
}
else if (item.Contains("Elixir", StringComparison.OrdinalIgnoreCase))
{
if (!ElixirOptions.Contains(item, StringComparer.OrdinalIgnoreCase))
ElixirOptions.Add(item);
}
else
{
if (!CombatPotionOptions.Contains(item, StringComparer.OrdinalIgnoreCase))
CombatPotionOptions.Add(item);
}
}
}
[RelayCommand]
private async Task DrinkPreBuffs()
{
if (Assist is not { } assist)
return;
string combatItem = IsTauntEnabled && AutoEquipEnrage ? "Scroll of Enrage" : SelectedCombatPotion;
await Task.Run(() => assist.DrinkPreBuffsAsync(SelectedTonic, SelectedElixir, combatItem));
OnPropertyChanged(nameof(AssistStatus));
}
[RelayCommand]
private async Task ToggleAssistOnly()
{
if (Assist is not { } assist)
return;
if (assist.IsRunning)
{
await assist.StopAsync();
OnPropertyChanged(nameof(IsAssistRunning));
OnPropertyChanged(nameof(AssistStatus));
return;
}
StartAssistIfConfigured(forceNoteIfNothingEnabled: true);
}
private void StartAssistIfConfigured(bool forceNoteIfNothingEnabled)
{
if (Assist is not { } assist)
return;
if (!IsTauntEnabled && !AutoUseCombatPotion && !StopOnCounterAttack)
{
if (forceNoteIfNothingEnabled)
OnPropertyChanged(nameof(AssistStatus));
return;
}
assist.Start(BuildAssistConfig(), AutoEquipEnrage, StopOnCounterAttack, SelectedCombatPotion);
OnPropertyChanged(nameof(IsAssistRunning));
OnPropertyChanged(nameof(AssistStatus));
}
private PotionTauntConfig BuildAssistConfig()
{
UltraTauntPreset preset = SelectedTauntPreset switch
{
"Focus Loop (Generic)" => UltraTauntPreset.FocusLoop,
"Champion Drakath (every 10% HP)" => UltraTauntPreset.ChampionDrakath,
"Ultra Warden (every 5% HP)" => UltraTauntPreset.UltraWarden,
"Ultra Avatar Tyndarius" => UltraTauntPreset.UltraAvatarTyndarius,
"Ultra Nulgath" => UltraTauntPreset.UltraNulgath,
"Ultra Ezrajal (Counter-Safe)" => UltraTauntPreset.UltraEzrajal,
"Custom HP %" => UltraTauntPreset.CustomHp,
_ => UltraTauntPreset.Off
};
return new PotionTauntConfig(
preset,
PotionTauntEngine.ParseHpThresholds(CustomTauntHps),
AutoUseCombatPotion);
}
#endregion
private bool _disposed = false;
public void Dispose()
{
Dispose(true);
GC.SuppressFinalize(this);
}
protected virtual void Dispose(bool disposing)
{
if (!_disposed)
{
if (disposing)
{
_autoCts?.Cancel();
_autoCts?.Dispose();
StrongReferenceMessenger.Default.UnregisterAll(this);
ClassRatings.FocusChanged -= OnRatingFocusChanged;
if (_assist is not null)
_assist.StateChanged -= OnAssistStateChanged;
}
_disposed = true;
}
}
~AutoViewModel()
{
Dispose(false);
}
}
public record ClassEntry(string Name, bool MemberOnly, bool Pinned, ClassRatings.Rating? Rating, string Sort = "A-Z", int? FightStars = null)
{
public string RatingText => FightStars is int stars ? ClassRatings.StarText(stars)
: Rating is null ? string.Empty
: ClassRatings.Grade(Rating.Score(Sort));
public string DetailText => Rating is null ? string.Empty
: $"Farm {ClassRatings.Stars(Rating.Farm)}★ · Solo {ClassRatings.Stars(Rating.Solo)}★ · Boss {ClassRatings.Stars(Rating.Boss)}★ · Ultra {ClassRatings.Stars(Rating.Ultra)}★ · PvP {ClassRatings.Stars(Rating.Pvp)}★"
+ (string.IsNullOrEmpty(Rating.UltraRole) ? "" : $" · {Rating.UltraRole}");
public bool HasDetail => Rating is not null;
}
public record MonsterRow(string Name, int MonID, int[] MapIDs, string Cells, int Alive)
{
public string Title => $"{Name}  (MonID {MonID})";
public string Detail => $"MapID {string.Join(", ", MapIDs)} · {Cells} · {Alive} alive";
}
