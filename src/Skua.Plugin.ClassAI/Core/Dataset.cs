using System.Text;
using System.Text.Json;
namespace RotationLab;
public sealed record Episode(int v, string c, int r, string g, string src, string map, int mid, string mn, int mhp,
float dur, int dmg, bool kill, bool alive, int party, int[] cd, int[] mp, int[] seq, long t, string u = "")
{
public const int Stride = 5, MaxCasts = 64;
public float Dps() => dur > 0 ? dmg / dur : 0;
public int Casts() => seq.Length / Stride;
public int Slot(int cast) => seq[cast * Stride];
public bool Valid() => v == 1 && !string.IsNullOrWhiteSpace(c) && c.Length <= 60 && seq is { Length: >= 2 * Stride } && seq.Length % Stride == 0
&& seq.Length <= MaxCasts * Stride && dur is > 0 and < 3600 && dmg > 0 && mhp > 0 && float.IsFinite(dur);
}
public sealed record Advice(string Line, int Fights, float Dps, float AllDps, float Seconds, string Source, int Players = 1, string Monster = "");
public sealed record SharedItem(string c, int mid, string mn, string use, string line, float dps, int n, int players);
public sealed record SharedSet(int v, string built, SharedItem[] items);
public sealed class Dataset(string root)
{
const long MaxFile = 4_000_000;
const int BatchSize = 100, BatchBytes = 180_000, MaxOutbox = 30;
readonly List<string> pending = [];
long pendingSince; int pendingBytes;
public string FilePath => Path.Combine(root, "dataset", "episodes.jsonl");
public string OutboxPath => Path.Combine(root, "outbox");
public int Stored { get; private set; }
public void Add(Episode e, bool share, long now)
{
if (!e.Valid())
return;
string line = JsonSerializer.Serialize(e);
string file = FilePath;
Directory.CreateDirectory(Path.GetDirectoryName(file)!);
if (File.Exists(file) && new FileInfo(file).Length > MaxFile)
File.Move(file, Path.ChangeExtension(file, ".1.jsonl"), true);
File.AppendAllText(file, line + "\n", new UTF8Encoding(false));
Stored++;
if (!share)
return;
if (pending.Count == 0)
pendingSince = now;
pending.Add(line);
pendingBytes += line.Length + 1;
Flush(false, now);
}
public void Flush(bool force, long now)
{
if (pending.Count == 0)
return;
bool due = pending.Count >= BatchSize || pendingBytes >= BatchBytes || pending.Count >= 10 && now - pendingSince > 600_000 || force && pending.Count >= 5;
if (!due)
return;
Directory.CreateDirectory(OutboxPath);
string name = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8]}.jsonl";
Disk.Atomic(Path.Combine(OutboxPath, name), Encoding.UTF8.GetBytes(string.Join("\n", pending) + "\n"));
pending.Clear();
pendingBytes = 0;
var files = Directory.GetFiles(OutboxPath, "*.jsonl").OrderBy(f => f, StringComparer.Ordinal).ToArray();
for (int i = 0; i < files.Length - MaxOutbox; i++)
try { File.Delete(files[i]); } catch (IOException) { }
}
public void Forget()
{
pending.Clear();
pendingBytes = 0;
try
{
if (Directory.Exists(OutboxPath))
foreach (string f in Directory.GetFiles(OutboxPath, "*.jsonl"))
File.Delete(f);
}
catch (IOException) { }
}
public List<Episode> Load(string cls, int max = 4000)
{
List<Episode> list = [];
foreach (string file in new[] { Path.ChangeExtension(FilePath, ".1.jsonl"), FilePath })
{
if (!File.Exists(file))
continue;
try
{
foreach (string line in File.ReadLines(file))
{
if (line.Length < 20 || !line.Contains(cls, StringComparison.OrdinalIgnoreCase))
continue;
try
{
var e = JsonSerializer.Deserialize<Episode>(line);
if (e != null && e.Valid() && e.c.Equals(cls, StringComparison.OrdinalIgnoreCase))
list.Add(e);
}
catch (JsonException) { }
}
}
catch (IOException) { }
}
if (list.Count > max)
list.RemoveRange(0, list.Count - max);
return list;
}
}
public static class Advisor
{
public static Advice? Mine(IEnumerable<Episode> all, string cls, int monster, int minFights = 5, string source = "yours")
{
var won = all.Where(e => e.kill && e.alive && e.mid == monster && e.c.Equals(cls, StringComparison.OrdinalIgnoreCase))
.Select(e => (e, slots: Slots(e))).Where(x => x.slots.Length >= 2).OrderByDescending(x => x.e.Dps()).ToArray();
if (won.Length < minFights)
return null;
var top = won.Take(Math.Max(3, (int)Math.Ceiling(won.Length * .3))).ToArray();
int[] sizes = top.Select(x => x.slots.Length).OrderBy(n => n).ToArray();
int length = Math.Clamp(sizes[sizes.Length / 2], 2, 16);
List<int> order = new(length);
Span<int> votes = stackalloc int[6];
for (int pos = 0; pos < length; pos++)
{
votes.Clear();
int best = 0;
foreach (var (_, slots) in top)
if (pos < slots.Length && ++votes[slots[pos]] > votes[best])
best = slots[pos];
if (best == 0)
break;
order.Add(best);
}
if (order.Count < 2)
return null;
int period = order.Count;
for (int l = 1; l <= order.Count / 2; l++)
{
bool repeats = true;
for (int i = l; i < order.Count && repeats; i++)
repeats = order[i] == order[i % l];
if (repeats)
{
period = l;
break;
}
}
var final = period >= 2 ? order.Take(period) : order;
string line = $"Mined={cls.Trim()}={string.Join(" | ", final)}=Use if Available";
return new(line, won.Length, top.Average(x => x.e.Dps()), won.Average(x => x.e.Dps()), top.Average(x => x.e.dur), source,
Math.Max(1, won.Select(x => x.e.u).Where(u => u.Length > 0).Distinct().Count()), won[0].e.mn);
}
static int[] Slots(Episode e)
{
List<int> s = new(e.Casts());
for (int i = 0; i < e.Casts(); i++)
if (e.Slot(i) is >= 1 and <= 4)
s.Add(e.Slot(i));
return s.ToArray();
}
public static Advice[] Lookup(SharedSet? set, string cls, int monster, string use)
{
if (set?.items == null)
return [];
var mine = set.items.Where(i => i.c.Equals(cls, StringComparison.OrdinalIgnoreCase)).ToArray();
var hit = mine.Where(i => i.mid == monster && monster > 0).ToArray();
if (hit.Length == 0)
hit = mine.Where(i => i.mid == 0 && i.use.Equals(use, StringComparison.OrdinalIgnoreCase)).ToArray();
return hit.OrderByDescending(i => i.dps).Take(3)
.Select(i => new Advice(i.line, i.n, i.dps, 0, 0, "shared", i.players, i.mid == 0 ? i.use : i.mn)).ToArray();
}
}
