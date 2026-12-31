using System.Collections.Concurrent;
using Skua.Core.Interfaces;
using Skua.Core.Models.Skills;
namespace RotationLab;
internal sealed class Recorder
{
readonly Runtime host;
readonly IScriptInterface bot;
readonly ConcurrentQueue<int> kills = new();
readonly long[] stamp = new long[6];
readonly List<(long At, int Slot)> fresh = new(6);
readonly List<int> seq = new(Episode.MaxCasts * Episode.Stride);
int dead, map = -1, monster, maxHp, firstHp, lastHp, party, rank;
long start, firstCast, lastSeen, lastSkills, next;
string name = "", room = "", cls = "", source = "manual";
int[] cd = [], mp = [];
internal bool Tracking { get; private set; }
internal int Monster => Tracking ? monster : 0;
public Recorder(Runtime runtime)
{
host = runtime;
bot = runtime.Bot;
bot.Events.MonsterKilled += Kill;
bot.Events.PlayerDeath += Death;
}
void Kill(int id) { if (kills.Count < 64) kills.Enqueue(id); }
void Death() => Volatile.Write(ref dead, 1);
public void Unsubscribe()
{
bot.Events.MonsterKilled -= Kill;
bot.Events.PlayerDeath -= Death;
}
public void Abandon()
{
Tracking = false;
kills.Clear();
Volatile.Write(ref dead, 0);
}
public void Tick(long now)
{
if (now < next)
return;
next = now + (Tracking ? 300 : 900);
var p = bot.Player;
if (!p.Playing)
{
Abandon();
return;
}
bot.Flash.BeginReadCycle("classai-record");
while (kills.TryDequeue(out int id))
if (Tracking && id == map)
Finish(true, true, now);
if (Interlocked.Exchange(ref dead, 0) != 0 && Tracking)
Finish(false, false, now);
var target = p.Target;
if (target == null || !target.Alive || target.MaxHP <= 0)
{
if (Tracking && now - lastSeen > 2000)
Finish(lastHp <= 0, true, now);
return;
}
if (Tracking && target.MapID != map)
Finish(false, true, now);
var skills = p.Skills;
if (skills == null || skills.Length < 2)
return;
if (!Tracking)
{
cls = p.CurrentClass?.Name?.Trim() ?? "";
if (cls.Length == 0)
return;
rank = p.CurrentClassRank;
map = target.MapID;
monster = target.ID;
name = target.Name ?? "";
maxHp = target.MaxHP;
firstHp = target.HP;
room = bot.Map.Name ?? "";
party = Math.Clamp(bot.Map.CellPlayers?.Count ?? 1, 1, 99);
source = !bot.Skills.TimerRunning ? "manual" : host.Options.Enabled && host.Current is { Plan.Control: false } ? "ai" : "timer";
cd = Describe(skills, s => s.Cooldown);
mp = Describe(skills, s => s.MP);
start = now;
firstCast = 0;
seq.Clear();
Tracking = true;
next = now + 300;
host.Watching(cls, monster);
}
lastSeen = now;
lastHp = target.HP;
bool stale = now - lastSkills > 1500;
long clock = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
lastSkills = now;
fresh.Clear();
for (int i = 1; i < 6 && i < skills.Length; i++)
{
var s = skills[i];
if (s == null || s.LastUse == stamp[i])
continue;
if (s.LastUse > 0 && (!stale || Math.Abs(clock - s.LastUse) <= 1500))
fresh.Add((s.LastUse, i));
stamp[i] = s.LastUse;
}
if (fresh.Count == 0)
return;
fresh.Sort();
int hp = Percent(p.Health, p.MaxHealth), mana = Percent(p.Mana, p.MaxMana), foe = Percent(target.HP, target.MaxHP);
foreach (var (at, slot) in fresh)
{
if (seq.Count >= Episode.MaxCasts * Episode.Stride)
break;
if (firstCast == 0)
firstCast = at;
seq.Add(slot);
seq.Add((int)Math.Clamp(at - firstCast, 0, 3_600_000));
seq.Add(hp);
seq.Add(mana);
seq.Add(foe);
}
}
static int Percent(int value, int max) => max <= 0 ? 0 : (int)Math.Clamp(100L * value / max, 0, 100);
static int[] Describe(SkillInfo[] skills, Func<SkillInfo, int> field)
{
int[] a = new int[Math.Min(6, skills.Length)];
for (int i = 0; i < a.Length; i++)
a[i] = skills[i] == null ? 0 : Math.Max(0, field(skills[i]));
return a;
}
void Finish(bool kill, bool alive, long now)
{
Tracking = false;
float seconds = Math.Max(.25f, (now - start) / 1000f);
int damage = Math.Max(0, firstHp - (kill ? 0 : Math.Max(0, lastHp)));
if (seq.Count < 2 * Episode.Stride || seconds < .5f || damage <= 0 || !(kill || !alive || seconds >= 20))
return;
host.Store(new Episode(1, cls, rank, host.GearId(now), source, room, monster, name, maxHp, MathF.Round(seconds, 2), damage, kill, alive,
party, cd, mp, seq.ToArray(), DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
}
}
