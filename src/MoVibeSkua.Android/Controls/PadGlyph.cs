using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using MoVibeSkua.Android.Input;
namespace MoVibeSkua.Android.Controls;
public sealed class PadGlyph : Control
{
public static readonly StyledProperty<GamepadInputCode> InputProperty =
AvaloniaProperty.Register<PadGlyph, GamepadInputCode>(nameof(Input));
public static readonly StyledProperty<ControllerKind> KindProperty =
AvaloniaProperty.Register<PadGlyph, ControllerKind>(nameof(Kind));
public static readonly StyledProperty<double> SizeProperty =
AvaloniaProperty.Register<PadGlyph, double>(nameof(Size), 22);
public static readonly StyledProperty<bool> AllArmsProperty =
AvaloniaProperty.Register<PadGlyph, bool>(nameof(AllArms));
public bool AllArms
{
get => GetValue(AllArmsProperty);
set => SetValue(AllArmsProperty, value);
}
private static readonly IBrush Plate = new SolidColorBrush(Color.Parse("#231B12"));
private static readonly IBrush Rim = new SolidColorBrush(Color.Parse("#8A6A2A"));
private static readonly IBrush Gold = new SolidColorBrush(Color.Parse("#F7C948"));
private static readonly IBrush Dim = new SolidColorBrush(Color.Parse("#4A3A22"));
private static readonly IBrush Cream = new SolidColorBrush(Color.Parse("#F1E6C8"));
private static readonly IBrush Blue = new SolidColorBrush(Color.Parse("#7FB2FF"));
private static readonly IBrush Red = new SolidColorBrush(Color.Parse("#FF7B7B"));
private static readonly IBrush Pink = new SolidColorBrush(Color.Parse("#F29BD0"));
private static readonly IBrush Green = new SolidColorBrush(Color.Parse("#6FD8B0"));
private static readonly IBrush XboxGreen = new SolidColorBrush(Color.Parse("#7FD67F"));
static PadGlyph()
{
AffectsRender<PadGlyph>(InputProperty, KindProperty, SizeProperty, AllArmsProperty);
AffectsMeasure<PadGlyph>(InputProperty, KindProperty, SizeProperty);
}
public GamepadInputCode Input
{
get => GetValue(InputProperty);
set => SetValue(InputProperty, value);
}
public ControllerKind Kind
{
get => GetValue(KindProperty);
set => SetValue(KindProperty, value);
}
public double Size
{
get => GetValue(SizeProperty);
set => SetValue(SizeProperty, value);
}
private static bool IsFace(GamepadInputCode code)
=> code is GamepadInputCode.ButtonA or GamepadInputCode.ButtonB or GamepadInputCode.ButtonX or GamepadInputCode.ButtonY;
private static bool IsDpad(GamepadInputCode code)
=> code is GamepadInputCode.DpadUp or GamepadInputCode.DpadDown or GamepadInputCode.DpadLeft or GamepadInputCode.DpadRight;
private static FormattedText Text(string text, double size, IBrush brush)
=> new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold), size, brush);
protected override Size MeasureOverride(Size availableSize)
{
double s = Size;
GamepadInputCode code = Input;
if (code == GamepadInputCode.None)
return default;
if (IsFace(code) || IsDpad(code))
return new Size(s, s);
FormattedText label = Text(GamepadCatalog.ShortLabel(code, Kind), s * 0.5, Gold);
return new Size(Math.Max(s, Math.Ceiling(label.Width) + s * 0.55), s);
}
public override void Render(DrawingContext context)
{
GamepadInputCode code = Input;
if (code == GamepadInputCode.None)
return;
double s = Size;
if (IsFace(code))
DrawFace(context, code, s);
else if (IsDpad(code))
DrawDpad(context, code, s);
else
DrawPill(context, code, s);
}
private void DrawPill(DrawingContext context, GamepadInputCode code, double s)
{
FormattedText label = Text(GamepadCatalog.ShortLabel(code, Kind), s * 0.5, Gold);
double w = Bounds.Width > 0 ? Bounds.Width : Math.Max(s, label.Width + s * 0.55);
Rect r = new Rect(0.5, 1.5, w - 1, s - 3);
context.DrawRectangle(Plate, new Pen(Rim, 1), r, s * 0.27, s * 0.27);
context.DrawText(label, new Point((w - label.Width) / 2, (s - label.Height) / 2));
}
private void DrawDpad(DrawingContext context, GamepadInputCode code, double s)
{
double arm = s * 0.30;
double c = s / 2;
Rect up = new Rect(c - arm / 2, s * 0.06, arm, s * 0.36);
Rect down = new Rect(c - arm / 2, s * 0.58, arm, s * 0.36);
Rect left = new Rect(s * 0.06, c - arm / 2, s * 0.36, arm);
Rect right = new Rect(s * 0.58, c - arm / 2, s * 0.36, arm);
bool all = AllArms;
context.DrawRectangle(all ? Gold : Dim, null, new Rect(c - arm / 2, c - arm / 2, arm, arm));
context.DrawRectangle(all || code == GamepadInputCode.DpadUp ? Gold : Dim, null, up, 2, 2);
context.DrawRectangle(all || code == GamepadInputCode.DpadDown ? Gold : Dim, null, down, 2, 2);
context.DrawRectangle(all || code == GamepadInputCode.DpadLeft ? Gold : Dim, null, left, 2, 2);
context.DrawRectangle(all || code == GamepadInputCode.DpadRight ? Gold : Dim, null, right, 2, 2);
}
private void DrawFace(DrawingContext context, GamepadInputCode code, double s)
{
ControllerKind kind = Kind;
double c = s / 2;
if (kind != ControllerKind.Generic)
{
context.DrawEllipse(Plate, new Pen(Rim, 1), new Point(c, c), c - 0.5, c - 0.5);
DrawSymbol(context, code, kind, s, null);
return;
}
DrawSymbol(context, code, kind, s, null);
}
public static void DrawSymbol(DrawingContext context, GamepadInputCode code, ControllerKind kind, double s, IBrush? ink)
{
double c = s / 2;
if (kind == ControllerKind.Generic)
{
double r = s * 0.15;
double d = s * 0.32;
context.DrawEllipse(code == GamepadInputCode.ButtonY ? Gold : Dim, null, new Point(c, c - d), r, r);
context.DrawEllipse(code == GamepadInputCode.ButtonX ? Gold : Dim, null, new Point(c - d, c), r, r);
context.DrawEllipse(code == GamepadInputCode.ButtonB ? Gold : Dim, null, new Point(c + d, c), r, r);
context.DrawEllipse(code == GamepadInputCode.ButtonA ? Gold : Dim, null, new Point(c, c + d), r, r);
return;
}
if (kind == ControllerKind.PlayStation)
{
double h = s * 0.20;
double stroke = Math.Max(1.5, s * 0.09);
switch (code)
{
case GamepadInputCode.ButtonA:
Pen cross = new Pen(ink ?? Blue, stroke, lineCap: PenLineCap.Round);
context.DrawLine(cross, new Point(c - h, c - h), new Point(c + h, c + h));
context.DrawLine(cross, new Point(c + h, c - h), new Point(c - h, c + h));
break;
case GamepadInputCode.ButtonB:
context.DrawEllipse(null, new Pen(ink ?? Red, stroke), new Point(c, c), h * 1.1, h * 1.1);
break;
case GamepadInputCode.ButtonX:
context.DrawRectangle(null, new Pen(ink ?? Pink, stroke), new Rect(c - h, c - h, h * 2, h * 2));
break;
default:
StreamGeometry tri = new();
using (StreamGeometryContext g = tri.Open())
{
g.BeginFigure(new Point(c, c - h * 1.25), false);
g.LineTo(new Point(c + h * 1.2, c + h * 0.85));
g.LineTo(new Point(c - h * 1.2, c + h * 0.85));
g.EndFigure(true);
}
context.DrawGeometry(null, new Pen(ink ?? Green, stroke, lineJoin: PenLineJoin.Round), tri);
break;
}
return;
}
string letter;
IBrush brush;
if (kind == ControllerKind.Nintendo)
{
letter = code switch
{
GamepadInputCode.ButtonA => "B",
GamepadInputCode.ButtonB => "A",
GamepadInputCode.ButtonX => "Y",
_ => "X",
};
brush = Cream;
}
else
{
(letter, brush) = code switch
{
GamepadInputCode.ButtonA => ("A", XboxGreen),
GamepadInputCode.ButtonB => ("B", Red),
GamepadInputCode.ButtonX => ("X", Blue),
_ => ("Y", Gold),
};
}
FormattedText text = Text(letter, s * 0.56, ink ?? brush);
context.DrawText(text, new Point(c - text.Width / 2, c - text.Height / 2));
}
}
