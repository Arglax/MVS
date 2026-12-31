namespace RotationLab;
public readonly record struct Fight(float Dps, bool Alive, bool Control, int Arm, float Seconds, int Round, float RawDps = 0, float Kpm = 0, int Credits = 0);
public struct Stats
{
public int N, Survived; public double Mean, M2; public double Survival => N == 0 ? 0 : (double)Survived / N;
public void Add(Fight f)
{
N++;
if (f.Alive)
Survived++;
double d = f.Dps - Mean;
Mean += d / N;
M2 += d * (f.Dps - Mean);
}
public static bool Unsafe(Stats c, Stats t) => c.N > 0 && t.N > 0 && (t.Mean < .85 * c.Mean || t.Survival < .85 * c.Survival);
public static double P(Stats a, Stats b)
{
if (a.N < 2 || b.N < 2)
return 1;
double u = a.M2 / (a.N - 1) / a.N, v = b.M2 / (b.N - 1) / b.N;
if (u + v <= 0)
return a.Mean == b.Mean ? 1 : 0;
double df = (u + v) * (u + v) / (u * u / (a.N - 1) + v * v / (b.N - 1));
double angle = Math.Atan(Math.Abs(a.Mean - b.Mean) / Math.Sqrt((u + v) * df));
double Area(double from)
{
const int n = 512;
double h = (Math.PI / 2 - from) / n, s = 0;
for (int i = 0; i <= n; i++)
s += (i == 0 || i == n ? 1 : i % 2 == 0 ? 2 : 4) * Math.Pow(Math.Cos(from + h * i), df - 1);
return h * s / 3;
}
return Area(angle) / Area(0);
}
public static bool Promote(Stats c, Stats t) => c.N >= 30 && t.N >= 30 && t.Mean > c.Mean && t.Survival >= c.Survival && P(c, t) < .05;
}
public enum Stage
{
Calibrate, Train, Validate, Approved, Safe
}
public readonly record struct Plan(int Arm, bool Control, bool Train, float Epsilon, int Round);
public sealed class Policy
{
public int Schema { get; set; } = 1;
public string Key { get; set; } = "";
public int Fights
{
get; set;
}
public int Round
{
get; set;
}
public int PhaseCount
{
get; set;
}
public Stage Stage
{
get; set;
}
public int FrozenArm
{
get; set;
}
public float Scale { get; set; } = 1;
public bool Locked
{
get; set;
}
public string? Best
{
get; set;
}
public float BestDps
{
get; set;
}
public double Reference
{
get; set;
}
public double Survival
{
get; set;
}
public Bandit Arms { get; set; } = new();
public LinearQ[] Models { get; set; } = [];
public List<Fight> History { get; set; } = new(200);
public Policy()
{
}
public Policy(string key, Rotation[] rotations)
{
Key = key;
Arms = new(rotations.Length);
Models = rotations.Select(r => new LinearQ(r)).ToArray();
}
public static Policy Restore(string path, string key, Rotation[] r)
{
var p = Disk.Read<Policy>(path);
try
{
if (p != null && p.Schema == 1 && p.Key == key && p.History.Count <= 200 && p.Arms.Count.Length == r.Length && p.Arms.Sum.Length == r.Length && p.Models.Length == r.Length && p.FrozenArm >= 0 && p.FrozenArm < r.Length && p.Models.Select((m, i) => m.W.Length == r[i].Steps.Length * 210 && m.W.All(float.IsFinite)).All(ok => ok))
return p;
}
catch (NullReferenceException) { }
return new(key, r);
}
public Stats Recent(bool control, int last = 20, bool round = false)
{
Stats s = default;
for (int i = History.Count - 1; i >= 0 && s.N < last; i--)
{
var f = History[i];
if (f.Control == control && (!round || f.Round == Round))
s.Add(f);
}
if (control && !round && s.N == 0 && Reference > 0)
s = new Stats { N = 10000, Mean = Reference, Survived = (int)Math.Round(Survival * 10000) };
return s;
}
public Plan Plan(float cap)
{
bool control = Stage is Stage.Calibrate or Stage.Safe || Stage == Stage.Validate && PhaseCount % 2 == 0 || Stage == Stage.Train && PhaseCount % 5 == 4;
bool train = !control && Stage == Stage.Train && !Locked;
int arm = control ? 0 : train ? Arms.Choose(true) : FrozenArm;
float eps = train ? Math.Max(.02f, Math.Clamp(cap, .02f, .15f) * Scale * MathF.Exp(-Fights / 65f)) : 0;
return new(arm, control, train, eps, Round);
}
void Enter(Stage s)
{
Stage = s;
Round++;
PhaseCount = 0;
}
public void Finish(Plan plan, float dps, bool alive, float seconds, string? sequence, float rawDps = 0, float kpm = 0, int credits = 0)
{
if (plan.Round != Round || !float.IsFinite(dps) || dps < 0)
return;
var c = Recent(true);
Reference = c.Mean;
Survival = c.Survival;
if (History.Count == 200)
History.RemoveAt(0);
History.Add(new(dps, alive, plan.Control, plan.Arm, seconds, Round, rawDps, kpm, credits));
Fights++;
PhaseCount++;
if (!plan.Control)
{
if (plan.Train)
Arms.Add(plan.Arm, alive ? .7 * dps / (dps + Math.Max(1, c.Mean)) + .3 / (1 + seconds / 10) : 0);
if (Stats.Unsafe(c, Recent(false, 20, true)))
{
Scale = Math.Max(.14f, Scale * .5f);
Locked = false;
Best = null;
BestDps = 0;
Enter(Stage.Safe);
return;
}
if (alive && sequence != null && dps > BestDps && !Locked)
{
Best = sequence;
BestDps = dps;
}
}
if (Locked)
return;
switch (Stage)
{
case Stage.Safe or Stage.Calibrate when PhaseCount >= 10:
Enter(Stage.Train);
break;
case Stage.Train when PhaseCount >= 70:
FrozenArm = Arms.Choose(false);
Best = null;
BestDps = 0;
Enter(Stage.Validate);
break;
case Stage.Validate when PhaseCount >= 60:
Enter(Stats.Promote(Recent(true, 30, true), Recent(false, 30, true)) ? Stage.Approved : Stage.Train);
break;
}
}
}
