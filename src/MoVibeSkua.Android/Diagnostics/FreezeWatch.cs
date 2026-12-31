using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using MoVibeSkua.Android.Views;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.Diagnostics;
public static class FreezeWatch
{
private const int TickMs = 10000;
private const int NoAnswerMs = 20000;
private const int NoDisplayMs = 20000;
private const int NoGameFrameSeconds = 15;
private const int MaxPerRun = 3;
private static readonly TimeSpan Quiet = TimeSpan.FromMinutes(10);
private static readonly TimeSpan EngineErrorCooldown = TimeSpan.FromMinutes(3);
private const string Probe =
"(function(){try{return [window.__mvsBeat|0,window.__mvsZero|0,window.__mvsEverDrew?1:0,"
+ "(document.hidden||window.__mvsNoDraw||window.__mvsBackground)?1:0].join('|')}catch(e){return 'x'}})()";
private static readonly object _stateLock = new();
private static Timer? _timer;
private static object? _view;
private static long _askedAt;
private static long _answeredAt;
private static bool _everAnswered;
private static int _lastBeat = -1;
private static long _beatChangedAt;
private static int _shown;
private static DateTime _lastShown = DateTime.MinValue;
private static DateTime _lastEngineErrorTriggered = DateTime.MinValue;
private static bool _inFlightAsk;
private static long _probeGen;
private static int _busy;
private static string? _lastEngineError;
private static DateTime _lastEngineErrorAt;
private static DateTime _reloadingUntil = DateTime.MinValue;
public static string? LastEngineError
{
get { lock (_stateLock) return _lastEngineError; }
}
public static DateTime LastEngineErrorAt
{
get { lock (_stateLock) return _lastEngineErrorAt; }
}
public static void ClearLastEngineError()
{
lock (_stateLock)
{
_lastEngineError = null;
_lastEngineErrorAt = DateTime.MinValue;
}
}
public static void NotifyEngineReloading(int seconds = 20)
{
lock (_stateLock)
{
_reloadingUntil = DateTime.UtcNow.AddSeconds(seconds);
_lastEngineError = null;
_lastEngineErrorAt = DateTime.MinValue;
ResetLocked();
}
}
public static void OnEngineConsoleError(string message)
{
if (string.IsNullOrWhiteSpace(message))
return;
string trimmed = message.Length > 400 ? message[..400] : message;
lock (_stateLock)
{
if (DateTime.UtcNow < _reloadingUntil)
return;
_lastEngineError = trimmed;
_lastEngineErrorAt = DateTime.UtcNow;
if (AutoFix.Running || CrashPrompt.IsShowing || Volatile.Read(ref _busy) == 1)
return;
if (DateTime.UtcNow - _lastEngineErrorTriggered < EngineErrorCooldown)
return;
_lastEngineErrorTriggered = DateTime.UtcNow;
}
Found("the game engine stopped (WASM error)", trimmed);
}
public static void Start()
{
if (_timer is not null)
return;
_timer = new Timer(_ => Tick(), null, 30000, TickMs);
}
private static long Now => Environment.TickCount64;
private static void ResetLocked()
{
_askedAt = 0;
_answeredAt = 0;
_everAnswered = false;
_lastBeat = -1;
_beatChangedAt = 0;
_inFlightAsk = false;
_probeGen++;
}
private static void Tick()
{
try
{
object? view = Controls.GameView.WebView;
long askGen = 0;
string? freezeWhat = null;
string? freezeDetail = null;
lock (_stateLock)
{
if (!ReferenceEquals(view, _view))
{
_view = view;
ResetLocked();
_lastEngineError = null;
_lastEngineErrorAt = DateTime.MinValue;
}
if (view is null || Platform.BotControl.InBackground || MainActivity.Current is null || Controls.GameView.IsParked
|| AutoFix.Running || CrashPrompt.IsShowing || Volatile.Read(ref _busy) == 1
|| DateTime.UtcNow < _reloadingUntil)
{
ResetLocked();
return;
}
if (_everAnswered && _askedAt > 0 && _answeredAt < _askedAt && Now - _askedAt >= NoAnswerMs)
{
freezeWhat = "the game page stopped answering";
freezeDetail = $"no answer for {(Now - _askedAt) / 1000} s";
}
else if (!_inFlightAsk)
{
_askedAt = Now;
_inFlightAsk = true;
askGen = _probeGen;
}
}
if (freezeWhat is not null)
{
Found(freezeWhat, freezeDetail!);
return;
}
if (askGen > 0)
{
long capturedGen = askGen;
Controls.GameView.Ask(Probe, raw => OnAnswer(raw, capturedGen));
}
}
catch (Exception ex)
{
Trace.WriteLine("[Freeze] check failed: " + ex.Message);
}
}
private static void OnAnswer(string? raw, long gen)
{
try
{
string? freezeWhat = null;
string? freezeDetail = null;
lock (_stateLock)
{
if (gen != _probeGen)
return;
_inFlightAsk = false;
_answeredAt = Now;
string[] parts = (raw ?? string.Empty).Trim('"').Split('|');
if (parts.Length < 4 || !int.TryParse(parts[0], out int beat) || !int.TryParse(parts[1], out int zeroSeconds))
return;
bool everDrew = parts[2] == "1", notDrawing = parts[3] == "1";
if (!everDrew || notDrawing)
{
_everAnswered = false;
_lastBeat = -1;
return;
}
_everAnswered = true;
if (beat != _lastBeat)
{
_lastBeat = beat;
_beatChangedAt = Now;
}
else if (_beatChangedAt > 0 && Now - _beatChangedAt >= NoDisplayMs)
{
freezeWhat = "the game view stopped drawing";
freezeDetail = $"no display frame for {(Now - _beatChangedAt) / 1000} s";
}
if (freezeWhat is null && zeroSeconds >= NoGameFrameSeconds)
{
freezeWhat = "the game engine stopped";
freezeDetail = $"no game frame for {zeroSeconds} s while the view kept drawing";
}
}
if (freezeWhat is not null)
Found(freezeWhat, freezeDetail!);
}
catch (Exception ex)
{
Trace.WriteLine("[Freeze] answer failed: " + ex.Message);
}
}
public static void SimulateHang() => Controls.GameView.Ask("setTimeout(function(){for(;;){}},100);'ok'", _ => { });
private static void Found(string what, string detail)
{
if (Interlocked.Exchange(ref _busy, 1) == 1)
return;
lock (_stateLock)
{
ResetLocked();
if (_shown >= MaxPerRun || DateTime.UtcNow - _lastShown < Quiet)
{
Trace.WriteLine("[Freeze] not shown again so soon");
Interlocked.Exchange(ref _busy, 0);
return;
}
}
_ = Task.Run(async () =>
{
try
{
Trace.WriteLine($"[Freeze] {what}: {detail}");
Usage.UsageTracker.Feature("freezeFound");
string? state = null;
try
{
state = await StateSnapshot.TextAsync().ConfigureAwait(false);
}
catch
{
}
string? id = ProblemReports.SaveFreeze(what, detail, state);
bool shown = false;
bool fix = await Dispatcher.UIThread.InvokeAsync(() =>
{
if (Platform.BotControl.InBackground || MobileShellView.Instance is null)
return false;
lock (_stateLock)
{
if (_shown >= MaxPerRun || DateTime.UtcNow - _lastShown < Quiet)
return false;
_shown++;
_lastShown = DateTime.UtcNow;
}
shown = true;
return FriendlyPrompt.Ask(new FriendlyPrompt.Content
{
Title = "The game stopped responding",
Subtitle = "MVS noticed the game froze",
Intro = "AutoFix can load the game again now. Sending a report of this freeze helps fix it for your phone.",
Note = "The report holds MVS's recent activity log, your phone model and country, and how the app looked when it froze. "
+ "Nothing personal: no names, logins or chat.",
NoText = "Not now",
YesText = "Send report and fix",
});
});
if (!shown)
{
if (id is not null)
ProblemReports.Discard(id);
return;
}
Usage.UsageTracker.Feature(fix ? "freezeFix" : "freezeDismissed");
Trace.WriteLine($"[Freeze] player answered {(fix ? "send report and fix" : "not now")}");
if (!fix)
{
if (id is not null)
ProblemReports.Discard(id);
return;
}
if (id is not null)
await ProblemReports.AnswerOneAsync(id).ConfigureAwait(false);
IReadOnlyList<string> lines = await AutoFix.RunAsync().ConfigureAwait(false);
Ioc.Default.GetService<IDialogService>()?.ShowMessageBox(string.Join("\n", lines), "AutoFix");
}
catch (Exception ex)
{
Trace.WriteLine("[Freeze] handling failed: " + ex.Message);
}
finally
{
Interlocked.Exchange(ref _busy, 0);
}
});
}
}
