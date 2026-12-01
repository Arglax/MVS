using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Skua.Core.Interfaces;
using Skua.Core.Models.Items;
using Skua.Core.Models.Skills;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Skua.App.Avalonia.ViewModels.CoreBotsOptions;
public partial class CBOClassSelectViewModel : ObservableObject, IManageCBOptions
{
private const string CurrentClassOption = "[Current]";
public CBOClassSelectViewModel(IScriptInventory inventory, IAdvancedSkillContainer advancedSkills, IScriptPlayer player, IScriptBank? bank = null)
{
_inventory = inventory;
_advancedSkills = advancedSkills;
_player = player;
_bank = bank;
}
public List<string> PlayerClasses { get; private set; } = new();
private string? _selectedSoloClass;
public string? SelectedSoloClass
{
get => _selectedSoloClass;
set
{
if (SetProperty(ref _selectedSoloClass, value) && value is not null)
{
(SoloUseModes, SoloModeStrings) = ModesFor(value);
OnPropertyChanged(nameof(SoloUseModes));
OnPropertyChanged(nameof(SoloModeStrings));
if (SelectedSoloModeString is null || !SoloModeStrings.Contains(SelectedSoloModeString))
SelectedSoloModeString = SoloModeStrings.FirstOrDefault();
if (SelectedSoloUseMode is null || !SoloUseModes.Contains(SelectedSoloUseMode.Value))
SelectedSoloUseMode = SoloUseModes.Count > 0 ? SoloUseModes[0] : ClassUseMode.Base;
}
}
}
public List<ClassUseMode> SoloUseModes { get; private set; } = new();
public List<string> SoloModeStrings { get; private set; } = new();
[ObservableProperty]
private ClassUseMode? _selectedSoloUseMode;
[ObservableProperty]
private string? _selectedSoloModeString;
partial void OnSelectedSoloModeStringChanged(string? value)
{
if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse(typeof(ClassUseMode), value, true, out object? result))
SelectedSoloUseMode = (ClassUseMode)result!;
}
partial void OnSelectedSoloUseModeChanged(ClassUseMode? value)
{
string? mode = value?.ToString();
if (!string.IsNullOrEmpty(mode) && SelectedSoloModeString != mode)
SelectedSoloModeString = mode;
}
[ObservableProperty]
private bool _useSoloEquipment;
private string? _selectedFarmClass;
public string? SelectedFarmClass
{
get => _selectedFarmClass;
set
{
if (SetProperty(ref _selectedFarmClass, value) && value is not null)
{
(FarmUseModes, FarmModeStrings) = ModesFor(value);
OnPropertyChanged(nameof(FarmUseModes));
OnPropertyChanged(nameof(FarmModeStrings));
if (SelectedFarmModeString is null || !FarmModeStrings.Contains(SelectedFarmModeString))
SelectedFarmModeString = FarmModeStrings.FirstOrDefault();
if (SelectedFarmUseMode is null || !FarmUseModes.Contains(SelectedFarmUseMode.Value))
SelectedFarmUseMode = FarmUseModes.Count > 0 ? FarmUseModes[0] : ClassUseMode.Base;
}
}
}
public List<ClassUseMode> FarmUseModes { get; private set; } = new();
public List<string> FarmModeStrings { get; private set; } = new();
[ObservableProperty]
private ClassUseMode? _selectedFarmUseMode;
[ObservableProperty]
private string? _selectedFarmModeString;
partial void OnSelectedFarmModeStringChanged(string? value)
{
if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse(typeof(ClassUseMode), value, true, out object? result))
SelectedFarmUseMode = (ClassUseMode)result!;
}
partial void OnSelectedFarmUseModeChanged(ClassUseMode? value)
{
string? mode = value?.ToString();
if (!string.IsNullOrEmpty(mode) && SelectedFarmModeString != mode)
SelectedFarmModeString = mode;
}
[ObservableProperty]
private bool _useFarmEquipment;
private string? _selectedDodgeClass;
public string? SelectedDodgeClass
{
get => _selectedDodgeClass;
set
{
if (SetProperty(ref _selectedDodgeClass, value) && value is not null)
{
(DodgeUseModes, DodgeModeStrings) = ModesFor(value);
OnPropertyChanged(nameof(DodgeUseModes));
OnPropertyChanged(nameof(DodgeModeStrings));
if (SelectedDodgeModeString is null || !DodgeModeStrings.Contains(SelectedDodgeModeString))
SelectedDodgeModeString = DodgeModeStrings.FirstOrDefault();
if (SelectedDodgeUseMode is null || !DodgeUseModes.Contains(SelectedDodgeUseMode.Value))
SelectedDodgeUseMode = DodgeUseModes.Count > 0 ? DodgeUseModes[0] : ClassUseMode.Base;
}
}
}
public List<ClassUseMode> DodgeUseModes { get; private set; } = new();
public List<string> DodgeModeStrings { get; private set; } = new();
[ObservableProperty]
private ClassUseMode? _selectedDodgeUseMode;
[ObservableProperty]
private string? _selectedDodgeModeString;
partial void OnSelectedDodgeModeStringChanged(string? value)
{
if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse(typeof(ClassUseMode), value, true, out object? result))
SelectedDodgeUseMode = (ClassUseMode)result!;
}
partial void OnSelectedDodgeUseModeChanged(ClassUseMode? value)
{
string? mode = value?.ToString();
if (!string.IsNullOrEmpty(mode) && SelectedDodgeModeString != mode)
SelectedDodgeModeString = mode;
}
[ObservableProperty]
private bool _useDodgeEquipment;
private string? _selectedBossClass;
public string? SelectedBossClass
{
get => _selectedBossClass;
set
{
if (SetProperty(ref _selectedBossClass, value) && value is not null)
{
(BossUseModes, BossModeStrings) = ModesFor(value);
OnPropertyChanged(nameof(BossUseModes));
OnPropertyChanged(nameof(BossModeStrings));
if (SelectedBossModeString is null || !BossModeStrings.Contains(SelectedBossModeString))
SelectedBossModeString = BossModeStrings.FirstOrDefault();
if (SelectedBossUseMode is null || !BossUseModes.Contains(SelectedBossUseMode.Value))
SelectedBossUseMode = BossUseModes.Count > 0 ? BossUseModes[0] : ClassUseMode.Base;
}
}
}
public List<ClassUseMode> BossUseModes { get; private set; } = new();
public List<string> BossModeStrings { get; private set; } = new();
[ObservableProperty]
private ClassUseMode? _selectedBossUseMode;
[ObservableProperty]
private string? _selectedBossModeString;
partial void OnSelectedBossModeStringChanged(string? value)
{
if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse(typeof(ClassUseMode), value, true, out object? result))
SelectedBossUseMode = (ClassUseMode)result!;
}
partial void OnSelectedBossUseModeChanged(ClassUseMode? value)
{
string? mode = value?.ToString();
if (!string.IsNullOrEmpty(mode) && SelectedBossModeString != mode)
SelectedBossModeString = mode;
}
[ObservableProperty]
private bool _useBossEquipment;
private readonly IScriptInventory _inventory;
private readonly IAdvancedSkillContainer _advancedSkills;
private readonly IScriptPlayer _player;
private readonly IScriptBank? _bank;
private string _currentClassName = string.Empty;
private (List<ClassUseMode> Modes, List<string> Presets) ModesFor(string value)
{
string classToUse = value == CurrentClassOption
? (!string.IsNullOrEmpty(_currentClassName) ? _currentClassName : (!OperatingSystem.IsAndroid() ? _player.CurrentClass?.Name ?? string.Empty : string.Empty))
: value;
List<ClassUseMode> modes = new();
List<string> presets = new();
if (string.IsNullOrEmpty(classToUse))
{
modes.Add(ClassUseMode.Base);
return (modes, presets);
}
foreach (AdvancedSkill skill in _advancedSkills.LoadedSkills)
{
if (string.Equals(skill.ClassName, classToUse, StringComparison.OrdinalIgnoreCase) && !modes.Contains(skill.ClassUseMode))
modes.Add(skill.ClassUseMode);
}
if (modes.Count == 0)
{
modes.Add(ClassUseMode.Base);
EnsureSkillEntryExists(classToUse);
}
Dictionary<string, List<string>> classModes = _advancedSkills.GetAvailableClassModes();
List<string>? named = classModes.TryGetValue(classToUse, out List<string>? m) ? m
: classModes.FirstOrDefault(kv => string.Equals(kv.Key, classToUse, StringComparison.OrdinalIgnoreCase)).Value;
if (named is not null)
presets.AddRange(named.Distinct().OrderBy(x => x));
if (presets.Count == 0)
presets.AddRange(modes.Select(x => x.ToString()));
return (modes, presets);
}
private void SortPlayerClasses()
{
List<string> sortedClasses = PlayerClasses
.Where(name => !string.IsNullOrWhiteSpace(name) && name != CurrentClassOption)
.Distinct(StringComparer.OrdinalIgnoreCase)
.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
.ToList();
PlayerClasses = new List<string> { CurrentClassOption };
PlayerClasses.AddRange(sortedClasses);
OnPropertyChanged(nameof(PlayerClasses));
}
private void EnsureSkillEntryExists(string className)
{
bool exists = false;
foreach (AdvancedSkill skill in _advancedSkills.LoadedSkills)
{
if (string.Equals(skill.ClassName, className, StringComparison.OrdinalIgnoreCase))
{
exists = true;
break;
}
}
if (!exists)
{
AdvancedSkill newSkill = new(className, "1 | 2 | 3 | 4", 100, ClassUseMode.Base, SkillUseMode.UseIfAvailable);
_advancedSkills.Add(newSkill);
}
}
private (List<string> Classes, string CurrentClass) ReadOwnedClassesFromGame()
{
HashSet<string> owned = new(StringComparer.OrdinalIgnoreCase);
try
{
if (_inventory.Items is { } items)
{
foreach (InventoryItem item in items)
{
if (item.Category == ItemCategory.Class && !string.IsNullOrWhiteSpace(item.Name))
owned.Add(item.Name);
}
}
}
catch { }
try
{
if (_bank?.Items is { } bankItems)
{
foreach (InventoryItem item in bankItems)
{
if (item.Category == ItemCategory.Class && !string.IsNullOrWhiteSpace(item.Name))
owned.Add(item.Name);
}
}
}
catch { }
string currentClass = string.Empty;
try
{
currentClass = _player.CurrentClass?.Name ?? string.Empty;
if (!string.IsNullOrWhiteSpace(currentClass))
owned.Add(currentClass);
}
catch { }
return (owned.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(), currentClass);
}
private void ApplyOwnedClasses(List<string> ownedClasses, string currentClassName, bool preserveSelections)
{
_currentClassName = currentClassName;
string? soloClass = preserveSelections ? SelectedSoloClass : null;
string? farmClass = preserveSelections ? SelectedFarmClass : null;
string? dodgeClass = preserveSelections ? SelectedDodgeClass : null;
string? bossClass = preserveSelections ? SelectedBossClass : null;
(bool Equip, ClassUseMode? Mode, string? Preset) solo = (UseSoloEquipment, SelectedSoloUseMode, SelectedSoloModeString);
(bool Equip, ClassUseMode? Mode, string? Preset) farm = (UseFarmEquipment, SelectedFarmUseMode, SelectedFarmModeString);
(bool Equip, ClassUseMode? Mode, string? Preset) dodge = (UseDodgeEquipment, SelectedDodgeUseMode, SelectedDodgeModeString);
(bool Equip, ClassUseMode? Mode, string? Preset) boss = (UseBossEquipment, SelectedBossUseMode, SelectedBossModeString);
PlayerClasses = new List<string> { CurrentClassOption };
PlayerClasses.AddRange(ownedClasses);
if (preserveSelections)
{
AddIfMissing(soloClass);
AddIfMissing(farmClass);
AddIfMissing(dodgeClass);
AddIfMissing(bossClass);
}
SortPlayerClasses();
if (preserveSelections)
{
SelectedSoloClass = MatchClass(soloClass);
OnPropertyChanged(nameof(SelectedSoloClass));
UseSoloEquipment = solo.Equip;
SelectedSoloUseMode = solo.Mode;
if (solo.Preset is not null && SoloModeStrings.Contains(solo.Preset))
SelectedSoloModeString = solo.Preset;
SelectedFarmClass = MatchClass(farmClass);
OnPropertyChanged(nameof(SelectedFarmClass));
UseFarmEquipment = farm.Equip;
SelectedFarmUseMode = farm.Mode;
if (farm.Preset is not null && FarmModeStrings.Contains(farm.Preset))
SelectedFarmModeString = farm.Preset;
SelectedDodgeClass = MatchClass(dodgeClass);
OnPropertyChanged(nameof(SelectedDodgeClass));
UseDodgeEquipment = dodge.Equip;
SelectedDodgeUseMode = dodge.Mode;
if (dodge.Preset is not null && DodgeModeStrings.Contains(dodge.Preset))
SelectedDodgeModeString = dodge.Preset;
SelectedBossClass = MatchClass(bossClass);
OnPropertyChanged(nameof(SelectedBossClass));
UseBossEquipment = boss.Equip;
SelectedBossUseMode = boss.Mode;
if (boss.Preset is not null && BossModeStrings.Contains(boss.Preset))
SelectedBossModeString = boss.Preset;
}
else
{
SoloUseModes = new();
SelectedSoloClass = null;
SelectedSoloUseMode = null;
FarmUseModes = new();
SelectedFarmClass = null;
SelectedFarmUseMode = null;
DodgeUseModes = new();
SelectedDodgeClass = null;
SelectedDodgeUseMode = null;
BossUseModes = new();
SelectedBossClass = null;
SelectedBossUseMode = null;
}
}
private void AddIfMissing(string? className)
{
if (!string.IsNullOrWhiteSpace(className) && !PlayerClasses.Any(c => string.Equals(c, className, StringComparison.OrdinalIgnoreCase)))
PlayerClasses.Add(className);
}
private string? MatchClass(string? className)
{
if (string.IsNullOrWhiteSpace(className))
return null;
return PlayerClasses.FirstOrDefault(c => string.Equals(c, className, StringComparison.OrdinalIgnoreCase)) ?? className;
}
private Task? _loadingTask;
public Task EnsureClassesLoadedAsync() => RefreshClassesAsync();
[RelayCommand]
private Task ReloadClassesAsync() => RefreshClassesAsync();
[RelayCommand]
private async Task RefreshClassesAsync()
{
if (_loadingTask is { IsCompleted: false } running)
{
await running;
return;
}
Task<(List<string> Classes, string CurrentClass)> task = Task.Run(ReadOwnedClassesFromGame);
_loadingTask = task;
(List<string> classes, string current) = await task;
ApplyOwnedClasses(classes, current, preserveSelections: true);
}
private static void AddClassSelection(Dictionary<string, string> selections, string slot, string? className)
{
if (!string.IsNullOrEmpty(className))
selections[$"{slot}ClassSelect"] = className;
}
public StringBuilder Save(StringBuilder builder)
{
string soloClass = SelectedSoloClass == CurrentClassOption ? CurrentClassOption : SelectedSoloClass ?? string.Empty;
string farmClass = SelectedFarmClass == CurrentClassOption ? CurrentClassOption : SelectedFarmClass ?? string.Empty;
string dodgeClass = SelectedDodgeClass == CurrentClassOption ? CurrentClassOption : SelectedDodgeClass ?? string.Empty;
string bossClass = SelectedBossClass == CurrentClassOption ? CurrentClassOption : SelectedBossClass ?? string.Empty;
builder.AppendLine($"SoloClassSelect: {soloClass}");
builder.AppendLine($"SoloEquipCheck: {UseSoloEquipment}");
builder.AppendLine($"SoloModeSelect: {SelectedSoloUseMode}");
builder.AppendLine($"FarmClassSelect: {farmClass}");
builder.AppendLine($"FarmEquipCheck: {UseFarmEquipment}");
builder.AppendLine($"FarmModeSelect: {SelectedFarmUseMode}");
builder.AppendLine($"DodgeClassSelect: {dodgeClass}");
builder.AppendLine($"DodgeEquipCheck: {UseDodgeEquipment}");
builder.AppendLine($"DodgeModeSelect: {SelectedDodgeUseMode}");
builder.AppendLine($"BossClassSelect: {bossClass}");
builder.AppendLine($"BossEquipCheck: {UseBossEquipment}");
builder.AppendLine($"BossModeSelect: {SelectedBossUseMode}");
return builder;
}
public void SetValues(Dictionary<string, string> values)
{
if (PlayerClasses.Count == 0)
PlayerClasses = new List<string> { CurrentClassOption };
string? soloVal = values.TryGetValue("SoloClassSelect", out string? sv) && !string.IsNullOrWhiteSpace(sv) ? sv : null;
string? farmVal = values.TryGetValue("FarmClassSelect", out string? fv) && !string.IsNullOrWhiteSpace(fv) ? fv : null;
string? dodgeVal = values.TryGetValue("DodgeClassSelect", out string? dv) && !string.IsNullOrWhiteSpace(dv) ? dv : null;
string? bossVal = values.TryGetValue("BossClassSelect", out string? bv) && !string.IsNullOrWhiteSpace(bv) ? bv : null;
AddIfMissing(soloVal);
AddIfMissing(farmVal);
AddIfMissing(dodgeVal);
AddIfMissing(bossVal);
SortPlayerClasses();
if (soloVal is not null)
{
SelectedSoloClass = MatchClass(soloVal);
OnPropertyChanged(nameof(SelectedSoloClass));
UseSoloEquipment = values.TryGetValue("SoloEquipCheck", out string? check) && Convert.ToBoolean(check);
SelectedSoloUseMode = values.TryGetValue("SoloModeSelect", out string? mode) && !string.IsNullOrWhiteSpace(mode)
? Enum.TryParse(typeof(ClassUseMode), mode, true, out object? result) ? (ClassUseMode)result! : ClassUseMode.Base
: ClassUseMode.Base;
}
else
{
SelectedSoloClass = null;
UseSoloEquipment = false;
SelectedSoloUseMode = ClassUseMode.Base;
}
if (farmVal is not null)
{
SelectedFarmClass = MatchClass(farmVal);
OnPropertyChanged(nameof(SelectedFarmClass));
UseFarmEquipment = values.TryGetValue("FarmEquipCheck", out string? check) && Convert.ToBoolean(check);
SelectedFarmUseMode = values.TryGetValue("FarmModeSelect", out string? mode) && !string.IsNullOrWhiteSpace(mode)
? Enum.TryParse(typeof(ClassUseMode), mode, true, out object? result) ? (ClassUseMode)result! : ClassUseMode.Base
: ClassUseMode.Base;
}
else
{
SelectedFarmClass = null;
UseFarmEquipment = false;
SelectedFarmUseMode = ClassUseMode.Base;
}
if (dodgeVal is not null)
{
SelectedDodgeClass = MatchClass(dodgeVal);
OnPropertyChanged(nameof(SelectedDodgeClass));
UseDodgeEquipment = values.TryGetValue("DodgeEquipCheck", out string? check) && Convert.ToBoolean(check);
SelectedDodgeUseMode = values.TryGetValue("DodgeModeSelect", out string? mode) && !string.IsNullOrWhiteSpace(mode)
? Enum.TryParse(typeof(ClassUseMode), mode, true, out object? result) ? (ClassUseMode)result! : ClassUseMode.Base
: ClassUseMode.Base;
}
else
{
SelectedDodgeClass = null;
UseDodgeEquipment = false;
SelectedDodgeUseMode = ClassUseMode.Base;
}
if (bossVal is not null)
{
SelectedBossClass = MatchClass(bossVal);
OnPropertyChanged(nameof(SelectedBossClass));
UseBossEquipment = values.TryGetValue("BossEquipCheck", out string? check) && Convert.ToBoolean(check);
SelectedBossUseMode = values.TryGetValue("BossModeSelect", out string? mode) && !string.IsNullOrWhiteSpace(mode)
? Enum.TryParse(typeof(ClassUseMode), mode, true, out object? result) ? (ClassUseMode)result! : ClassUseMode.Base
: ClassUseMode.Base;
}
else
{
SelectedBossClass = null;
UseBossEquipment = false;
SelectedBossUseMode = ClassUseMode.Base;
}
}
}
