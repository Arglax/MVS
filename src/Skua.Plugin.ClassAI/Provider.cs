using Skua.Core.Interfaces;
using Skua.Core.Models.Auras;
namespace RotationLab;
internal sealed class Provider : ISkillProvider
{
readonly Runtime host;
readonly IScriptInterface bot;
readonly Func<string, bool, int> stacks;
readonly int[] trace = new int[32], positions = new int[6];
readonly long[] last = new long[6], stamp = new long[6];
readonly Random rng = new();
internal readonly ISkillProvider Original;
internal readonly bool WasBase;
Snapshot? active, completed;
internal volatile bool Stopped;
readonly FarmMeter farm = new();
int farmCredits, casts;
long auraAt;
List<AuraSnapshot> selfAuras = new(), targetAuras = new();
int priorMax;
bool recovering;
int map = -1, dead, killed = -1, cursor, length, priorHp, priorTarget, damage, dry, wasted;
int enemies, party, partyHp = 101, waits;
int proposed = -1, prevAction = -1, prevStep;
long start, lastRead, until, blockedAt, lastParty;
Vector prev;
float lost, support; int accrued; bool delegated;
public Provider(Runtime runtime, ISkillProvider original, bool wasBase)
{
host = runtime;
bot = host.Bot;
Original = original;
WasBase = wasBase;
stacks = (n, target) => { foreach (var a in target ? targetAuras : selfAuras) if(a.Name.Equals(n,StringComparison.OrdinalIgnoreCase)) return a.Stacks; return 0; };
bot.Events.MonsterKilled += Kill;
bot.Events.PlayerDeath += Death;
}
void Kill(int id)
{
if(active?.Profile.Mode == Mode.Farm) { var sample=host.Pack; if(sample!=null) foreach(var m in sample.Mobs) if(m.Slot==id) { Interlocked.Increment(ref farmCredits); break; } return; }
if (id == Volatile.Read(ref map))
Volatile.Write(ref killed, id);
}
void Death() => Volatile.Write(ref dead, 1);
public void Unsubscribe()
{
bot.Events.MonsterKilled -= Kill;
bot.Events.PlayerDeath -= Death;
}
public int SkillCount => active?.Profile.Rotations[active.Plan.Arm].Steps.Length ?? Original.SkillCount;
public bool ResetOnTarget
{
get => Original.ResetOnTarget; set => Original.ResetOnTarget = value;
}
public void Load(string file) => Original.Load(file);
public void Save(string file) => Original.Save(file);
public void Stop()
{
Stopped = true;
CheckEnd();
Clear();
Original.Stop();
}
public void OnPlayerDeath()
{
Death();
CheckEnd();
Original.OnPlayerDeath();
}
public bool OnTargetReset()
{
CheckEnd();
if (active != null && active.Profile.Mode == Mode.Farm) UpdateFarm(Environment.TickCount64);
if (active != null && active.Profile.Mode != Mode.Farm && Environment.TickCount64 - lastRead > 1500)
Clear();
return Original.OnTargetReset();
}
void Clear()
{
active = null;
farm.Reset(null); Interlocked.Exchange(ref farmCredits,0); casts=0;
map = -1;
dead = 0;
killed = -1;
length = cursor = damage = dry = wasted = accrued = 0;
lost = support = 0;
waits = 0;
prevAction = proposed = -1;
until = blockedAt = lastParty = 0;
}
void CheckEnd()
{
if (active == null)
return;
bool died = Volatile.Read(ref dead) != 0;
if(active.Profile.Mode==Mode.Farm) { if(died) FinishFarm(false, Environment.TickCount64); return; }
if (!died && Volatile.Read(ref killed) != map)
return;
if (!died)
{
damage += priorTarget;
accrued += priorTarget;
}
float sec = Math.Max(.25f, (Environment.TickCount64 - start) / 1000f);
Train(default, 0, true, !died, sec);
int[]? sequence = length > 0 && !active.Plan.Control ? trace.AsSpan(0, length).ToArray() : null;
completed = active;
host.Send(new(Op.End, active, Dps: damage / sec, Alive: !died, Seconds: sec, Trace: sequence));
Clear();
}
void UpdateFarm(long now){
if(active==null)return;
var sample=host.Pack;
if(sample==null||sample.Arena!=active.Profile.Arena||host.Current?.Profile!=active.Profile||now-sample.At>2500){Clear();return;}
if(sample.At>farm.LastAt){
long old=farm.Damage;farm.Add(sample);accrued+=(int)Math.Min(int.MaxValue,farm.Damage-old);
}
var sec=(now-start)/1000f;
var rate=farm.Rate(sec);
host.FarmStatus=$"{rate.Dps:F0} estimated room DPS | {rate.Kpm:F1} room kills/min | {farmCredits} credited this window | {sample.Mobs.Length} eligible | {sec:F1}s";
if(sec>=12)FinishFarm(true,now);
}
void FinishFarm(bool alive,long now){
if(active==null)return;
float sec=Math.Max(.25f,(now-start)/1000f);
var rate=farm.Rate(sec);
if(casts>0 && (sec>=3||!alive)){
Train(default,0,true,alive,sec);
int[]? seq=!active.Plan.Control&&length>0?trace.AsSpan(0,length).ToArray():null;
completed=active;
host.Send(new(Op.End,active,Dps:rate.Score,Alive:alive,Seconds:sec,Trace:seq,RawDps:rate.Dps,Kpm:rate.Kpm,Credits:farmCredits));
}
Clear();
}
void ReadAuras(Rotation r,Profile profile,long now, bool newTarget){
if(!newTarget && now-auraAt<500)return;
auraAt=now;
bool self=profile.Auras.Length>0, target=false;
foreach(var step in r.Steps)if(step.Rules!=null)foreach(var rule in step.Rules)
if(rule.Type is "Aura" or "MultiAura"){if(rule.AuraTarget=="target")target=true;else self=true;}
selfAuras=self?bot.Self.Snapshots:new();
targetAuras=target?bot.Target.Snapshots:new();
}
bool Expiring(Skua.Core.Models.Skills.AdvancedSkillJson step){
if(step.Rules==null)return false;
foreach(var r in step.Rules){
if(r.Type is "Health" or "Mana" or "PartyHealth" or "Wait")return false;
}
foreach(var r in step.Rules)if(r.Type is "Aura" or "MultiAura")foreach(var a in r.AuraTarget=="target"?targetAuras:selfAuras)
if(a.Name.Equals(r.AuraName,StringComparison.OrdinalIgnoreCase)&&a.Duration>0&&a.RemainingTime>0&&a.RemainingTime<=2.5)return true;
return false;
}
void Train(Vector next, int mask, bool end, bool kill, float sec)
{
if (active == null || prevAction < 0 || !active.Plan.Train)
return;
float reward = host.Reward.Score(accrued, active.Basis, kill, lost, end && !kill, dry, wasted, support, active.Profile.Mode, sec);
host.Send(new(Op.Step, active, new(prev, prevStep, prevAction, reward, next, cursor, mask, end)));
accrued = dry = wasted = 0;
lost = support = 0;
prevAction = -1;
}
(int, int) Delegate()
{
delegated = true;
return Original.GetNextSkill();
}
public (int, int) GetNextSkill()
{
try
{
return Decide();
}
catch (Exception e) { host.Message = e.Message; Clear(); return Delegate(); }
}
(int, int) Decide()
{
CheckEnd();
delegated = false;
proposed = -1;
var view = host.Current;
if (!host.Options.Enabled || view == null)
{
Clear();
return Delegate();
}
var p = bot.Player;
var target = p.Target;
if (target == null || !target.Alive || !p.Alive || bot.Combat.StopAttacking)
return (-1, -1);
if ((view.Profile.Mode != Mode.Farm && view.Profile.Enemy != target.ID) || view.Profile.Rank != p.CurrentClassRank || !string.Equals(view.Profile.Name, host.EquippedClass, StringComparison.OrdinalIgnoreCase))
{
Clear();
return Delegate();
}
var now = Environment.TickCount64;
if (active != null && (active.Profile != view.Profile || (view.Profile.Mode != Mode.Farm && (map != target.MapID || now - lastRead > 2500))))
Clear();
int hp = p.Health, mh = p.MaxHealth, mp = p.Mana, mm = p.MaxMana;
if (hp <= 0 || mh <= 0 || target.MaxHP <= 0)
return (-1, -1);
bool farming=view.Profile.Mode==Mode.Farm;
bool burst=priorMax==mh && now-lastRead<2500 && priorHp-hp>=.22*mh;
priorMax=mh;
if(burst||hp*100L<mh*(long)host.Options.HpFloor||mp*100L<mm*(long)host.Options.MpFloor){
if(active!=null&&farming)FinishFarm(false,now);
else if(active!=null && casts>0) {
float sec=Math.Max(.25f,(now-start)/1000f);
Train(default,0,true,false,sec);
completed=active;
host.Send(new(Op.End,active,Dps:0,Alive:false,Seconds:sec));
Clear();
} else Clear();
recovering=true; priorHp=hp; lastRead=now; host.FarmStatus="Recovery: original VibeSkua order";return Delegate();
}
if(recovering){recovering=false;host.FarmStatus="Recovered";}
if(farming){
var sample=host.Pack;
if(sample==null||sample.Arena!=view.Profile.Arena||now-sample.At>2500||!sample.Mobs.Any(m=>m.Slot==target.MapID)){Clear();return Delegate();}
if(active!=null){UpdateFarm(now);if(active==null)return (-1,-1);}
}
bool newTarget=map!=target.MapID;
if (active == null)
{
if(ReferenceEquals(view,completed))return (-1,-1);
completed=null;
active = view;
if(farming)farm.Reset(host.Pack);
map = target.MapID;
priorHp = hp;
priorTarget = target.HP;
start = now;
dead = 0;
killed = -1;
}
int dealt = farming?0:Math.Max(0, priorTarget - target.HP);
map=target.MapID;
damage += dealt;
accrued += dealt;
lost += Math.Max(0, priorHp - hp) / (float)mh;
priorHp = hp;
priorTarget = target.HP;
lastRead = now;
if (now < until)
return (-1, -1);
var skills = host.Skills;
if (skills == null || skills.Length < 2)
return (-1, -1);
var profile = active.Profile;
var plan = active.Plan;
var r = profile.Rotations[plan.Arm];
ReadAuras(r,profile,now,newTarget);
if (now - lastParty > 1200)
{
lastParty = now;
enemies = bot.Monsters.CurrentAvailableMonsters?.Count ?? 1;
var players = bot.Map.CellPlayers;
party = players?.Count ?? 1;
partyHp = 101;
if (players != null)
foreach (var member in players)
if (member.HP > 0 && member.MaxHP > 0)
partyHp = Math.Min(partyHp, (int)(100L * member.HP / member.MaxHP));
}
Frame state = new()
{
Hp = (float)hp / mh,
Mp = (float)mp / Math.Max(mm, 1),
Target = (float)target.HP / target.MaxHP,
Mode = profile.Mode,
Boss = profile.Mode is Mode.Boss or Mode.UltraParty,
Party = party,
Enemies = enemies,
Seconds = (now - start) / 1000f
};
for (int i = 0; i < profile.Auras.Length; i++)
{
state.Aura[i] = stacks(profile.Auras[i], false);
if (state.Aura[i] > 0)
support = 1;
}
int ready = 0;
bool starved = false;
for (int i = 0; i < 6 && i < skills.Length; i++)
{
var s = skills[i];
if (s == null || s.Locked || i == 5 && !host.Options.Potion)
continue;
if (s.LastUse != stamp[i])
{
if (stamp[i] != 0)
last[i] = now;
stamp[i] = s.LastUse;
}
float age = last[i] == 0 ? 30 : (now - last[i]) / 1000f;
state.Age[i] = age;
state.Cooldown[i] = s.Cooldown <= 0 ? 0 : 1 - age * 1000 / s.Cooldown;
if ((r.Slots & (1 << i)) == 0)
continue;
if (s.MP > mp)
{
starved = true;
continue;
}
if (Mask.Ready(i, s.IsOk, s.Locked, bot.Skills.CanUseSkill(i), mp, s.MP, host.Options.Potion))
ready |= 1 << i;
}
if (ready == 0)
{
if (starved)
dry++;
return (-1, -1);
}
int valid = 0, first = -1, urgent = -1, aura = -1;
bool wait = false;
for (int j = 0; j < r.Steps.Length; j++)
{
int i = (cursor + j) % r.Steps.Length;
var step = r.Steps[i];
int a = step.SkillId;
if (a >= skills.Length || skills[a] == null || skills[a].Locked || (a == 5 && !host.Options.Potion))
continue;
if (!r.Allows(i, hp, mh, mp, mm, stacks, partyHp))
continue;
if ((ready & (1 << a)) == 0)
{
if (j == 0 && r.Timeout > 0 && !step.SkipOnMatch && skills[a].MP <= mp)
{
if (blockedAt == 0)
blockedAt = now;
wait = now - blockedAt < r.Timeout;
}
continue;
}
if (first < 0)
first = i;
if ((valid & (1 << a)) == 0)
positions[a] = i;
valid |= 1 << a;
if(host.Options.AuraPriority && aura<0 && Expiring(step)) aura=i;
if (step.Rules != null)
foreach (var rule in step.Rules)
if (rule.Type is "Health" or "PartyHealth" && rule.Comparison == "less" && urgent < 0)
urgent = i;
}
if (wait && urgent < 0)
return (-1, -1);
if (first < 0)
{
if (starved)
dry++;
return (-1, -1);
}
blockedAt = 0;
var x = state.Encode();
int preferred = r.Steps[first].SkillId;
int mask = urgent >= 0 ? 1 << r.Steps[urgent].SkillId : valid | (waits < 2 ? 64 : 0);
Train(x, mask, false, false, state.Seconds);
if (urgent < 0 && aura>=0 && !plan.Control && r.Delay[first]==0 && r.Steps[first].Rules?.Any(z=>z.Type is "Health" or "PartyHealth" or "Wait")!=true) urgent=aura;
int action = urgent >= 0 ? r.Steps[urgent].SkillId : plan.Control ? preferred : profile.Policy.Models[plan.Arm].Pick(x, cursor, mask, preferred, plan.Epsilon, rng);
if (action == 6)
{
waits++;
prev = x;
prevStep = cursor;
prevAction = 6;
wasted++;
until = now + 250;
return (-1, -1);
}
waits = 0;
proposed = urgent >= 0 ? urgent : positions[action];
prev = x;
prevStep = cursor;
return (proposed, action);
}
public bool? ShouldUseSkill(int index, bool canUse)
{
if (delegated)
return Original.ShouldUseSkill(index, canUse);
if (!canUse || active == null || index != proposed || !host.Options.Enabled || bot.Combat.StopAttacking)
return false;
var r = active.Profile.Rotations[active.Plan.Arm];
int a = r.Steps[index].SkillId;
long now = Environment.TickCount64;
if (length < trace.Length)
trace[length++] = index;
casts++;
prevAction = a;
cursor = (index + 1) % r.Steps.Length;
last[a] = now;
until = now + Math.Max(80, r.Delay[index]);
proposed = -1;
return true;
}
}
