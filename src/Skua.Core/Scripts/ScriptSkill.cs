using Skua.Core.Flash;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Models.Skills;
using Skua.Core.Skills;
namespace Skua.Core.Scripts;
public partial class ScriptSkill : IScriptSkill
{
private const string genericSkills = "0 | 1 | 2 | 3 | 4";
private readonly Lazy<IFlashUtil> _lazyFlash;
private readonly Lazy<IScriptPlayer> _lazyPlayer;
private readonly Lazy<IScriptSelfAuras> _lazySelf;
private readonly Lazy<IScriptTargetAuras> _lazyTarget;
private readonly Lazy<IScriptCombat> _lazyCombat;
private readonly Lazy<IScriptWait> _lazyWait;
private readonly Lazy<IScriptOption> _lazyOptions;
private readonly Lazy<IScriptInventory> _lazyInventory;
private IFlashUtil Flash => _lazyFlash.Value;
private IScriptPlayer Player => _lazyPlayer.Value;
private IScriptSelfAuras Self => _lazySelf.Value;
private IScriptTargetAuras Target => _lazyTarget.Value;
private IScriptCombat Combat => _lazyCombat.Value;
private IScriptWait Wait => _lazyWait.Value;
private IScriptOption Options => _lazyOptions.Value;
private IScriptInventory Inventory => _lazyInventory.Value;
public IAdvancedSkillContainer AdvancedSkillContainer { get; set; }
public ScriptSkill(
IAdvancedSkillContainer advContainer,
Lazy<IFlashUtil> flash,
Lazy<IScriptPlayer> player,
Lazy<IScriptSelfAuras> self,
Lazy<IScriptTargetAuras> target,
Lazy<IScriptCombat> combat,
Lazy<IScriptOption> options,
Lazy<IScriptInventory> inventory,
Lazy<IScriptWait> wait)
{
_lazyFlash = flash;
_lazyPlayer = player;
_lazySelf = self;
_lazyTarget = target;
_lazyCombat = combat;
_lazyWait = wait;
_lazyOptions = options;
_lazyInventory = inventory;
AdvancedSkillContainer = advContainer;
}
private ISkillProvider? _provider;
private Thread? _skillThread;
private CancellationTokenSource? _skillsCTS;
[MethodCallBinding("canUseSkill")]
private bool _canUseSkill(int index)
{
return false;
}
[MethodCallBinding("useSkill")]
private bool _useSkill(int index)
{
return false;
}
public ISkillProvider? OverrideProvider { get; set; } = null;
public ISkillProvider BaseProvider { get; private set; }
public bool TimerRunning { get; private set; } = false;
public bool IsPaused { get; private set; } = false;
public int SkillInterval { get; set; } = 100;
public int SkillTimeout { get; set; } = -1;
public SkillUseMode SkillUseMode { get; set; } = SkillUseMode.UseIfAvailable;
private ManualResetEvent _pauseEvent = new(true);
public void Start()
{
if (BaseProvider is null)
{
BaseProvider = new AdvancedSkillProvider(Player, Self, Target, Combat, Flash);
BaseProvider.Load(genericSkills);
_provider = BaseProvider;
}
_provider = OverrideProvider ?? BaseProvider;
if (TimerRunning)
return;
_skillThread = new(async () =>
{
_skillsCTS = new();
try
{
await _Timer(_skillsCTS.Token);
}
catch { }
finally
{
_skillsCTS?.Dispose();
_skillsCTS = null;
TimerRunning = false;
}
})
{
Name = "Skill Timer"
};
_skillThread.Start();
TimerRunning = true;
}
public void Stop()
{
_provider?.Stop();
_skillsCTS?.Cancel();
IsPaused = false;
_pauseEvent.Set();
Wait.ForTrue(() => !TimerRunning, 2);
}
public void Pause()
{
if (!TimerRunning || IsPaused)
return;
IsPaused = true;
_pauseEvent.Reset();
}
public void Resume()
{
if (!TimerRunning || !IsPaused)
return;
IsPaused = false;
_pauseEvent.Set();
}
public void SetProvider(ISkillProvider provider)
{
_provider = OverrideProvider = provider;
}
public void UseBaseProvider()
{
_provider = BaseProvider;
}
public void LoadAdvanced(string className, bool autoEquip, ClassUseMode useMode = ClassUseMode.Base)
{
OverrideProvider = new AdvancedSkillProvider(Player, Self, Target, Combat, Flash);
if (string.Equals(className, "generic", StringComparison.OrdinalIgnoreCase))
{
OverrideProvider.Load(genericSkills);
SkillUseMode = SkillUseMode.UseIfAvailable;
return;
}
if (autoEquip)
{
Inventory.EquipItem(className);
Wait.ForItemEquip(className);
}
List<AdvancedSkill> skills = new();
foreach (AdvancedSkill s in AdvancedSkillContainer.LoadedSkills)
{
if (string.Equals(s.ClassName, className, StringComparison.CurrentCultureIgnoreCase))
skills.Add(s);
}
if (skills.Count == 0)
{
OverrideProvider.Load(genericSkills);
SkillUseMode = SkillUseMode.UseIfAvailable;
return;
}
AdvancedSkill skill = skills.Find(s => s.ClassUseMode == useMode)
?? skills.Find(s => s.ClassUseMode == ClassUseMode.Base)
?? skills.Find(s => s.ClassUseMode == ClassUseMode.Solo)
?? skills.Find(s => s.ClassUseMode == ClassUseMode.Farm)
?? skills.First();
OverrideProvider.Load(skill.Skills);
SkillTimeout = skill.SkillTimeout;
SkillUseMode = skill.SkillUseMode;
}
public void LoadAdvanced(string skills, int skillTimeout = -1, SkillUseMode skillMode = SkillUseMode.UseIfAvailable)
{
OverrideProvider = new AdvancedSkillProvider(Player, Self, Target, Combat, Flash);
SkillTimeout = skillTimeout;
SkillUseMode = skillMode;
OverrideProvider.Load(skills);
}
public void LoadAdvanced(string className, string mode, bool autoEquip = true)
{
if (Enum.TryParse<ClassUseMode>(mode, ignoreCase: true, out ClassUseMode classMode))
{
LoadAdvanced(className, autoEquip, classMode);
}
else
{
AdvancedSkill? skill = AdvancedSkillContainer.GetClassModeSkills(className, mode);
if (skill != null)
{
if (autoEquip)
{
Inventory.EquipItem(className);
Wait.ForItemEquip(className);
}
OverrideProvider = new AdvancedSkillProvider(Player, Self, Target, Combat, Flash);
OverrideProvider.Load(skill.Skills);
SkillTimeout = skill.SkillTimeout;
SkillUseMode = skill.SkillUseMode;
}
else
{
OverrideProvider = new AdvancedSkillProvider(Player, Self, Target, Combat, Flash);
OverrideProvider.Load(genericSkills);
SkillUseMode = SkillUseMode.UseIfAvailable;
}
}
}
private int _lastRank = -1;
private long _lastHealCheck;
private int _lastHeal = -1;
private long _lastHealAt;
private long _healBlockedUntil;
private bool _healedLastPass;
private SkillInfo[] _playerSkills = null!;
private async Task _Timer(CancellationToken token)
{
SkillInfo[]? playerSkills = Player.Skills;
if (playerSkills is not null && playerSkills.Length > 0)
_playerSkills = playerSkills;
while (!token.IsCancellationRequested)
{
_pauseEvent.WaitOne();
Flash.BeginReadCycle("skills");
if (Combat.StopAttacking)
{
_counterAttack.WaitOne(10000);
Combat.StopAttacking = false;
}
if (!Player.Alive)
{
_provider?.OnPlayerDeath();
}
if ((Options.AttackWithoutTarget && Player is { Loaded: true, Playing: true }) || Player is { HasTarget: true, Loaded: true, Playing: true })
{
try
{
_Poll(token);
}
catch (Exception ex) when (ex is not OperationCanceledException)
{
System.Diagnostics.Trace.WriteLine($"[Skills] poll failed: {ex.Message}");
}
}
_provider?.OnTargetReset();
if (!token.IsCancellationRequested)
await Task.Delay(SkillInterval, token);
}
}
private void _Poll(CancellationToken token)
{
if (Player.CurrentClassRank > _lastRank || _playerSkills is null)
{
SkillInfo[]? playerSkills = Player.Skills;
if (playerSkills is not null && playerSkills.Length > 0)
_playerSkills = playerSkills;
if (_playerSkills is not null)
{
int k = 0;
using FlashArray<object> skills = (FlashArray<object>)Flash.CreateFlashObject<object>("world.actions.active").ToArray();
foreach (FlashObject<object> skill in skills)
{
if (k >= _playerSkills.Length)
break;
using FlashObject<long> ts = (FlashObject<long>)skill.GetChild<long>("ts");
ts.Value = _playerSkills[k++]?.LastUse ?? 0;
}
}
}
_lastRank = Player.CurrentClassRank;
if (token.IsCancellationRequested)
return;
bool healedLastPass = _healedLastPass;
_healedLastPass = false;
if (_provider is AdvancedSkillProvider advanced && !Combat.StopAttacking && !healedLastPass
&& Environment.TickCount64 >= _healBlockedUntil
&& Environment.TickCount64 - _lastHealCheck >= 300)
{
_lastHealCheck = Environment.TickCount64;
int heal = advanced.FindUrgentHeal(CanUseSkill);
if (heal >= 0 && (heal == 5 || _playerSkills is null || heal >= _playerSkills.Length || _playerSkills[heal].IsOk))
{
int cooldown = _playerSkills is not null && heal < _playerSkills.Length ? _playerSkills[heal].Cooldown : 0;
if (heal == _lastHeal && Environment.TickCount64 - _lastHealAt < Math.Max(1000, cooldown / 2))
{
_lastHeal = -1;
_healBlockedUntil = Environment.TickCount64 + 3000;
System.Diagnostics.Trace.WriteLine($"[Skills] heal {heal} refused by the game: rotation only for 3 s");
}
else
{
_lastHeal = heal;
_lastHealAt = Environment.TickCount64;
_healedLastPass = true;
this.UseSkill(heal);
return;
}
}
else
{
_lastHeal = -1;
}
}
(int index, int skillS) = _provider!.GetNextSkill();
if (index == -1 || skillS == -1)
return;
switch (_provider?.ShouldUseSkill(index, CanUseSkill(skillS)))
{
case true:
if (skillS != 5 && _playerSkills is not null && skillS < _playerSkills.Length && !_playerSkills[skillS].IsOk)
{
break;
}
UseSkill(skillS);
break;
case null:
(int indexS, int skill) = _provider!.GetNextSkill();
if (indexS == -1 || skill == -1)
break;
if (_provider.ShouldUseSkill(indexS, CanUseSkill(skill)) != true)
break;
if (skill != 5 && _playerSkills is not null && skill < _playerSkills.Length && !_playerSkills[skill].IsOk)
{
break;
}
UseSkill(skill);
break;
default:
break;
}
return;
void UseSkill(int skill)
{
switch (SkillUseMode)
{
case SkillUseMode.UseIfAvailable:
if ((Options.AttackWithoutTarget || CanUseSkill(skill)) && !Combat.StopAttacking)
this.UseSkill(skill);
break;
case SkillUseMode.WaitForCooldown:
if (Options.AttackWithoutTarget || (skill != -1 && WaitUntilUsable(skill) && !Combat.StopAttacking))
this.UseSkill(skill);
break;
}
}
bool WaitUntilUsable(int skill)
{
int cooldown = _playerSkills is not null && skill < _playerSkills.Length ? _playerSkills[skill].Cooldown : 10000;
long holdUntil = Environment.TickCount64 + Math.Max(0, cooldown) + 5000;
bool usable = false;
Wait.ForTrue(() => (usable = CanUseSkill(skill)) || token.IsCancellationRequested || Environment.TickCount64 >= holdUntil, null, SkillTimeout, SkillInterval);
if (!usable && Environment.TickCount64 >= holdUntil && Player.HasTarget)
System.Diagnostics.Trace.WriteLine($"[Skills] skill {skill} not usable for {(cooldown + 5000) / 1000} s: moving on");
return usable;
}
}
private readonly AutoResetEvent _counterAttack = new(false);
private void CounterAttack(ScriptSkill recipient, CounterAttackMessage message)
{
if (message.Faded)
recipient._counterAttack.Set();
}
}
