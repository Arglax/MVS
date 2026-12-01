using System;
using Avalonia.Controls;
using Skua.App.Avalonia.ViewModels.CoreBotsOptions;
namespace Skua.App.Avalonia.Views;
public partial class CBOClassEquipmentView : UserControl
{
public CBOClassEquipmentView()
{
InitializeComponent();
SizeChanged += (_, _) => UpdateColumns();
AttachedToVisualTree += (_, _) =>
{
UpdateColumns();
if (DataContext is CBOClassEquipmentViewModel vm)
vm.RefreshInventoryCommand.Execute(null);
};
}
private void UpdateColumns()
{
bool singleColumn = (Bounds.Width > 0 && Bounds.Width < 540)
|| (OperatingSystem.IsAndroid() && (Bounds.Width <= 0 || Bounds.Width < 560));
if (singleColumn)
{
CardsGrid.ColumnDefinitions = new ColumnDefinitions("*");
CardsGrid.RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto");
for (int i = 0; i < CardsGrid.Children.Count; i++)
{
Grid.SetRow(CardsGrid.Children[i], i);
Grid.SetColumn(CardsGrid.Children[i], 0);
}
}
else
{
CardsGrid.ColumnDefinitions = new ColumnDefinitions("*,*");
CardsGrid.RowDefinitions = new RowDefinitions("Auto,Auto");
for (int i = 0; i < CardsGrid.Children.Count; i++)
{
Grid.SetRow(CardsGrid.Children[i], i / 2);
Grid.SetColumn(CardsGrid.Children[i], i % 2);
}
}
}
}
