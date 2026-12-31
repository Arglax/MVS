using Skua.Core.Interfaces;
using System.Diagnostics;
namespace Skua.Core.Scripts.Helpers;
public static class QuickSwap
{
public const string ActiveKey = "mvs.quickSwap";
public const string CellKey = "mvs.quickSwapCell";
public const string PadKey = "mvs.quickSwapPad";
public const string PublishedKey = "mvs.quickSwapPublished";
public const string FollowersKey = "mvs.butlerFollowers";
private static int _busy;
public static bool Active => AppContext.GetData(ActiveKey) is true;
public sealed record Result(bool Ok, string Message, bool AutoWasRunning, bool AutoWasHunting);
public static Result Run(IScriptInterface bot, string label, string className, Func<List<string>>? equipLoadout = null)
{
if (!bot.Player.Playing)
return new Result(false, "Log in to a character first.", false, false);
if (!bot.Player.Alive)
return new Result(false, "Wait until your character is back up, then swap.", false, false);
if (string.IsNullOrWhiteSpace(className))
return new Result(false, "Pick a class or a loadout first.", false, false);
if (Interlocked.Exchange(ref _busy, 1) == 1)
return new Result(false, "Still swapping. Wait a moment.", false, false);
bool wasRunning = bot.Auto.IsRunning, wasHunting = bot.Auto.IsHunting;
string cell = bot.Player.Cell, pad = bot.Player.Pad;
Stopwatch clock = Stopwatch.StartNew();
bool left = false;
try
{
AppContext.SetData(PublishedKey, false);
AppContext.SetData(CellKey, cell);
AppContext.SetData(PadKey, pad);
AppContext.SetData(ActiveKey, true);
if (AppContext.GetData(FollowersKey) is int followers && followers > 0)
{
for (int i = 0; i < 20 && AppContext.GetData(PublishedKey) is not true; i++)
Thread.Sleep(100);
Thread.Sleep(1200);
}
Task stop = wasRunning ? bot.Auto.StopAsync().AsTask() : Task.CompletedTask;
string outCell = SafeCell(bot, cell);
for (int i = 0; i < 5 && !left; i++)
{
bot.Combat.CancelAutoAttack();
bot.Combat.CancelTarget();
if (outCell == cell)
bot.Map.Jump(cell, pad);
else
bot.Map.Jump(outCell, "Spawn", autoCorrect: false);
Thread.Sleep(350);
left = string.Equals(bot.Player.Cell, outCell, StringComparison.OrdinalIgnoreCase) && !bot.Player.InCombat;
}
try
{
stop.Wait(8000);
}
catch (AggregateException ex)
{
Trace.WriteLine($"[QuickSwap] auto stop: {ex.InnerException?.Message}");
}
if (outCell != cell && !string.Equals(bot.Player.Cell, outCell, StringComparison.OrdinalIgnoreCase))
{
bot.Map.Jump(outCell, "Spawn", autoCorrect: false);
Thread.Sleep(350);
}
for (int i = 0; i < 15 && bot.Player.InCombat; i++)
Thread.Sleep(200);
left = true;
if (bot.Player.InCombat)
return new Result(false, "Could not get out of the fight to swap. Nothing was changed.", wasRunning, wasHunting);
List<string> missing = new();
if (equipLoadout is not null)
missing = equipLoadout();
else
bot.Inventory.EquipItem(className);
bool worn = WaitForClass(bot, className, 4000);
if (!worn)
{
bot.Inventory.EquipItem(className);
worn = WaitForClass(bot, className, 4000);
}
Return(bot, cell, pad);
left = false;
string took = $"{clock.Elapsed.TotalSeconds:0.0} s";
if (!worn)
return new Result(false, $"The game did not put on {className}. You are back in the fight with your old class.", wasRunning, wasHunting);
string text = $"Swapped to {label} in {took}.";
if (missing.Count > 0)
text += $" Not equipped: {string.Join(", ", missing)}.";
return new Result(true, text, wasRunning, wasHunting);
}
catch (Exception ex)
{
Trace.WriteLine($"[QuickSwap] {ex.GetType().Name}: {ex.Message}");
return new Result(false, "The swap stopped on a problem. Check your class, then try again.", wasRunning, wasHunting);
}
finally
{
if (left)
{
try
{
Return(bot, cell, pad);
}
catch (Exception ex)
{
Trace.WriteLine($"[QuickSwap] return: {ex.Message}");
}
}
AppContext.SetData(ActiveKey, false);
Interlocked.Exchange(ref _busy, 0);
}
}
private static string SafeCell(IScriptInterface bot, string cell)
{
const string enter = "Enter";
if (string.Equals(cell, enter, StringComparison.OrdinalIgnoreCase))
return cell;
if (!bot.Map.Cells.Any(c => string.Equals(c, enter, StringComparison.OrdinalIgnoreCase)))
return cell;
bool monstersAtEnter = bot.Monsters.MapMonsters.Any(m => string.Equals(m.Cell, enter, StringComparison.OrdinalIgnoreCase));
return monstersAtEnter ? cell : enter;
}
private static bool WaitForClass(IScriptInterface bot, string className, int ms)
{
for (int waited = 0; waited <= ms; waited += 200)
{
if (string.Equals(Clean(bot.Player.CurrentClass?.Name), Clean(className), StringComparison.OrdinalIgnoreCase))
return true;
Thread.Sleep(200);
}
return false;
}
private static void Return(IScriptInterface bot, string cell, string pad)
{
for (int i = 0; i < 3; i++)
{
bot.Map.Jump(cell, pad);
Thread.Sleep(350);
if (string.Equals(bot.Player.Cell, cell, StringComparison.OrdinalIgnoreCase))
return;
}
}
private static string Clean(string? name) => (name ?? string.Empty).Replace("&amp;", "&").Trim();
}
