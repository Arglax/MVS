using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using MoVibeSkua.Android.ViewModels;
namespace MoVibeSkua.Android.Views;
public partial class SupportView : UserControl
{
private const string QrAsset = "avares://MoVibeSkua/Images/instapay-qr.png";
private SupportViewModel? _vm;
private Control? _qrOverlay;
public SupportView()
{
InitializeComponent();
DataContextChanged += (_, _) => Hook(DataContext as SupportViewModel);
}
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
base.OnAttachedToVisualTree(e);
if (this.FindControl<Button>("AttachButton") is { } attach)
attach.CommandParameter = TopLevel.GetTopLevel(this)?.StorageProvider;
}
protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
{
CloseQr();
base.OnDetachedFromVisualTree(e);
}
private void Hook(SupportViewModel? vm)
{
if (_vm is not null)
_vm.InstaPayQrRequested -= ShowQr;
_vm = vm;
if (_vm is not null)
_vm.InstaPayQrRequested += ShowQr;
}
private void ShowQr()
{
if (_qrOverlay is not null)
return;
TopLevel? top = TopLevel.GetTopLevel(this);
OverlayLayer? layer = OverlayLayer.GetOverlayLayer(this);
if (top is null || layer is null)
return;
Bitmap qr;
using (System.IO.Stream stream = AssetLoader.Open(new Uri(QrAsset)))
qr = new Bitmap(stream);
Point origin = this.TranslatePoint(new Point(0, 0), top) ?? new Point(0, 0);
Size screen = Bounds.Width > 0 && Bounds.Height > 0 ? Bounds.Size : top.ClientSize;
double side = Math.Max(160, Math.Min(screen.Width, screen.Height) * 0.66);
StackPanel content = new()
{
HorizontalAlignment = HorizontalAlignment.Center,
VerticalAlignment = VerticalAlignment.Center,
Spacing = 12,
Children =
{
new TextBlock
{
Text = "InstaPay / MariBank",
Foreground = Brushes.White,
FontSize = 18,
FontWeight = FontWeight.Bold,
HorizontalAlignment = HorizontalAlignment.Center,
},
new Border
{
Background = Brushes.White,
CornerRadius = new CornerRadius(12),
Padding = new Thickness(10),
HorizontalAlignment = HorizontalAlignment.Center,
Child = new Image { Source = qr, Width = side, Height = side, Stretch = Stretch.Uniform },
},
new TextBlock
{
Text = "Scan with GCash, Maya, MariBank or any bank app with InstaPay. Tap anywhere to close.",
Foreground = new SolidColorBrush(Color.Parse("#F7C948")),
FontSize = 14,
TextWrapping = TextWrapping.Wrap,
TextAlignment = TextAlignment.Center,
MaxWidth = Math.Max(240, side),
HorizontalAlignment = HorizontalAlignment.Center,
},
},
};
Grid overlay = new()
{
Width = screen.Width,
Height = screen.Height,
Background = new SolidColorBrush(Color.Parse("#F0000000")),
Children = { content },
};
overlay.PointerPressed += (_, args) =>
{
args.Handled = true;
CloseQr();
};
Canvas.SetLeft(overlay, origin.X);
Canvas.SetTop(overlay, origin.Y);
_qrOverlay = overlay;
layer.Children.Add(overlay);
}
private void CloseQr()
{
if (_qrOverlay is null)
return;
if (_qrOverlay.Parent is OverlayLayer layer)
layer.Children.Remove(_qrOverlay);
_qrOverlay = null;
}
}
