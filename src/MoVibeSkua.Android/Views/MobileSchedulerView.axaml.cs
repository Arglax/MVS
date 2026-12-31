using Avalonia.Controls;
namespace MoVibeSkua.Android.Views;
public partial class MobileSchedulerView : UserControl
{
public MobileSchedulerView()
{
InitializeComponent();
}
private void QueueList_ContainerPrepared(object? sender, ContainerPreparedEventArgs e)
{
e.Container.Tag = (e.Index + 1).ToString();
}
private void QueueList_ContainerIndexChanged(object? sender, ContainerIndexChangedEventArgs e)
{
e.Container.Tag = (e.NewIndex + 1).ToString();
}
}
