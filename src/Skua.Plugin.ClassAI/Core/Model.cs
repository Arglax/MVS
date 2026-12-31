using System.Runtime.CompilerServices;
namespace RotationLab;
[InlineArray(6)]
public struct Slots
{
private float first;
}
[InlineArray(30)]
public struct Vector
{
private float first;
}
public struct Frame
{
public float Hp, Mp, Target, Seconds; public bool Boss; public Mode Mode; public int Enemies, Party; public Slots Cooldown, Age, Aura;
static float Unit(float v) => float.IsFinite(v) ? Math.Clamp(v, 0, 1) : 0;
public readonly Vector Encode()
{
Vector x = default;
x[0] = 1;
x[1] = Unit(Hp);
x[2] = Unit(Mp);
x[3] = Unit(Target);
x[4] = Boss ? 1 : 0;
x[5] = Unit(Enemies / 10f);
x[6] = Unit(Party / 8f);
for (int i = 0; i < 5; i++)
{
x[7 + i] = Unit(Cooldown[i]);
x[12 + i] = Unit(Age[i] / 30);
}
for (int i = 0; i < 4; i++)
x[17 + i] = Unit(Aura[i] / 10);
x[21 + (int)Mode] = 1;
x[Target <= .2f ? 28 : Seconds < 3 ? 26 : 27] = 1;
x[29] = Unit(Cooldown[5]);
return x;
}
}
public record Weights(float Damage = 1, float Kill = 3, float Taken = 2, float Death = 10, float Starve = .25f, float Waste = .2f, float Support = .6f, float Speed = 2)
{
public float Score(float dmg, float basis, bool kill, float lost, bool died, int dry, int waste, float up, Mode mode, float sec)
{
float r = Damage * dmg / Math.Max(1, basis) + (kill ? Kill : 0) - Taken * lost - (died ? Death : 0) - Starve * dry - Waste * waste;
if (mode is Mode.Support or Mode.UltraParty)
r += Support * up;
if (kill && mode is Mode.Farm or Mode.Boss)
r += Speed / Math.Max(.25f, sec);
return Math.Clamp(r, -25, 25);
}
}
public static class Mask
{
public static bool Ready(int slot, bool ok, bool locked, bool ready, int mp, int cost, bool potion) => (uint)slot < 6 && (slot != 5 || potion) && ok && !locked && ready && mp >= Math.Max(0, cost);
}
public sealed class Bandit
{
public int[] Count { get; set; } = []; public double[] Sum { get; set; } = [];
public Bandit()
{
}
public Bandit(int n)
{
Count = new int[n];
Sum = new double[n];
}
public void Add(int i, double value)
{
Count[i]++;
Sum[i] += Math.Clamp(value, 0, 1);
}
public int Choose(bool explore)
{
int n = 0, best = 0;
double top = double.NegativeInfinity;
foreach (int c in Count)
n += c;
for (int i = 0; i < Count.Length; i++)
{
if (Count[i] == 0)
{
if (explore)
return i;
continue;
}
double u = Sum[i] / Count[i] + (explore ? Math.Sqrt(2 * Math.Log(n) / Count[i]) : 0);
if (u > top)
{
top = u;
best = i;
}
}
return best;
}
}
public readonly record struct Transition(Vector State, int Step, int Action, float Reward, Vector Next, int NextStep, int Mask, bool Terminal);
public sealed class LinearQ
{
public float[] W { get; set; } = []; public int Updates
{
get; set;
}
public LinearQ()
{
}
public LinearQ(Rotation r)
{
W = new float[r.Steps.Length * 210];
for (int pass = 0; pass < 8; pass++)
for (int i = 0; i < r.Steps.Length; i++)
{
int j = (7 * i + r.Steps[i].SkillId) * 30;
W[j] += .5f * (1 - W[j]);
}
}
float Value(in Vector x, int step, int a)
{
int j = (step * 7 + a) * 30;
float v = 0;
for (int i = 0; i < 30; i++)
v += W[j + i] * x[i];
return v;
}
public int Pick(in Vector x, int step, int mask, int preferred, float epsilon, Random rng)
{
if (mask == 0)
return 6;
if (epsilon > 0 && rng.NextDouble() < epsilon)
{
int n = rng.Next(System.Numerics.BitOperations.PopCount((uint)mask));
for (int i = 0; i < 7; i++)
if ((mask & (1 << i)) != 0 && n-- == 0)
return i;
}
int best = (mask & (1 << preferred)) != 0 ? preferred : System.Numerics.BitOperations.TrailingZeroCount((uint)mask);
float high = Value(x, step, best);
for (int i = 0; i < 7; i++)
if (i != best && (mask & (1 << i)) != 0)
{
float v = Value(x, step, i);
if (v > high)
{
high = v;
best = i;
}
}
return best;
}
public void Learn(in Transition t)
{
float next = 0;
if (!t.Terminal && t.Mask != 0)
{
next = float.NegativeInfinity;
for (int i = 0; i < 7; i++)
if ((t.Mask & (1 << i)) != 0)
next = Math.Max(next, Value(t.Next, t.NextStep, i));
}
float diff = Math.Clamp(t.Reward + .82f * next - Value(t.State, t.Step, t.Action), -12, 12);
float norm = 1;
var x = t.State;
for (int i = 0; i < 30; i++)
norm += x[i] * x[i];
int j = (t.Step * 7 + t.Action) * 30;
for (int i = 0; i < 30; i++)
W[j + i] = Math.Clamp(W[j + i] + .16f * diff * x[i] / norm, -30, 30);
Updates++;
}
}
