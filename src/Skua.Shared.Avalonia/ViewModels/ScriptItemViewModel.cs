using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;
namespace Skua.Shared.Avalonia.ViewModels;
public partial class ScriptItemViewModel : ObservableObject
{
public ScriptItemViewModel(string path)
{
Path = path;
Name = System.IO.Path.GetFileName(path);
Status = "Queued";
}
[ObservableProperty]
private string _name;
[ObservableProperty]
private string _path;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(IsRunning), nameof(IsDone), nameof(IsStopped), nameof(IsProblem))]
private string _status;
public bool IsRunning => Status?.StartsWith("Running", System.StringComparison.Ordinal) == true;
public bool IsDone => Status == "Completed";
public bool IsStopped => Status == "Stopped" || Status?.StartsWith("Paused", System.StringComparison.Ordinal) == true;
public bool IsProblem => Status is not null && !IsRunning && !IsDone && !IsStopped && Status != "Queued";
[ObservableProperty]
private string _duration = "00:00";
public int Attempt { get; set; }
public string LastResult { get; set; } = string.Empty;
public System.Guid Id { get; set; } = System.Guid.NewGuid();
public string Storage => $"Queue_{System.IO.Path.GetFileNameWithoutExtension(Path)}_{Id}";
}
