using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using Skua.Core.Models;
namespace MoVibeSkua.Android.Bot;
public static class AutoTurnIn
{
private const string Prefs = "movibeskua.turnin";
private const int TickMs = 2500;
private const int RetryMs = 4000;
private const int GiveUpAfter = 3;
private const int GiveUpMs = 30_000;
private const int RecountMs = 4000;
private const int NothingMs = 10_000;
private const int LaterMs = 600_000;
private const int AskAgainMs = 180_000;
private static ISharedPreferences? P => global::Android.App.Application.Context.GetSharedPreferences(Prefs, FileCreationMode.Private);
private static IScriptInterface? _bot;
private static volatile bool _on;
private static bool _seenOn;
private static int _loop;
private static readonly object Gate = new();
private static readonly Dictionary<int, long> NextTry = new();
private static readonly Dictionary<int, int> Tries = new();
private static readonly Dictionary<int, long> Later = new();
private static readonly Dictionary<int, int> Turn = new();
private static readonly Dictionary<int, long> Recounted = new();
private static readonly HashSet<int> Reaccepted = new();
private static readonly Dictionary<int, Sending> Sent = new();
private static readonly Dictionary<int, string> Log = new();
private const int AgainMs = 90_000;
private const int AgainTries = 5;
private const int SettleMs = 1500;
private static int _asking;
private static long _askedAt;
public static bool IsOn => _on;
private sealed record Choice(int Id, string Name, int Quantity);
private sealed class Sending
{
public required string Name;
public int TurnIns;
public bool Repeat;
public long Until;
public long NextAccept;
public int Accepts;
public long DoneAt;
}
private sealed class Rule
{
[JsonProperty("mode")] public string Mode { get; set; } = "pick";
[JsonProperty("ids")] public List<int> Ids { get; set; } = new();
}
public static void Hook(IScriptInterface bot)
{
_bot = bot;
if (!StrongReferenceMessenger.Default.IsRegistered<QuestTurninMessage, int>(Gate, (int)MessageChannels.GameEvents))
StrongReferenceMessenger.Default.Register<object, QuestTurninMessage, int>(Gate, (int)MessageChannels.GameEvents, (_, m) => Accepted(m.QuestID));
IFlashUtil flash = Ioc.Default.GetRequiredService<IFlashUtil>();
flash.FlashCall += (function, args) =>
{
try
{
if (function == "mvsOption" && args is { Length: > 0 })
{
string raw = string.Join(",", args.Select(a => a?.ToString()));
if (raw.Contains("mvsAutoTurnIn:"))
Set(!raw.Contains("mvsAutoTurnIn:off"));
}
else if (function == "mvsTurnIn" && args is { Length: > 0 })
{
Answer(args[0]?.ToString() ?? string.Empty);
}
}
catch (Exception ex)
{
Trace.WriteLine($"[AutoTurnIn] {ex.Message}");
}
};
}
private static void Accepted(int id)
{
Sending? sent;
lock (Gate)
{
Tries.Remove(id);
Reaccepted.Remove(id);
if (!Sent.TryGetValue(id, out sent) || sent.DoneAt != 0 || sent.TurnIns == 0)
return;
sent.DoneAt = Now;
NextTry[id] = Now + SettleMs;
}
Trace.WriteLine($"[AutoTurnIn] {sent.Name} [{id}] turned in");
Post(new JObject { ["t"] = "turnInToast", ["text"] = $"Turned in {sent.Name}" + (sent.TurnIns > 1 ? $" ×{sent.TurnIns}" : string.Empty) }.ToString(Formatting.None));
}
private static void Set(bool on)
{
if (on == _on)
return;
_on = on;
Trace.WriteLine($"[AutoTurnIn] {(on ? "on" : "off")}");
if (on)
{
_seenOn = true;
if (Interlocked.Exchange(ref _loop, 1) == 0)
_ = Task.Run(Loop);
return;
}
if (_seenOn)
{
try { P?.Edit()?.Clear()?.Apply(); } catch { }
lock (Gate)
{
NextTry.Clear();
Tries.Clear();
Later.Clear();
Turn.Clear();
Recounted.Clear();
Reaccepted.Clear();
Sent.Clear();
Log.Clear();
_asking = 0;
}
Post("{\"t\":\"turnInAsk\",\"close\":true}");
}
}
private static async Task Loop()
{
while (true)
{
await Task.Delay(TickMs).ConfigureAwait(false);
if (!_on)
continue;
try
{
Tick();
}
catch (Exception ex)
{
Trace.WriteLine($"[AutoTurnIn] {ex.Message}");
}
}
}
private static long Now => Environment.TickCount64;
private static bool Ready(IScriptInterface bot, JObject quest, string key)
{
string? status = (string?)quest["status"];
if (status == "c")
return true;
if (status != "p" || !NeedsItems(quest))
return false;
int id = Int(quest["QuestID"]);
if (id <= 0 && !int.TryParse(key, out id))
return false;
lock (Gate)
{
if (Recounted.TryGetValue(id, out long at) && Now - at < RecountMs)
return false;
Recounted[id] = Now;
}
if (GameInt(bot, "world.maximumQuestTurnIns", id) is not > 0)
return false;
bot.Flash.CallGameFunction("world.checkAllQuestStatus", id);
status = bot.Flash.GetGameObject<string>($"world.questTree.{id}.status");
if (status != "c")
return false;
quest["status"] = status;
Trace.WriteLine($"[AutoTurnIn] quest {id}: items already held, counted again: complete");
return true;
}
private static bool NeedsItems(JObject quest) => quest["turnin"] is JArray { Count: > 0 };
private static int? GameInt(IScriptInterface bot, string function, params object[] args)
{
try { return bot.Flash.CallGameFunction<int?>(function, args); }
catch { return null; }
}
private static string? Blocked(IScriptInterface bot, JObject quest)
{
if (quest["iSlot"] is not null && Int(quest["iSlot"]) is int slot and >= 0
&& GameInt(bot, "world.getQuestValue", slot) is int value and >= 0 && value < Int(quest["iValue"]) - 1)
return "not unlocked yet";
string? field = (string?)quest["sField"];
if (!string.IsNullOrEmpty(field) && GameInt(bot, "world.getAchievement", field, Int(quest["iIndex"])) is > 0)
return "already done for now";
return null;
}
private static void FindLost(JObject tree)
{
lock (Gate)
{
foreach (int id in Log.Keys.Where(k => tree[k.ToString()] is not JObject).ToList())
{
Trace.WriteLine($"[AutoTurnIn] {Log[id]} [{id}] is gone from the game's quest list: taking it again");
Sent.TryAdd(id, new Sending { Name = Log[id], Repeat = true, Until = Now + AgainMs });
Log.Remove(id);
}
foreach (JProperty entry in tree.Properties())
{
if (entry.Value is not JObject quest || !int.TryParse(entry.Name, out int id))
continue;
if ((string?)quest["status"] is null)
Log.Remove(id);
else
Log[id] = (string?)quest["sName"] ?? $"Quest {id}";
}
}
}
private static void Tick()
{
IScriptInterface? bot = _bot;
if (bot is null)
return;
if (!bot.Player.LoggedIn)
{
lock (Gate)
Log.Clear();
return;
}
if (!bot.Player.Playing || bot.Manager.ScriptRunning)
return;
long readAt = Now;
string? raw = bot.Flash.GetGameObject("world.questTree");
if (string.IsNullOrEmpty(raw) || raw[0] != '{')
return;
JObject tree = JObject.Parse(raw);
FindLost(tree);
HashSet<int> complete = new();
foreach (JProperty entry in tree.Properties())
{
if (entry.Value is not JObject quest || !Ready(bot, quest, entry.Name))
continue;
int id = Int(quest["QuestID"]);
if (id <= 0 && !int.TryParse(entry.Name, out id))
continue;
complete.Add(id);
}
lock (Gate)
{
foreach (int gone in Tries.Keys.Union(NextTry.Keys).Where(k => !complete.Contains(k)).ToList())
{
Tries.Remove(gone);
Reaccepted.Remove(gone);
NextTry.Remove(gone);
}
}
List<KeyValuePair<int, Sending>> sent;
lock (Gate)
{
foreach (int old in Sent.Where(a => Now > a.Value.Until).Select(a => a.Key).ToList())
Sent.Remove(old);
sent = Sent.ToList();
}
foreach ((int id, Sending s) in sent)
{
JObject? quest = tree[id.ToString()] as JObject;
if ((string?)quest?["status"] is not null)
{
if (s.Accepts > 0 || (s.DoneAt != 0 && readAt > s.DoneAt + SettleMs))
{
lock (Gate)
Sent.Remove(id);
}
continue;
}
if (Now < s.NextAccept)
continue;
string? why = !s.Repeat ? string.Empty
: s.Accepts >= AgainTries ? "the game did not take it"
: quest is null ? null : Blocked(bot, quest);
if (why is not null)
{
lock (Gate)
Sent.Remove(id);
if (why.Length > 0)
Trace.WriteLine($"[AutoTurnIn] quest {id} not taken again: {why}");
continue;
}
bot.Wait.ForActionCooldown(GameActions.AcceptQuest);
if (!_on || !bot.Player.Playing || bot.Manager.ScriptRunning)
return;
s.Accepts++;
s.NextAccept = Now + RetryMs;
bot.Flash.CallGameFunction("world.acceptQuest", id);
Trace.WriteLine($"[AutoTurnIn] took quest {id} again" + (s.Accepts > 1 ? $" (try {s.Accepts})" : string.Empty));
return;
}
foreach (JProperty entry in tree.Properties())
{
if (entry.Value is not JObject quest || !Ready(bot, quest, entry.Name))
continue;
int id = Int(quest["QuestID"]);
if (id <= 0 && !int.TryParse(entry.Name, out id))
continue;
lock (Gate)
{
if (NextTry.TryGetValue(id, out long next) && Now < next)
continue;
}
string name = (string?)quest["sName"] ?? $"Quest {id}";
List<Choice> choices = Choices(quest);
int itemId = -1;
bool oneAtATime = false;
int nextTurn = -1;
if (choices.Count == 1)
{
itemId = choices[0].Id;
}
else if (choices.Count > 1)
{
Rule? rule = RuleOf(id);
List<Choice> wanted = rule is null ? new()
: rule.Mode == "all" ? choices
: choices.Where(c => rule.Ids.Contains(c.Id)).ToList();
if (rule is { Mode: "skip" })
continue;
if (rule is null || wanted.Count == 0)
{
Ask(bot, id, name, choices);
continue;
}
Choice? missing = wanted.Count > 1 ? wanted.FirstOrDefault(c => !Owns(bot, c.Id)) : null;
if (missing is not null)
{
itemId = missing.Id;
}
else
{
int turn;
lock (Gate)
Turn.TryGetValue(id, out turn);
nextTurn = turn + 1;
itemId = wanted[turn % wanted.Count].Id;
}
oneAtATime = wanted.Count > 1;
}
string? blocked = Blocked(bot, quest);
int? most = blocked is null && NeedsItems(quest) ? GameInt(bot, "world.maximumQuestTurnIns", id) : null;
if (blocked is not null || most == 0)
{
lock (Gate)
NextTry[id] = Now + (blocked is not null ? GiveUpMs : NothingMs);
Trace.WriteLine($"[AutoTurnIn] {name} [{id}] not sent: {blocked ?? "its items are not free to hand in"}");
continue;
}
int turnIns = 1;
if (!oneAtATime && !Flag(quest["bOnce"]) && string.IsNullOrEmpty((string?)quest["sField"]))
turnIns = Math.Max(1, most ?? 1);
bool reaccept;
lock (Gate)
reaccept = Tries.GetValueOrDefault(id) >= GiveUpAfter - 1 && !Reaccepted.Contains(id);
if (reaccept)
{
bot.Wait.ForActionCooldown(GameActions.AcceptQuest);
if (!_on || !bot.Player.Playing || bot.Manager.ScriptRunning)
return;
lock (Gate)
{
Reaccepted.Add(id);
NextTry[id] = Now + SettleMs;
}
bot.Flash.CallGameFunction("world.acceptQuest", id);
Trace.WriteLine($"[AutoTurnIn] {name} [{id}] refused twice: accept sent again");
return;
}
bot.Wait.ForActionCooldown(GameActions.TryQuestComplete);
if (!_on || !bot.Player.Playing || bot.Manager.ScriptRunning)
return;
int tries;
lock (Gate)
{
Sent[id] = new Sending { Name = name, TurnIns = turnIns, Repeat = !Flag(quest["bOnce"]), Until = Now + AgainMs };
if (nextTurn >= 0)
Turn[id] = nextTurn;
Tries.TryGetValue(id, out tries);
Tries[id] = ++tries;
NextTry[id] = Now + (tries >= GiveUpAfter ? GiveUpMs : RetryMs);
}
bot.Flash.CallGameFunction("world.tryQuestComplete", id, itemId, false, turnIns);
string reward = itemId > 0 ? $", reward {choices.FirstOrDefault(c => c.Id == itemId)?.Name ?? itemId.ToString()}" : string.Empty;
Trace.WriteLine($"[AutoTurnIn] {name} [{id}] x{turnIns}{reward} sent" + (tries >= GiveUpAfter ? $" (not accepted yet: trying again in {GiveUpMs / 1000} s)" : string.Empty));
return;
}
}
private static List<Choice> Choices(JObject quest)
{
List<Choice> list = new();
if (quest["oRewards"] is not JObject rewards || rewards["itemsC"] is not JObject choose)
return list;
foreach (JProperty p in choose.Properties())
{
if (p.Value is not JObject item)
continue;
int id = Int(item["ItemID"]);
if (id <= 0 && !int.TryParse(p.Name, out id))
continue;
if (list.Any(c => c.Id == id))
continue;
list.Add(new Choice(id, (string?)item["sName"] ?? $"Item {id}", Math.Max(1, Int(item["iQty"]))));
}
return list;
}
private static bool Owns(IScriptInterface bot, int itemId)
{
try { if (bot.Inventory.Contains(itemId)) return true; } catch { }
try { if (bot.Bank.Contains(itemId)) return true; } catch { }
try { if (bot.House.Contains(itemId)) return true; } catch { }
return false;
}
private static void Ask(IScriptInterface bot, int id, string name, List<Choice> choices)
{
lock (Gate)
{
if (Later.TryGetValue(id, out long until) && Now < until)
return;
if (_asking != 0 && Now - _askedAt < AskAgainMs)
return;
_asking = id;
_askedAt = Now;
}
JArray rewards = new();
foreach (Choice c in choices)
rewards.Add(new JObject { ["id"] = c.Id, ["n"] = c.Name, ["q"] = c.Quantity, ["own"] = Owns(bot, c.Id) });
Post(new JObject { ["t"] = "turnInAsk", ["id"] = id, ["name"] = name, ["rewards"] = rewards }.ToString(Formatting.None));
}
private static void Answer(string json)
{
JObject a = JObject.Parse(json);
int id = Int(a["id"]);
string mode = (string?)a["mode"] ?? "later";
List<int> ids = (a["ids"] as JArray)?.Select(Int).Where(i => i > 0).ToList() ?? new();
if (id <= 0)
return;
lock (Gate)
{
if (_asking == id)
_asking = 0;
Turn.Remove(id);
NextTry.Remove(id);
if (mode == "later")
{
Later[id] = Now + LaterMs;
return;
}
Later.Remove(id);
}
if (mode == "pick" && ids.Count == 0)
return;
Rule rule = new() { Mode = mode is "all" or "skip" ? mode : "pick", Ids = ids };
try { P?.Edit()?.PutString("rule." + id, JsonConvert.SerializeObject(rule))?.Apply(); } catch { }
Trace.WriteLine($"[AutoTurnIn] quest {id}: {rule.Mode}" + (rule.Mode == "pick" ? $" {string.Join(",", ids)}" : string.Empty));
}
private static Rule? RuleOf(int questId)
{
try
{
string? saved = P?.GetString("rule." + questId, null);
return string.IsNullOrEmpty(saved) ? null : JsonConvert.DeserializeObject<Rule>(saved);
}
catch
{
return null;
}
}
private static void Post(string json)
{
try { Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.PostCommand(json); } catch { }
}
private static int Int(JToken? t)
{
if (t is null || t.Type == JTokenType.Null)
return 0;
if (t.Type == JTokenType.Integer)
return (int)t;
return int.TryParse(t.ToString(), out int v) ? v : (double.TryParse(t.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) ? (int)d : 0);
}
private static bool Flag(JToken? t)
{
if (t is null || t.Type == JTokenType.Null)
return false;
if (t.Type == JTokenType.Boolean)
return (bool)t;
string s = t.ToString();
return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
}
}
