using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Skua.Core.Skills;
using Skua.Core.Models.Skills;
namespace RotationLab;
public enum Mode
{
Solo, Boss, Farm, UltraParty, Support
}
public record Seed(string @class, string mode, string skua_line, string[] auras, int[]? mp = null, float[]? cd = null)
{
public static Seed[] Load()
{
using var s = typeof(Seed).Assembly.GetManifestResourceStream("baselines.json")!;
return JsonSerializer.Deserialize<Seed[]>(s)!;
}
public static SharedSet? Shared()
{
using var s = typeof(Seed).Assembly.GetManifestResourceStream("recommendations.json");
try { return s == null ? null : JsonSerializer.Deserialize<SharedSet>(s); }
catch (JsonException) { return null; }
}
public static Seed[] Select(Seed[] all, string name, Mode mode)
{
var a = all.Where(x => x.@class.Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray();
var exact = a.Where(x => x.mode.Replace("-", "") == mode.ToString()).ToArray();
return (exact.Length > 0 ? exact : a).DistinctBy(x => x.skua_line.Split('=', 2)[1]).Take(7).ToArray();
}
}
public static class Disk
{
public static uint Crc(ReadOnlySpan<byte> bytes)
{
uint v = uint.MaxValue;
foreach (byte b in bytes)
{
v ^= b;
for (int j = 0; j < 8; j++)
v = (v >> 1) ^ ((v & 1) == 0 ? 0u : 0xedb88320u);
}
return ~v;
}
public static string Id(string text) => Crc(Encoding.UTF8.GetBytes(text)).ToString("X8");
public static string Code(string line) => "RL1." + Convert.ToBase64String(Encoding.UTF8.GetBytes(line)) + "." + Id(line);
public static string Decode(string code)
{
if (code.Length > 12000)
throw new FormatException("Too long");
code = code.Trim();
if (!code.StartsWith("RL1."))
return code;
var a = code.Split('.');
if (a.Length != 3)
throw new FormatException("Bad code");
var t = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(a[1]));
if (Id(t) != a[2])
throw new FormatException("CRC mismatch");
return t;
}
public static string Safe(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c is '-' or ' ' ? c : '_')).Trim();
public static void Atomic(string path, byte[] bytes)
{
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
string temp = path + Guid.NewGuid().ToString("N") + ".tmp";
try
{
using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
{
f.Write(bytes);
f.Flush(true);
}
File.Move(temp, path, true);
}
finally { if (File.Exists(temp)) File.Delete(temp); }
}
public static void Write<T>(string path, T value) => Atomic(path, JsonSerializer.SerializeToUtf8Bytes(value));
public static T? Read<T>(string path) where T : class
{
if (!File.Exists(path) || new FileInfo(path).Length > 5000000)
return null;
try
{
return JsonSerializer.Deserialize<T>(File.ReadAllBytes(path));
}
catch (JsonException) { return null; }
}
}
public sealed class Rotation
{
public readonly string Line, Prefix, Suffix;
public readonly string[] Tokens;
public readonly AdvancedSkillJson[] Steps;
public readonly int[] Delay;
public readonly int Timeout, Slots;
public readonly bool Vhl;
static readonly Regex syntax = new(@"^[0-5](?:\s*(?:(?:PH|H|M)[<>]\d{1,6}[%#]?|WW\d{1,5}|M?A[<>]""[^""=|]{1,96}""\s*\d{1,4}(?:\.\d{1,4})?(?:\s+(?:TARGET|SELF))?[&:]?))*\s*S?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
public Rotation(string line, string name)
{
if (line.Length > 8000 || line.Any(char.IsControl))
throw new FormatException("Expected one line.");
var p = line.Split('=').Select(s => s.Trim()).ToArray();
if (p.Length is < 3 or > 4 || !p[1].Equals(name, StringComparison.OrdinalIgnoreCase) || !Regex.IsMatch(p[0], @"^[\w -]{1,36}$"))
throw new FormatException("Check class and mode.");
Prefix = p[0] + "=" + p[1] + "=";
Line = line;
Suffix = p.Length == 4 ? "=" + p[3] : "=Use if Available";
if (!Suffix.Equals("=Use if Available", StringComparison.OrdinalIgnoreCase))
{
var match = Regex.Match(Suffix, @"^=(?:Wait for cooldown\s*)?(\d{1,5})$", RegexOptions.IgnoreCase);
if (!match.Success)
throw new FormatException("Bad timeout");
Timeout = Math.Min(10000, int.Parse(match.Groups[1].Value));
}
Tokens = p[2].Split('|').Select(x => x.Trim()).ToArray();
if (Tokens.Length is < 1 or > 64 || Tokens.Any(t => !syntax.IsMatch(t)))
throw new FormatException("Unknown condition.");
Steps = AdvancedSkillsParser.ParseSkillString(p[2]).ToArray();
if (Steps.Length != Tokens.Length)
throw new FormatException("Invalid rotation");
foreach (var s in Steps)
Slots |= 1 << s.SkillId;
Delay = Steps.Select(s => Math.Clamp(s.Rules?.FirstOrDefault(r => r.Type == "Wait")?.Timeout ?? 0, 0, 10000)).ToArray();
Vhl = name.StartsWith("Void Highlord", StringComparison.OrdinalIgnoreCase);
}
public string Export(int[] steps) => steps.Length == 0 ? Line : Prefix + string.Join(" | ", steps.Select(i => Tokens[i])) + Suffix;
public bool Allows(int index, int hp, int mh, int mp, int mm, Func<string, bool, int> stacks, int partyHp = 101)
{
var s = Steps[index];
if (Vhl && (s.SkillId is 1 or 3 && hp * 100L < mh * 30L || s.SkillId == 2 && mp < 20 || s.SkillId == 4 && mp < 50))
return false;
if (s.Rules == null)
return true;
bool any = false, or = s.MultiAuraOperator == "OR", multi = !or;
foreach (var r in s.Rules)
{
if (r.Type is "Wait" or "None")
continue;
float v = r.Type switch
{
"Health" => r.IsPercentage == false ? hp : hp * 100L / Math.Max(mh, 1),
"Mana" => r.IsPercentage == false ? mp : mp * 100L / Math.Max(mm, 1),
"PartyHealth" => partyHp,
"Aura" or "MultiAura" => stacks(r.AuraName ?? "", r.AuraTarget == "target"),
_ => float.NaN
};
if (r.Type == "PartyHealth" && (partyHp > 100 || r.IsPercentage == false))
return false;
bool pass = r.Comparison == "greater" ? v >= r.Value : v <= r.Value;
if (r.Type == "MultiAura")
{
any = true;
multi = or ? multi || pass : multi && pass;
}
else if (!pass)
return false;
}
return !any || multi;
}
}
