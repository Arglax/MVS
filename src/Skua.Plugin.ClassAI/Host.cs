using System.Text;
using System.Threading.Channels;
using Skua.Core.Interfaces;
using Skua.Core.Models;
using Skua.Core.Models.Skills;
using Skua.Core.Skills;
namespace RotationLab;
public sealed record Settings(bool Enabled = false, int Selection = 0, float Exploration = .15f, bool Potion = false, int HpFloor = 55, int MpFloor = 12, bool AuraPriority = true, bool Farm5k = false, string SavedClass = "", string SavedMode = "", bool Record = true, bool Share = true);
internal sealed record Profile(string Name, int Rank, string Gear, int Enemy, Mode Mode, Rotation[] Rotations, string[] Auras, string Path, Policy Policy, bool Generated, string Arena = "", string SavedMode = "");
internal sealed record Snapshot(Profile Profile, Plan Plan, float Basis, string Status);
internal enum Op
{
Step, End, Settings, Flush, Reload, Lock, Reset, Export, Import
}
internal readonly record struct Work(Op Kind, Snapshot? View = null, Transition T = default, float Dps = 0, bool Alive = false, float Seconds = 0, string? Text = null, int[]? Trace = null, float RawDps = 0, float Kpm = 0, int Credits = 0);
internal sealed class Runtime(IScriptInterface bot)
{
readonly Channel<Work> queue = Channel.CreateBounded<Work>(new BoundedChannelOptions(96) { SingleReader = true, AllowSynchronousContinuations = false, FullMode = BoundedChannelFullMode.Wait });
internal volatile Settings Options = new();
internal volatile Snapshot? Current;
internal IAdvancedSkillContainer? SkillSets;
internal volatile PackSample? Pack;
internal volatile string FarmStatus = "";
internal volatile string CombatStatus = "";
internal volatile string Message = "Loading settings…", Output = "";
internal volatile bool Ready, Closed;
internal volatile Weights Reward = new();
internal volatile int Dropped;
internal volatile SkillInfo[]? Skills;
internal volatile string? EquippedClass;
internal readonly IScriptInterface Bot = bot;
readonly AutoResetEvent wake = new(false);
string root = "", config = "", rewardFile = "";
Seed[] seeds = []; Profile? profile; Provider? provider;
long nextInspection, lastSave; bool dirty; int counter;
Recorder? recorder; Dataset? data; SharedSet? shared;
List<Episode> fights = []; string fightsClass = "", gearId = ""; long gearAt; int watched;
internal volatile Advice? Mined;
internal volatile Advice[] Picks = [];
internal volatile int Recorded;
public void Send(Work w)
{
if (!queue.Writer.TryWrite(w))
{
Dropped++;
return;
}
wake.Set();
}
public void Set(Settings settings)
{
Options = settings;
Send(new(Op.Settings));
}
public void Close()
{
Closed = true;
wake.Set();
}
public void Start() => _ = Task.Run(Loop);
void Loop()
{
try
{
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
root = Path.Combine(ClientFileSources.SkuaDIR, "ClassAI");
config = Path.Combine(ClientFileSources.SkuaOptionsDIR, "ClassAI.json");
Options = Disk.Read<Settings>(config) ?? new();
rewardFile = Path.Combine(root, "rewards.json");
Reward = Disk.Read<Weights>(rewardFile) ?? new();
Disk.Write(rewardFile, Reward);
seeds = Seed.Load();
data = new(root);
shared = Disk.Read<SharedSet>(Path.Combine(root, "recommendations.json")) ?? Seed.Shared();
recorder = new(this);
Ready = true;
Message = "";
while (!Closed)
{
try
{
while (queue.Reader.TryRead(out var w))
Process(w);
if (Options.Record)
recorder.Tick(Environment.TickCount64);
else
recorder.Abandon();
if (!Options.Enabled || !Bot.Skills.TimerRunning)
{
Detach();
Save();
if(!Options.Enabled){Current=null;profile=null;FarmStatus="";}
Skills = null;
EquippedClass = null;
}
else
{
if (provider?.Stopped == true) Detach();
if (provider == null || Bot.Skills.OverrideProvider != provider)
Attach();
if (Environment.TickCount64 >= nextInspection)
{
nextInspection = Environment.TickCount64 + 600;
Inspect();
}
}
if (dirty && Environment.TickCount64 - lastSave > 5000)
Save();
}
catch (Exception ex) { Message = ex.Message; nextInspection = Environment.TickCount64 + 1000; }
wake.WaitOne(Options.Enabled ? 120 : recorder.Tracking ? 300 : 500);
}
Detach();
while (queue.Reader.TryRead(out var w))
Process(w);
Save();
Disk.Write(config, Options);
recorder.Unsubscribe();
data.Flush(true, Environment.TickCount64);
}
catch (Exception ex) { Message = "Stopped • " + ex.Message; }
finally { try { Detach(); } catch { } }
}
void Attach()
{
var s = Bot.Skills;
provider?.Unsubscribe();
var original = s.OverrideProvider;
if (original == null && s.BaseProvider == null)
{
provider = null;
return;
}
provider = new Provider(this, original ?? s.BaseProvider, original == null);
s.SetProvider(provider);
nextInspection = 0;
}
void Detach()
{
if (provider == null)
return;
var p = provider;
provider = null;
p.Unsubscribe();
if (Bot.Skills.OverrideProvider != p)
return;
if (p.WasBase)
{
Bot.Skills.OverrideProvider = null;
Bot.Skills.UseBaseProvider();
}
else
Bot.Skills.SetProvider(p.Original);
}
string Gear() => Disk.Id(string.Join("/", Bot.Inventory.Items.Where(i => i.Equipped).OrderBy(i => i.ID).Select(i => $"{i.ID}:{i.EnhancementPatternID}:{i.EnhancementLevel}:{i.ProcID}")));
Mode Selected(string n) => Options.Selection is >= 1 and <= 5 ? (Mode)(Options.Selection - 1) :
n.Equals("Legion Revenant", StringComparison.OrdinalIgnoreCase) ? Mode.Farm : n.StartsWith("Void Highlord", StringComparison.OrdinalIgnoreCase) ? Mode.Boss :
n is "Healer" or "Lord of Order" or "StoneCrusher" or "ArchPaladin" or "Paladin" or "LightCaster" ? Mode.Support : Mode.Solo;
internal string GearId(long now)
{
if (profile != null)
return profile.Gear;
if (gearId.Length == 0 || now - gearAt > 60000)
{
gearId = Gear();
gearAt = now;
}
return gearId;
}
internal void Store(Episode e)
{
if (data == null)
return;
data.Add(e, Options.Share, Environment.TickCount64);
Recorded = data.Stored;
if (fightsClass.Equals(e.c, StringComparison.OrdinalIgnoreCase))
{
fights.Add(e);
if (fights.Count > 4000)
fights.RemoveRange(0, 500);
}
Advise(e.c, e.mid);
}
internal void Watching(string cls, int monster)
{
if (monster != watched || !fightsClass.Equals(cls, StringComparison.OrdinalIgnoreCase))
Advise(cls, monster);
}
void Advise(string cls, int monster)
{
if (data == null)
return;
if (!fightsClass.Equals(cls, StringComparison.OrdinalIgnoreCase))
{
fights = data.Load(cls);
fightsClass = cls;
}
watched = monster;
Mined = Advisor.Mine(fights, cls, monster);
Picks = Advisor.Lookup(shared, cls, monster, Selected(cls).ToString());
}
string ImportPath(string name, Mode mode) => Path.Combine(root, "imports", Disk.Safe(name), mode + ".json");
void Inspect()
{
var p = Bot.Player;
if (!p.Alive || !p.Playing)
return;
var target = p.Target;
var name = p.CurrentClass?.Name?.Trim();
EquippedClass = name;
Skills = p.Skills;
if (string.IsNullOrEmpty(name))
return;
var mode = Selected(name);
if (!string.IsNullOrEmpty(Options.SavedClass) && !Options.SavedClass.Equals(name,StringComparison.OrdinalIgnoreCase)) { Save(); Current=null; profile=null; return; }
int rank = p.CurrentClassRank;
string arena = ""; if (mode != Mode.Farm) FarmStatus="";
int enemy = target?.ID ?? 0;
if (mode == Mode.Farm) {
arena = $"{Bot.Map.Name}|{Bot.Map.RoomID}|{p.Cell}|{Options.Farm5k}";
var monsters = Bot.Monsters.CurrentMonsters;
Pack = PackSample.Capture(arena, monsters, Options.Farm5k, Bot.Map.CellPlayers?.Count ?? 0);
if(Pack.Mobs.Length == 0) { Current = null; FarmStatus="No eligible enemies in cell."; return; }
enemy = -1;
} else if(target == null || !target.Alive) return;
string savedMode = Options.SavedMode;
var saved = SkillSets?.GetClassModeSkills(name, savedMode.Length>0?savedMode:mode switch {Mode.Farm=>"Farm",Mode.Boss=>"Atk",Mode.Support=>"Supp",Mode.UltraParty=>"Ultra",_=>"Solo"})
?? SkillSets?.GetClassModeSkills(name,"Base");
if(saved!=null)savedMode=saved.ClassUseMode.ToString();
string gear = profile == null || counter++ % 6 == 0 || profile.Name != name ? Gear() : profile.Gear;
if (Current != null && profile != null && profile.Name == name && profile.Mode == mode && profile.Rank == rank && profile.Enemy == enemy && profile.Gear == gear && profile.Arena == arena && profile.SavedMode == savedMode)
return;
Save();
Current = null;
profile = null;
var set = Seed.Select(seeds, name, mode);
if(saved!=null) {
string line=saved.SaveString;
try { _=new Rotation(line,name); set=[new Seed(name,mode.ToString(),line,[]), ..set.Where(x=>x.skua_line!=line).Take(6)]; }
catch (FormatException) { Message="Selected Skills row contains unsupported conditions. Using sourced candidates."; }
}
bool generated = set.Length == 0;
if (generated)
{
var slots = Skills;
if (slots == null)
return;
var order = Enumerable.Range(1, Math.Min(4, Math.Max(0, slots.Length - 1))).Where(i => slots[i] != null && !slots[i].Locked && !string.IsNullOrWhiteSpace(slots[i].Description)).OrderBy(i => slots[i].Cooldown).ThenBy(i => slots[i].MP).ToArray();
if (order.Length == 0)
return;
set = [new(name, mode.ToString(), $"Base={name}={string.Join(" | ", order)}=Use if Available", [])];
}
string? extra = Disk.Read<string>(ImportPath(name, mode));
if (extra != null && !set.Any(r => r.skua_line == extra))
set = [.. set, new(name, mode.ToString(), extra, [])];
var rotations = set.Select(x => new Rotation(x.skua_line, name)).ToArray();
string id = Disk.Id(string.Join("\n", set.Select(x => x.skua_line)));
var path = Path.Combine(root, "policies", Disk.Safe(name), $"r{rank}-{gear}-{id}", (mode==Mode.Farm?Disk.Id(arena):enemy.ToString()), mode + ".json");
string key = $"{name}|{rank}|{gear}|{mode}|{enemy}|{Disk.Id(arena)}|{id}";
var policy = Policy.Restore(path, key, rotations);
var auraPath = Path.Combine(root, "auras", Disk.Safe(name) + ".json");
var auras = Disk.Read<string[]>(auraPath) ?? set.SelectMany(s => s.auras).Distinct().Take(4).ToArray();
if (!File.Exists(auraPath))
Disk.Write(auraPath, auras);
profile = new(name, rank, gear, enemy, mode, rotations, auras.Where(a => !string.IsNullOrWhiteSpace(a)).Take(4).ToArray(), path, policy, generated, arena, savedMode);
Publish();
}
void Publish()
{
if (profile == null)
return;
var p = profile.Policy;
var plan = p.Plan(Options.Exploration);
var c = p.Recent(true);
var t = p.Recent(false);
string status = $"{profile.Name}  ·  {profile.Mode}  ·  {p.Stage}{(p.Locked ? "  • locked" : "")}\n{p.Fights} fights   ε {plan.Epsilon:F3}   {(profile.Mode==Mode.Farm?"Farm score":"DPS")} {t.Mean:F0} / base {c.Mean:F0}\n{(profile.Generated ? "generated • " : "")}{profile.Rotations[plan.Arm].Line}";
Current = new(profile, plan, (float)c.Mean, status);
}
void Save()
{
if (profile != null && dirty)
{
Disk.Write(profile.Path, profile.Policy);
lastSave = Environment.TickCount64;
dirty = false;
}
}
internal string Root => root;
void Process(Work w)
{
if (w.Kind == Op.Settings)
{
Disk.Write(config, Options);
if (!Options.Share)
data?.Forget();
if (profile != null && (profile.Mode != Selected(profile.Name) || (Options.SavedClass.Length>0 && Options.SavedClass!=profile.Name) || (Options.SavedMode.Length>0 && Options.SavedMode!=profile.SavedMode)))
{
Save();
profile = null;
Current = null;
}
else
Publish();
nextInspection = 0;
return;
}
if (w.Kind == Op.Flush)
{
Save();
data?.Flush(true, Environment.TickCount64);
Disk.Write(config, Options);
if (!Bot.Skills.TimerRunning)
Current = null;
return;
}
if (w.Kind == Op.Reload)
{
Save();
Reward = Disk.Read<Weights>(rewardFile) ?? Reward;
if (profile != null && Current == null)
profile = profile with
{
Policy = Policy.Restore(profile.Path, profile.Policy.Key, profile.Rotations)
};
nextInspection = 0;
Publish();
return;
}
if (profile == null || w.View?.Profile != profile)
return;
var p = profile.Policy;
var plan = w.View.Plan;
switch (w.Kind)
{
case Op.Step:
if (plan.Train && p.Round == plan.Round && !p.Locked)
{
p.Models[plan.Arm].Learn(w.T);
dirty = true;
}
break;
case Op.End:
var r = profile.Rotations[plan.Arm];
string? line = w.Trace is { Length: > 0 } ? r.Export(w.Trace) : null;
if (line?.Length > 8000)
line = null;
p.Finish(plan, w.Dps, w.Alive, w.Seconds, line, w.RawDps, w.Kpm, w.Credits);
dirty = true;
Publish();
Save();
break;
case Op.Lock:
if (!p.Locked && p.Stage != Stage.Approved)
{
Message = "Requires a successful 30 + 30 fight comparison.";
return;
}
p.Locked = !p.Locked;
dirty = true;
Publish();
Save();
Message = p.Locked ? "Locked. Safety stays active." : "Unlocked.";
break;
case Op.Reset:
var folder = Path.Combine(root, "policies", Disk.Safe(profile.Name));
Current = null;
profile = null;
dirty = false;
if (Directory.Exists(folder))
Directory.Move(folder, folder + ".reset-" + Guid.NewGuid().ToString("N"));
nextInspection = 0;
Message = "Class reset. Old policies archived.";
break;
case Op.Export:
var text = p.Best ?? profile.Rotations[p.Arms.Choose(false)].Line;
_ = new Rotation(text, profile.Name);
Disk.Atomic(Path.Combine(root, "export", "AdvancedSkills.txt"), Encoding.UTF8.GetBytes(text + "\n"));
Disk.Write(Path.Combine(root, "export", "AdvancedSkills.json"), AdvancedSkillsParser.ParseTextToJson(text));
Output = Disk.Code(text);
Message = p.Best == null ? "Baseline exported." : "Best observed sequence exported.";
break;
case Op.Import:
string incoming = Disk.Decode(w.Text ?? "");
_ = new Rotation(incoming, profile.Name);
Disk.Write(ImportPath(profile.Name, profile.Mode), incoming);
Save();
profile = null;
Current = null;
nextInspection = 0;
Message = "Imported as a candidate.";
break;
}
}
}
