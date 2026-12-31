using Newtonsoft.Json;
using Skua.Core.Interfaces;
using Skua.Core.Models.Auras;
namespace Skua.Core.Scripts;
public partial class ScriptSelfAuras : IScriptSelfAuras
{
private readonly Lazy<IFlashUtil> _lazyFlash;
private readonly Lazy<IScriptPlayer> _lazyPlayer;
private IFlashUtil Flash => _lazyFlash.Value;
private IScriptPlayer Player => _lazyPlayer.Value;
public ScriptSelfAuras(Lazy<IFlashUtil> lazyFlash, Lazy<IScriptPlayer> lazyPlayer)
{
_lazyFlash = lazyFlash;
_lazyPlayer = lazyPlayer;
}
public List<Aura> Auras
{
get
{
string? auraData = Flash.Call("GetPlayerAura", Player.Username.ToLower());
if (string.IsNullOrWhiteSpace(auraData))
return new List<Aura>();
try
{
return JsonConvert.DeserializeObject<List<Aura>>(auraData) ?? new List<Aura>();
}
catch (JsonException)
{
return new List<Aura>();
}
}
}
public List<AuraSnapshot> Snapshots
{
get
{
string? data = Flash.Call("GetAuraSnapshots", nameof(SubjectType.Self));
try
{
return JsonConvert.DeserializeObject<List<AuraSnapshot>>(data ?? "[]") ?? new();
}
catch (JsonException)
{
return new();
}
}
}
public AuraSnapshot? GetAuraSnapshot(string auraName) =>
Snapshots.FirstOrDefault(a => a.Name.Equals(auraName, StringComparison.OrdinalIgnoreCase)
&& AuraExpiry.SnapshotActive(a));
public int GetAuraStacks(string auraName) => GetAuraSnapshot(auraName)?.Stacks ?? 0;
internal List<Aura> ActiveAuras => AuraExpiry.Active(Auras, () => Snapshots);
public Aura? GetAura(string auraName) => AuraExpiry.Find(Auras, auraName, () => Snapshots);
public bool HasActiveAura(string auraName)
{
return GetAura(auraName) != null;
}
public string GetPlayerAura(string playerName)
{
return Flash.Call("GetPlayerAura", playerName) ?? "[]";
}
public float GetAuraValue(string auraName) => GetAura(auraName)?.Value ?? AuraExpiry.NotFoundValue;
public bool HasAnyActiveAura(params string[] auraNames) => AuraExpiry.AnyActive(Auras, auraNames, () => Snapshots);
public bool TryGetAura(string auraName, out Aura? aura)
{
aura = GetAura(auraName);
return aura != null;
}
}
internal static class AuraExpiry
{
internal const float NotFoundValue = 444f;
private const long EarlyCheckMs = 100;
internal static bool SnapshotActive(AuraSnapshot a) =>
a.Persistent || a.Duration <= 0 || a.RemainingTime > 0.05;
private static bool MayHaveRunOut(Aura a, long nowMs) =>
!a.Passive && a.Duration > 0 && a.UnixTimeStamp > 0
&& nowMs >= a.UnixTimeStamp + a.Duration * 1000L - EarlyCheckMs;
private static bool Matches(Aura? a, string name) =>
a is not null && a.Name is not null && a.Name.Equals(name, StringComparison.OrdinalIgnoreCase);
private static bool IsLive(Aura a, long nowMs, ref List<AuraSnapshot>? snapshots, Func<List<AuraSnapshot>> readSnapshots)
{
if (!MayHaveRunOut(a, nowMs))
return true;
snapshots ??= readSnapshots() ?? new List<AuraSnapshot>();
AuraSnapshot? hud = snapshots.FirstOrDefault(s => s is not null && s.Name is not null
&& s.Name.Equals(a.Name, StringComparison.OrdinalIgnoreCase));
return hud is null || SnapshotActive(hud);
}
internal static Aura? Find(List<Aura> auras, string auraName, Func<List<AuraSnapshot>> readSnapshots)
{
long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
List<AuraSnapshot>? snapshots = null;
foreach (Aura a in auras)
{
if (Matches(a, auraName) && IsLive(a, now, ref snapshots, readSnapshots))
return a;
}
return null;
}
internal static List<Aura> Active(List<Aura> auras, Func<List<AuraSnapshot>> readSnapshots)
{
long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
List<AuraSnapshot>? snapshots = null;
List<Aura> active = new(auras.Count);
foreach (Aura a in auras)
{
if (a is not null && !string.IsNullOrEmpty(a.Name) && IsLive(a, now, ref snapshots, readSnapshots))
active.Add(a);
}
return active;
}
internal static bool AnyActive(List<Aura> auras, string[] auraNames, Func<List<AuraSnapshot>> readSnapshots)
{
if (auraNames is null || auraNames.Length == 0)
return false;
HashSet<string> wanted = new(StringComparer.OrdinalIgnoreCase);
foreach (string joined in auraNames)
{
if (joined is null)
continue;
foreach (string part in joined.Split(','))
wanted.Add(part.Trim());
}
long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
List<AuraSnapshot>? snapshots = null;
foreach (Aura a in auras)
{
if (a is not null && a.Name is not null && wanted.Contains(a.Name) && IsLive(a, now, ref snapshots, readSnapshots))
return true;
}
return false;
}
}
