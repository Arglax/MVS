using Avalonia;
using Avalonia.Controls;
namespace MoVibeSkua.Android.Views;
public partial class ScheduledLoginView : UserControl
{
public ScheduledLoginView()
{
InitializeComponent();
}
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
base.OnAttachedToVisualTree(e);
if (DataContext is ViewModels.ScheduledLoginViewModel vm)
vm.RefreshState();
}
}
