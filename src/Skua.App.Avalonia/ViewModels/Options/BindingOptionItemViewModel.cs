using CommunityToolkit.Mvvm.Input;
using Skua.Core.Interfaces;
using Skua.Shared.Avalonia.ViewModels.Options;
using System;
using System.ComponentModel;
namespace Skua.App.Avalonia.ViewModels.Options;
public interface IBindingOptionItem
{
string Binding { get; }
}
public class BindingOptionItemViewModel<TDisplay, TOptionBindingTarget> : CommandOptionItemViewModel, IBindingOptionItem, IDisposable
where TOptionBindingTarget : class, IOptionDictionary, INotifyPropertyChanged
{
private readonly string _binding;
private readonly TOptionBindingTarget _options;
private bool _disposed;
public string Binding => _binding;
public BindingOptionItemViewModel(string content, string binding, TOptionBindingTarget options, IRelayCommand command) : base(content, command, typeof(TDisplay))
{
_binding = binding;
_options = options;
Value = _options.OptionDictionary[_binding].Invoke();
_options.PropertyChanged += Option_PropertyChanged;
Refresh(0);
}
public BindingOptionItemViewModel(string content, string tag, string binding, TOptionBindingTarget options, IRelayCommand command) : base(content, tag, command, typeof(TDisplay))
{
_binding = binding;
_options = options;
Value = _options.OptionDictionary[_binding].Invoke();
_options.PropertyChanged += Option_PropertyChanged;
Refresh(0);
}
public BindingOptionItemViewModel(string content, string description, string tag, string binding, TOptionBindingTarget options, IRelayCommand command) : base(content, description, tag, command, typeof(TDisplay))
{
_binding = binding;
_options = options;
Value = _options.OptionDictionary[_binding].Invoke();
_options.PropertyChanged += Option_PropertyChanged;
Refresh(0);
}
private void Option_PropertyChanged(object? sender, PropertyChangedEventArgs e)
{
if (e.PropertyName == _binding)
Refresh(400);
}
private void Refresh(int delayMs)
{
_ = System.Threading.Tasks.Task.Run(async () =>
{
try
{
if (delayMs > 0)
await System.Threading.Tasks.Task.Delay(delayMs).ConfigureAwait(false);
if (_disposed)
return;
object? value = _options.OptionDictionary[_binding].Invoke();
if (value is null)
return;
global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
{
if (!_disposed && !Equals(Value, value))
Value = value;
});
}
catch
{
}
});
}
public void Dispose()
{
if (_disposed) return;
_disposed = true;
_options.PropertyChanged -= Option_PropertyChanged;
GC.SuppressFinalize(this);
}
~BindingOptionItemViewModel()
{
Dispose();
}
}
