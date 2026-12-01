using System;
using Avalonia.Controls;
using Avalonia.Layout;
namespace Skua.App.Avalonia.Views;
public partial class CoreBotsView : UserControl
{
public CoreBotsView()
{
InitializeComponent();
SizeChanged += (_, _) => UpdateResponsiveLayout();
AttachedToVisualTree += (_, _) => UpdateResponsiveLayout();
}
private void UpdateResponsiveLayout()
{
bool compact = (Bounds.Width > 0 && Bounds.Width < 560)
|| (OperatingSystem.IsAndroid() && (Bounds.Width <= 0 || Bounds.Width < 600));
if (compact)
{
HeaderGrid.ColumnDefinitions = new ColumnDefinitions("*");
HeaderGrid.RowDefinitions = new RowDefinitions("Auto,Auto");
Grid.SetRow(ActionsWrap, 1);
Grid.SetColumn(ActionsWrap, 0);
ActionsWrap.HorizontalAlignment = HorizontalAlignment.Left;
TabsGrid.ColumnDefinitions = new ColumnDefinitions("*");
TabsGrid.RowDefinitions = new RowDefinitions("Auto,Auto");
Grid.SetRow(OptionsSearchBox, 1);
Grid.SetColumn(OptionsSearchBox, 0);
OptionsSearchBox.Width = double.NaN;
OptionsSearchBox.HorizontalAlignment = HorizontalAlignment.Stretch;
}
else
{
HeaderGrid.ColumnDefinitions = new ColumnDefinitions("Auto,*");
HeaderGrid.RowDefinitions = new RowDefinitions("Auto");
Grid.SetRow(ActionsWrap, 0);
Grid.SetColumn(ActionsWrap, 1);
ActionsWrap.HorizontalAlignment = HorizontalAlignment.Right;
TabsGrid.ColumnDefinitions = new ColumnDefinitions("*,Auto");
TabsGrid.RowDefinitions = new RowDefinitions("Auto");
Grid.SetRow(OptionsSearchBox, 0);
Grid.SetColumn(OptionsSearchBox, 1);
OptionsSearchBox.Width = 220;
OptionsSearchBox.HorizontalAlignment = HorizontalAlignment.Right;
}
}
}
