using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
namespace Skua.App.Avalonia.Views;
public partial class CBOptionsView : UserControl
{
public CBOptionsView()
{
InitializeComponent();
LayoutUpdated += (_, _) => UpdateColumns();
SizeChanged += (_, _) => UpdateColumns();
}
private void UpdateColumns()
{
int cols = OperatingSystem.IsAndroid() || (Bounds.Width > 0 && Bounds.Width < 560) ? 1 : 2;
OptionsList.Classes.Set("two-col", cols == 2);
foreach (UniformGrid grid in this.GetVisualDescendants().OfType<UniformGrid>())
{
if (grid.Columns != cols)
grid.Columns = cols;
}
}
}
