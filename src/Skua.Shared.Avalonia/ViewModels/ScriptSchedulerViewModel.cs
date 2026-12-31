using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Skua.Core.Interfaces;
using Skua.Core.Messaging;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System;
using Skua.Core.Models;
namespace Skua.Shared.Avalonia.ViewModels;
public partial class ScriptSchedulerViewModel : BotControlViewModelBase
{
private const int MaxAttempts = 3;
private readonly IScriptManager _manager;
private readonly IFileDialogService _fileDialog;
private readonly IDiscordWebhookService _discord;
private readonly ISettingsService _settingsService;
private readonly IWindowService _windowService;
private readonly IDialogService _dialogService;
private Stopwatch _scriptStopwatch = new();
private System.Threading.CancellationTokenSource? _queueCts;
private readonly System.Threading.SemaphoreSlim _advanceGate = new(1, 1);
private int _runGeneration;
private bool _runActive;
private volatile string? _ownStopReason;
private volatile bool _errorSeen;
private volatile string? _lastError;
private DispatcherTimer? _stallTimer;
private bool _checkingStall;
private int _lastWatchdogTier;
private DateTime _lastWatchdogTierAt = DateTime.MinValue;
private bool _restoring;
private int _resumeIndex;
private string _lastResult = string.Empty;
private string? _notice;
private static string QueueFile => Path.Combine(ClientFileSources.SkuaDIR, "scheduler-queue.json");
private sealed record StopInfo(int Generation, bool External, bool Errored, string? Error, string? OwnReason);
public ScriptSchedulerViewModel(IScriptManager manager, IFileDialogService fileDialog, IDiscordWebhookService discord, ISettingsService settingsService, IWindowService windowService, IDialogService dialogService) : base("Scheduler")
{
_manager = manager;
_fileDialog = fileDialog;
_discord = discord;
_settingsService = settingsService;
_windowService = windowService;
_dialogService = dialogService;
_scriptQueue.CollectionChanged += ScriptQueue_CollectionChanged;
StrongReferenceMessenger.Default.Register<ScriptSchedulerViewModel, ScriptStoppedMessage, int>(this, (int)MessageChannels.ScriptStatus, (r, m) =>
{
StopInfo info = r.CaptureStop();
Dispatcher.UIThread.Post(() => r.OnScriptStopped(info));
});
StrongReferenceMessenger.Default.Register<ScriptSchedulerViewModel, ScriptErrorMessage, int>(this, (int)MessageChannels.ScriptStatus, (r, m) => r.OnScriptError(m));
StrongReferenceMessenger.Default.Register<ScriptSchedulerViewModel, QueueScriptMessage, int>(this, (int)MessageChannels.ScriptStatus, (r, m) => r.OnQueueScript(m));
RestoreQueue();
}
private void OnQueueScript(QueueScriptMessage message)
{
if (IsRunningQueue)
{
_dialogService.ShowMessageBox("Cannot add scripts while the playlist is running.", "Scheduler Running");
return;
}
if (!string.IsNullOrEmpty(message.Path))
{
var item = new ScriptItemViewModel(message.Path);
int count = ScriptQueue.Count(x => x.Path == message.Path);
if (count > 0)
item.Name = $"{Path.GetFileNameWithoutExtension(message.Path)} ({count + 1}){Path.GetExtension(message.Path)}";
ScriptQueue.Add(item);
_notice = $"Added: {item.Name} ({ScriptQueue.Count} in queue)";
OnPropertyChanged(nameof(QueueSummary));
Log($"Added {item.Name} to the queue ({ScriptQueue.Count} in queue).");
}
}
private StopInfo CaptureStop()
{
bool external = (_manager as Skua.Core.Scripts.ScriptManager)?.LastStopWasExternal ?? false;
return new StopInfo(System.Threading.Volatile.Read(ref _runGeneration), external, _errorSeen, _lastError, _ownStopReason);
}
private void OnScriptError(ScriptErrorMessage message)
{
Exception ex = message.Exception is System.Reflection.TargetInvocationException { InnerException: not null } wrapped ? wrapped.InnerException : message.Exception;
_lastError = ex.Message;
_errorSeen = true;
}
[ObservableProperty]
private ObservableCollection<ScriptItemViewModel> _scriptQueue = new();
[ObservableProperty]
private bool _isRunningQueue;
[ObservableProperty]
private string _queueStartedTime = string.Empty;
public string ToggleQueueText => IsRunningQueue ? "Stop queue" : "Start queue";
public string QueueSummary
{
get
{
if (IsRunningQueue)
{
string text = $"{QueueStartedTime} · running {Math.Min(CurrentIndex + 1, ScriptQueue.Count)} of {ScriptQueue.Count}";
if (CurrentIndex < ScriptQueue.Count && ScriptQueue[CurrentIndex].Attempt > 0)
text += $" · try {ScriptQueue[CurrentIndex].Attempt}/{MaxAttempts}";
if (_lastResult.Length > 0)
text += $" · last: {_lastResult}";
return text;
}
if (!string.IsNullOrEmpty(_notice))
return _notice;
string count = ScriptQueue.Count == 1 ? "1 script" : $"{ScriptQueue.Count} scripts";
return _resumeIndex > 0 && _resumeIndex < ScriptQueue.Count ? $"{count} · resumes at {_resumeIndex + 1}" : count;
}
}
partial void OnIsRunningQueueChanged(bool value)
{
OnPropertyChanged(nameof(ToggleQueueText));
if (!value)
QueueStartedTime = string.Empty;
OnPropertyChanged(nameof(QueueSummary));
}
partial void OnQueueStartedTimeChanged(string value) => OnPropertyChanged(nameof(QueueSummary));
partial void OnCurrentIndexChanged(int value)
{
SaveQueue();
OnPropertyChanged(nameof(QueueSummary));
}
partial void OnScriptQueueChanged(ObservableCollection<ScriptItemViewModel>? oldValue, ObservableCollection<ScriptItemViewModel> newValue)
{
if (oldValue is not null)
oldValue.CollectionChanged -= ScriptQueue_CollectionChanged;
newValue.CollectionChanged += ScriptQueue_CollectionChanged;
SaveQueue();
OnPropertyChanged(nameof(QueueSummary));
}
private void ScriptQueue_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
{
if (!_restoring && e.Action != NotifyCollectionChangedAction.Add)
{
_resumeIndex = 0;
_notice = null;
}
SaveQueue();
OnPropertyChanged(nameof(QueueSummary));
}
[ObservableProperty]
private int _currentIndex = 0;
[RelayCommand]
private void OpenScriptRepo()
{
_windowService.ShowManagedWindow("Script Repo");
}
[ObservableProperty]
private ScriptItemViewModel? _selectedScript;
[RelayCommand]
private void MoveScriptUp(ScriptItemViewModel item)
{
if (IsRunningQueue)
{
_dialogService.ShowMessageBox("Cannot reorder scripts while the playlist is running.", "Scheduler Running");
return;
}
if (item == null) return;
int index = ScriptQueue.IndexOf(item);
if (index > 0)
{
ScriptQueue.Move(index, index - 1);
SelectedScript = item;
}
}
[RelayCommand]
private void MoveScriptDown(ScriptItemViewModel item)
{
if (IsRunningQueue)
{
_dialogService.ShowMessageBox("Cannot reorder scripts while the playlist is running.", "Scheduler Running");
return;
}
if (item == null) return;
int index = ScriptQueue.IndexOf(item);
if (index >= 0 && index < ScriptQueue.Count - 1)
{
ScriptQueue.Move(index, index + 1);
SelectedScript = item;
}
}
[RelayCommand]
private void MoveSelectedUp()
{
if (SelectedScript != null)
MoveScriptUp(SelectedScript);
}
[RelayCommand]
private void MoveSelectedDown()
{
if (SelectedScript != null)
MoveScriptDown(SelectedScript);
}
[RelayCommand]
private void RemoveScript(ScriptItemViewModel item)
{
if (IsRunningQueue)
{
_dialogService.ShowMessageBox("Cannot remove scripts while the playlist is running.", "Scheduler Running");
return;
}
if (ScriptQueue.Contains(item))
ScriptQueue.Remove(item);
}
[RelayCommand]
private async Task EditScriptConfig(ScriptItemViewModel item)
{
if (_manager.ScriptRunning)
{
_dialogService.ShowMessageBox("Script currently running. Stop the script to change its options.", "Script Running");
return;
}
try
{
object compiled = await Task.Run(() => _manager.Compile(File.ReadAllText(item.Path))!);
_manager.OverrideStorage = item.Storage;
_manager.LoadScriptConfig(compiled);
if (_manager.Config!.Options.Count > 0 || _manager.Config.MultipleOptions.Count > 0)
_manager.Config.Configure();
else
_dialogService.ShowMessageBox("The loaded script has no options to configure.", "No Options");
}
catch (Exception ex)
{
Trace.WriteLine(ex);
_dialogService.ShowMessageBox("This script has errors, so its options can't be opened. Try updating your scripts (Repo page).", "Script Error");
}
finally
{
_manager.OverrideStorage = null;
}
}
public class ArmySchedulerMessage
{
public System.Collections.Generic.IEnumerable<ScriptItemViewModel> Queue { get; }
public bool Handled { get; set; } = false;
public ArmySchedulerMessage(System.Collections.Generic.IEnumerable<ScriptItemViewModel> queue) { Queue = queue; }
}
public class ArmySchedulerStopMessage
{
public bool Handled { get; set; } = false;
}
[RelayCommand]
private async Task ToggleQueue()
{
if (IsRunningQueue)
await StopQueue();
else
StartQueue();
}
[RelayCommand]
private void StartQueue()
{
if (ScriptQueue.Count == 0 || IsRunningQueue) return;
var msg = new ArmySchedulerMessage(ScriptQueue);
StrongReferenceMessenger.Default.Send(msg);
if (msg.Handled) return;
int startIndex = _resumeIndex > 0 && _resumeIndex < ScriptQueue.Count ? _resumeIndex : 0;
_resumeIndex = 0;
_notice = null;
_lastResult = string.Empty;
_runActive = false;
_ownStopReason = null;
IsRunningQueue = true;
QueueStartedTime = $"Started at {DateTime.Now:HH:mm:ss}";
_queueCts = new System.Threading.CancellationTokenSource();
_discord.SuppressDefaultNotifications = true;
CurrentIndex = startIndex;
for (int i = startIndex; i < ScriptQueue.Count; i++)
{
ScriptQueue[i].Status = "Queued";
ScriptQueue[i].Attempt = 0;
ScriptQueue[i].LastResult = string.Empty;
}
if (startIndex > 0)
Log($"Resuming the queue at {startIndex + 1} of {ScriptQueue.Count}.");
StartStallTimer();
RunNextScript();
}
[RelayCommand]
private async Task StopQueue()
{
var msg = new ArmySchedulerStopMessage();
StrongReferenceMessenger.Default.Send(msg);
if (msg.Handled) return;
IsRunningQueue = false;
QueueStartedTime = string.Empty;
StopStallTimer();
_runActive = false;
_ownStopReason = null;
_queueCts?.Cancel();
_discord.SuppressDefaultNotifications = false;
if (CurrentIndex < ScriptQueue.Count)
{
ScriptQueue[CurrentIndex].Status = "Stopped";
ScriptQueue[CurrentIndex].Duration = GetFormattedDuration();
}
try
{
await _manager.StopScript();
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"Failed to stop the current scheduler script: {ex}");
}
finally
{
_queueCts?.Dispose();
_queueCts = null;
}
_ = _discord.SendEmbedAsync("Scheduler Stopped", "**Scheduler** playlist execution manually halted.", 0xFF0000);
}
public class SavedScriptItem
{
public string Path { get; set; } = string.Empty;
public Guid Id { get; set; }
public string Name { get; set; } = string.Empty;
}
private sealed class PersistedQueue
{
public int CurrentIndex { get; set; }
public System.Collections.Generic.List<SavedScriptItem> Items { get; set; } = new();
}
private void SaveQueue()
{
if (_restoring)
return;
try
{
Directory.CreateDirectory(ClientFileSources.SkuaDIR);
var data = new PersistedQueue
{
CurrentIndex = CurrentIndex,
Items = ScriptQueue.Select(x => new SavedScriptItem { Path = x.Path, Id = x.Id, Name = x.Name }).ToList()
};
string temp = QueueFile + ".tmp";
File.WriteAllText(temp, System.Text.Json.JsonSerializer.Serialize(data));
File.Move(temp, QueueFile, true);
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Could not save the queue: {ex.Message}");
}
}
private void RestoreQueue()
{
if (!File.Exists(QueueFile))
return;
_restoring = true;
try
{
var data = System.Text.Json.JsonSerializer.Deserialize<PersistedQueue>(File.ReadAllText(QueueFile));
if (data?.Items is null)
return;
foreach (var saved in data.Items)
{
if (string.IsNullOrWhiteSpace(saved.Path))
continue;
var vm = new ScriptItemViewModel(saved.Path) { Id = saved.Id == Guid.Empty ? Guid.NewGuid() : saved.Id };
if (!string.IsNullOrEmpty(saved.Name))
vm.Name = saved.Name;
ScriptQueue.Add(vm);
}
int index = Math.Clamp(data.CurrentIndex, 0, ScriptQueue.Count);
CurrentIndex = index;
_resumeIndex = index < ScriptQueue.Count ? index : 0;
if (ScriptQueue.Count > 0)
Trace.WriteLine($"[Scheduler] Restored {ScriptQueue.Count} queued script(s); Start resumes at {_resumeIndex + 1}.");
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Could not restore the saved queue: {ex.Message}");
}
finally
{
_restoring = false;
}
OnPropertyChanged(nameof(QueueSummary));
}
[RelayCommand]
private void SavePlaylist()
{
if (ScriptQueue.Count == 0)
{
_dialogService.ShowMessageBox("The playlist is empty.", "Save Playlist");
return;
}
string? path = _fileDialog.Save("JSON Files (*.json)|*.json|All files (*.*)|*.*");
if (path == null)
return;
try
{
var data = ScriptQueue.Select(x => new SavedScriptItem { Path = x.Path, Id = x.Id, Name = x.Name }).ToList();
File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
_dialogService.ShowMessageBox("Playlist saved successfully.", "Save Playlist");
}
catch (Exception ex)
{
_dialogService.ShowMessageBox($"Failed to save playlist: {ex.Message}", "Save Error");
}
}
public void StartQueueDirect() => StartQueue();
[RelayCommand]
private void LoadPlaylist()
{
if (IsRunningQueue)
{
_dialogService.ShowMessageBox("Cannot load a playlist while the queue is running.", "Scheduler Running");
return;
}
string? path = _fileDialog.OpenFile("JSON Files (*.json)|*.json|All files (*.*)|*.*");
if (path != null && File.Exists(path))
{
if (!LoadPlaylistFromFile(path))
{
_dialogService.ShowMessageBox("Failed to load playlist.", "Load Error");
}
}
}
public bool LoadPlaylistFromFile(string path)
{
if (IsRunningQueue || string.IsNullOrWhiteSpace(path) || !File.Exists(path))
return false;
try
{
var data = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<SavedScriptItem>>(File.ReadAllText(path));
if (data != null)
{
ScriptQueue.Clear();
foreach (var item in data)
{
if (File.Exists(item.Path))
{
var vm = new ScriptItemViewModel(item.Path) { Id = item.Id };
if (!string.IsNullOrEmpty(item.Name))
vm.Name = item.Name;
ScriptQueue.Add(vm);
}
}
return true;
}
}
catch (Exception ex)
{
System.Diagnostics.Trace.WriteLine($"Failed to load playlist '{path}': {ex.Message}");
}
return false;
}
private string GetFormattedDuration()
{
var ts = _scriptStopwatch.Elapsed;
return $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
}
private static void Log(string message)
{
Trace.WriteLine($"[Scheduler] {message}");
try
{
CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<ILogService>()?.ScriptLog($"[Scheduler] {message}");
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Could not write to the script log: {ex.Message}");
}
}
private static Exception Unwrap(Exception ex)
=> ex is System.Reflection.TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
private void ScheduleNext(int delayMs)
{
if (!IsRunningQueue || _queueCts is null || _queueCts.IsCancellationRequested)
return;
System.Threading.CancellationToken queueToken = _queueCts.Token;
_ = Task.Run(async () =>
{
try
{
await Task.Delay(delayMs, queueToken);
Dispatcher.UIThread.Post(RunNextScript);
}
catch (TaskCanceledException)
{
Trace.WriteLine("[Scheduler] The queue stopped while waiting to start the next script.");
}
});
}
private void FinishQueue()
{
StopStallTimer();
_runActive = false;
IsRunningQueue = false;
QueueStartedTime = string.Empty;
_discord.SuppressDefaultNotifications = false;
_queueCts?.Dispose();
_queueCts = null;
Log("The queue finished.");
_ = _discord.SendEmbedAsync("Scheduler Finished", "All scripts in the **Scheduler** playlist have completed!", 0x00FF00);
StrongReferenceMessenger.Default.Send(new PlaylistFinishedMessage(), (int)MessageChannels.ScriptStatus);
}
private void PauseQueue(ScriptItemViewModel item, string botName)
{
StopStallTimer();
item.Status = "Paused: stopped by user";
item.LastResult = "Stopped by user";
item.Duration = GetFormattedDuration();
_lastResult = item.LastResult;
_resumeIndex = CurrentIndex;
IsRunningQueue = false;
QueueStartedTime = string.Empty;
_discord.SuppressDefaultNotifications = false;
_queueCts?.Cancel();
_queueCts?.Dispose();
_queueCts = null;
_notice = $"Paused: stopped by user at {CurrentIndex + 1} of {ScriptQueue.Count} · Start queue resumes it";
OnPropertyChanged(nameof(QueueSummary));
Log($"{item.Name} was stopped by the user; the queue is paused at {CurrentIndex + 1} of {ScriptQueue.Count}.");
_ = _discord.SendEmbedAsync("Scheduler Paused", $"**{botName}** stopped **{item.Name}** by hand, so the **Scheduler** is paused on it.", 0xFFD700);
}
private void SkipItem(ScriptItemViewModel item, string reason)
{
item.Status = $"Skipped: {reason}";
item.LastResult = "Skipped";
_lastResult = "Skipped";
Log($"Skipped {item.Name}: {reason}.");
_ = _discord.SendEmbedAsync($"Script Skipped [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**Scheduler** skipped **{item.Name}**: {reason}.", 0xFF0000);
CurrentIndex++;
OnPropertyChanged(nameof(QueueSummary));
}
private void HandleFailure(ScriptItemViewModel item, string result, string? detail)
{
item.LastResult = result;
item.Duration = GetFormattedDuration();
_lastResult = result;
Log($"{item.Name} try {item.Attempt}/{MaxAttempts}: {result}{(string.IsNullOrEmpty(detail) ? string.Empty : $" ({detail})")}.");
if (item.Attempt >= MaxAttempts)
SkipItem(item, $"{result.ToLowerInvariant()} after {MaxAttempts} tries");
else
item.Status = $"{result}, retry {item.Attempt + 1}/{MaxAttempts} next";
OnPropertyChanged(nameof(QueueSummary));
}
private void PrepareRun(ScriptItemViewModel item)
{
System.Threading.Interlocked.Increment(ref _runGeneration);
_errorSeen = false;
_lastError = null;
_ownStopReason = null;
item.Status = item.Attempt <= 1 ? "Running" : $"Running (try {item.Attempt}/{MaxAttempts})";
_scriptStopwatch.Restart();
OnPropertyChanged(nameof(QueueSummary));
}
private async void RunNextScript()
{
await _advanceGate.WaitAsync();
try
{
await RunNextScriptCore();
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Starting the next script failed: {ex}");
}
finally
{
_advanceGate.Release();
}
}
private async Task RunNextScriptCore()
{
if (!IsRunningQueue || _queueCts?.IsCancellationRequested == true) return;
if (_runActive) return;
IScriptPlayer? player = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<IScriptPlayer>();
string botName = GetBotUsername(player);
if (player != null && !await Task.Run(() => player.LoggedIn))
{
_ = _discord.SendEmbedAsync("Scheduler Paused", "**Scheduler** is waiting for account to reconnect before running next script...", 0xFFD700);
while (!await Task.Run(() => player.LoggedIn) && IsRunningQueue && _queueCts?.IsCancellationRequested != true)
{
await Task.Delay(1500);
}
if (!IsRunningQueue || _queueCts?.IsCancellationRequested == true)
return;
await Task.Delay(3000);
botName = GetBotUsername(player);
}
if (CurrentIndex >= ScriptQueue.Count)
{
FinishQueue();
return;
}
var nextScript = ScriptQueue[CurrentIndex];
if (!File.Exists(nextScript.Path))
{
SkipItem(nextScript, "file not found");
ScheduleNext(1500);
return;
}
if (nextScript.Attempt >= MaxAttempts)
{
string last = string.IsNullOrEmpty(nextScript.LastResult) ? "failed" : nextScript.LastResult.ToLowerInvariant();
SkipItem(nextScript, $"{last} after {MaxAttempts} tries");
ScheduleNext(1500);
return;
}
if (_manager.ScriptRunning)
{
string currentLoaded = _manager.LoadedScript ?? string.Empty;
bool isSameScript = false;
try
{
if (!string.IsNullOrEmpty(currentLoaded))
{
string fullLoaded = Path.GetFullPath(currentLoaded);
string fullNext = Path.GetFullPath(nextScript.Path);
isSameScript = string.Equals(fullLoaded, fullNext, StringComparison.OrdinalIgnoreCase);
}
}
catch
{
isSameScript = string.Equals(currentLoaded, nextScript.Path, StringComparison.OrdinalIgnoreCase);
}
if (isSameScript)
{
nextScript.Attempt++;
PrepareRun(nextScript);
_runActive = true;
Log($"{nextScript.Name} was already running again; counted as try {nextScript.Attempt}/{MaxAttempts}.");
_ = _discord.SendEmbedAsync($"Script Resumed [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**{botName}** has resumed execution of **{nextScript.Name}** after reconnection.", 0x00FF00);
return;
}
System.Diagnostics.Trace.WriteLine($"Stopping lingering script ({currentLoaded}) before launching scheduled script ({nextScript.Name})...");
try
{
await _manager.StopScript();
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Could not stop the lingering script: {ex.Message}");
}
await Task.Delay(1500);
if (!IsRunningQueue || _queueCts?.IsCancellationRequested == true) return;
}
nextScript.Attempt++;
PrepareRun(nextScript);
Log($"Starting {nextScript.Name} ({CurrentIndex + 1}/{ScriptQueue.Count}, try {nextScript.Attempt}/{MaxAttempts}).");
_ = _discord.SendEmbedAsync($"Script Started [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**{botName}** has begun execution of **{nextScript.Name}**.", 0x00FF00);
try
{
_manager.OverrideStorage = nextScript.Storage;
_manager.SetLoadedScript(nextScript.Path);
_manager.SilentConfig = true;
Exception? startEx;
try { startEx = await _manager.StartScript(); }
finally { _manager.SilentConfig = false; }
if (startEx != null)
{
_manager.OverrideStorage = null;
var actualStartEx = Unwrap(startEx);
System.Diagnostics.Trace.WriteLine($"Scheduler script failed to start: {actualStartEx.Message}");
var fields = new List<object> { new { name = "Error", value = $"```{actualStartEx.Message}```", inline = false } };
_ = _discord.SendEmbedAsync($"Script Error [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**{botName}** failed to start **{nextScript.Name}**.", 0xFF0000, fields);
HandleFailure(nextScript, "Could not start", actualStartEx.Message);
ScheduleNext(3000);
return;
}
_runActive = true;
}
catch (Exception ex)
{
_manager.OverrideStorage = null;
var actualEx = Unwrap(ex);
System.Diagnostics.Trace.WriteLine($"Scheduler script crash: {actualEx.Message}");
var fields = new List<object> { new { name = "Error", value = $"```{actualEx.Message}```", inline = false } };
_ = _discord.SendEmbedAsync($"Script Error [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**{botName}** crashed while starting **{nextScript.Name}**.", 0xFF0000, fields);
HandleFailure(nextScript, "Crashed", actualEx.Message);
ScheduleNext(3000);
}
}
private async void OnScriptStopped(StopInfo info)
{
await _advanceGate.WaitAsync();
try
{
await HandleScriptStopped(info);
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Handling a script stop failed: {ex}");
}
finally
{
_advanceGate.Release();
}
}
private async Task HandleScriptStopped(StopInfo info)
{
_manager.OverrideStorage = null;
if (!IsRunningQueue || _queueCts?.IsCancellationRequested == true) return;
if (info.Generation != System.Threading.Volatile.Read(ref _runGeneration) || !_runActive)
{
Trace.WriteLine("[Scheduler] A script stop that is not the current queue run was ignored.");
return;
}
_runActive = false;
_ownStopReason = null;
if (CurrentIndex < ScriptQueue.Count)
{
_scriptStopwatch.Stop();
IScriptPlayer? player = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<IScriptPlayer>();
string botName = GetBotUsername(player);
bool loggedIn = true;
try
{
loggedIn = player == null || await Task.Run(() => player.LoggedIn);
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Could not read the login state: {ex.Message}");
}
if (!IsRunningQueue || CurrentIndex >= ScriptQueue.Count)
return;
var item = ScriptQueue[CurrentIndex];
if (info.OwnReason is not null)
{
HandleFailure(item, info.OwnReason, null);
}
else if (!loggedIn)
{
HandleFailure(item, "Disconnected", null);
}
else if (info.Errored)
{
var fields = new List<object> { new { name = "Error", value = $"```{info.Error}```", inline = false } };
_ = _discord.SendEmbedAsync($"Script Error [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**{botName}** hit an error in **{item.Name}**.", 0xFF0000, fields);
HandleFailure(item, "Failed", info.Error);
}
else if (info.External)
{
if (_lastWatchdogTier >= 2 && (DateTime.UtcNow - _lastWatchdogTierAt).TotalSeconds <= 20)
{
HandleFailure(item, "Stalled", "the watchdog restarted it");
}
else
{
PauseQueue(item, botName);
return;
}
}
else
{
item.Status = "Completed";
item.LastResult = "Completed";
item.Duration = GetFormattedDuration();
_lastResult = "Completed";
Log($"{item.Name} completed after {item.Duration} (try {item.Attempt}/{MaxAttempts}).");
var fields = new List<object>
{
new { name = "Duration", value = item.Duration, inline = true }
};
_ = _discord.SendEmbedAsync($"Farming Session Concluded [{CurrentIndex + 1}/{ScriptQueue.Count}]", $"**{botName}** has finished execution of **{item.Name}**.", 0xFF0000, fields);
CurrentIndex++;
}
}
ScheduleNext(2000);
}
private void StartStallTimer()
{
StopStallTimer();
_lastWatchdogTier = 0;
_lastWatchdogTierAt = DateTime.MinValue;
_stallTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
_stallTimer.Tick += StallTimer_Tick;
_stallTimer.Start();
}
private void StopStallTimer()
{
if (_stallTimer is null)
return;
_stallTimer.Stop();
_stallTimer.Tick -= StallTimer_Tick;
_stallTimer = null;
}
private async void StallTimer_Tick(object? sender, EventArgs e)
{
if (_checkingStall)
return;
_checkingStall = true;
try
{
await CheckForStall();
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Stall check failed: {ex.Message}");
}
finally
{
_checkingStall = false;
}
}
private async Task CheckForStall()
{
if (!IsRunningQueue || !_runActive || _ownStopReason is not null || !_manager.ScriptRunning || _manager.ScriptPaused)
return;
var ioc = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default;
var watchdog = ioc.GetService<Skua.Core.Interfaces.Services.IScriptWatchdogService>();
var options = ioc.GetService<IScriptOption>();
if (watchdog is null || options is null || !options.EnableScriptWatchdog)
return;
IScriptPlayer? player = ioc.GetService<IScriptPlayer>();
if (player is null || !await Task.Run(() => player.LoggedIn))
return;
if (!IsRunningQueue || !_runActive || _ownStopReason is not null || CurrentIndex >= ScriptQueue.Count)
return;
int tier = watchdog.CurrentTier;
_lastWatchdogTier = tier;
_lastWatchdogTierAt = DateTime.UtcNow;
int limit = Math.Max(options.ScriptWatchdogTimeout, 300) + 180;
int idle = watchdog.IsRunning ? watchdog.SecondsSinceLastProgress : 0;
if (tier < 3 && idle <= limit)
return;
var item = ScriptQueue[CurrentIndex];
string why = tier >= 3 ? "the watchdog reached its restart tier" : $"no progress for {idle}s";
Log($"{item.Name} stalled ({why}); stopping it to try again.");
item.Status = "Stalled, stopping";
_ownStopReason = "Stalled";
try
{
await _manager.StopScript();
}
catch (Exception ex)
{
Trace.WriteLine($"[Scheduler] Could not stop the stalled script: {ex.Message}");
}
}
private string GetBotUsername(IScriptPlayer? player)
{
if (player != null && !string.IsNullOrWhiteSpace(player.Username) && player.Username != "loginInfo.strUsername")
return player.Username;
try
{
var servers = CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<IScriptServers>();
if (servers != null && !string.IsNullOrWhiteSpace(servers.CachedUsername))
return servers.CachedUsername!;
}
catch { }
return "MVS Bot";
}
}
