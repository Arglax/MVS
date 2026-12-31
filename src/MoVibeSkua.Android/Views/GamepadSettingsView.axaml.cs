using Avalonia;
using Avalonia.Controls;
using MoVibeSkua.Android.ViewModels;
namespace MoVibeSkua.Android.Views;
public partial class GamepadSettingsView : UserControl
{
public GamepadSettingsView()
{
InitializeComponent();
}
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
base.OnAttachedToVisualTree(e);
Avalonia.Platform.Storage.IStorageProvider? storage = TopLevel.GetTopLevel(this)?.StorageProvider;
if (this.FindControl<Button>("SaveMappingButton") is { } save)
save.CommandParameter = storage;
if (this.FindControl<Button>("OpenMappingButton") is { } open)
open.CommandParameter = storage;
if (DataContext is GamepadSettingsViewModel vm)
{
vm.LoadFromService();
vm.StartPressFeedback();
}
}
protected override void OnDataContextChanged(System.EventArgs e)
{
base.OnDataContextChanged(e);
if (DataContext is GamepadSettingsViewModel vm && TopLevel.GetTopLevel(this) is not null)
vm.StartPressFeedback();
}
protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
{
if (DataContext is GamepadSettingsViewModel vm)
{
vm.CancelCaptureCommand.Execute(null);
vm.StopPressFeedback();
}
base.OnDetachedFromVisualTree(e);
}
}
