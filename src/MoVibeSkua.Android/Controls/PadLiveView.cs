using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using MoVibeSkua.Android.Input;
namespace MoVibeSkua.Android.Controls;
public sealed class PadLiveView : Control
{
private const double DesignW = 480;
private const double DesignH = 250;
private static readonly IBrush Body = new SolidColorBrush(Color.Parse("#1D160E"));
private static readonly IBrush Plate = new SolidColorBrush(Color.Parse("#231B12"));
private static readonly IBrush Rim = new SolidColorBrush(Color.Parse("#8A6A2A"));
private static readonly IBrush Gold = new SolidColorBrush(Color.Parse("#F7C948"));
private static readonly IBrush Seen = new SolidColorBrush(Color.Parse("#6FD8B0"));
private static readonly IBrush Dim = new SolidColorBrush(Color.Parse("#4A3A22"));
private static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#2A1D05"));
private static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#B9A77A"));
private readonly HashSet<GamepadInputCode> _held = new();
private readonly HashSet<GamepadInputCode> _seen = new();
private float _lx, _ly, _rx, _ry;
private bool _watching;
protected override Size MeasureOverride(Size availableSize)
{
double w = double.IsInfinity(availableSize.Width) ? DesignW : Math.Min(availableSize.Width, 560);
return new Size(w, w * DesignH / DesignW);
}
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
base.OnAttachedToVisualTree(e);
Watch(true);
}
protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
{
Watch(false);
base.OnDetachedFromVisualTree(e);
}
private void Watch(bool on)
{
if (_watching == on)
return;
_watching = on;
GamepadService service = GamepadService.Instance;
if (on)
{
service.RawButton += OnRawButton;
service.RawSticks += OnRawSticks;
service.ConfigChanged += OnChanged;
service.DevicesChanged += OnChanged;
service.AddRawWatcher();
}
else
{
service.RawButton -= OnRawButton;
service.RawSticks -= OnRawSticks;
service.ConfigChanged -= OnChanged;
service.DevicesChanged -= OnChanged;
service.RemoveRawWatcher();
_held.Clear();
_lx = _ly = _rx = _ry = 0;
}
}
private void OnChanged() => Dispatcher.UIThread.Post(InvalidateVisual);
private void OnRawButton(GamepadInputCode code, bool down)
{
if (down)
{
_held.Add(code);
_seen.Add(code);
}
else
{
_held.Remove(code);
}
InvalidateVisual();
}
private void OnRawSticks(float lx, float ly, float rx, float ry)
{
_lx = lx; _ly = ly; _rx = rx; _ry = ry;
InvalidateVisual();
}
private static FormattedText Label(string text, double size, IBrush brush)
=> new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold), size, brush);
private IPen RimFor(GamepadInputCode code, double width = 1.5)
=> new Pen(_held.Contains(code) ? Gold : _seen.Contains(code) ? Seen : Rim, width);
public override void Render(DrawingContext context)
{
double scale = Bounds.Width / DesignW;
if (scale <= 0)
return;
ControllerKind kind = GamepadService.Instance.GlyphKind;
using (context.PushTransform(Matrix.CreateScale(scale, scale)))
{
Pill(context, GamepadInputCode.TriggerLeft, kind, new Rect(48, 2, 74, 22));
Pill(context, GamepadInputCode.ButtonL1, kind, new Rect(48, 28, 74, 22));
Pill(context, GamepadInputCode.TriggerRight, kind, new Rect(358, 2, 74, 22));
Pill(context, GamepadInputCode.ButtonR1, kind, new Rect(358, 28, 74, 22));
StreamGeometry body = new();
using (StreamGeometryContext g = body.Open())
{
g.BeginFigure(new Point(100, 56), true);
g.LineTo(new Point(380, 56));
g.CubicBezierTo(new Point(430, 56), new Point(455, 110), new Point(462, 190));
g.CubicBezierTo(new Point(466, 236), new Point(425, 244), new Point(400, 212));
g.LineTo(new Point(368, 176));
g.LineTo(new Point(112, 176));
g.LineTo(new Point(80, 212));
g.CubicBezierTo(new Point(55, 244), new Point(14, 236), new Point(18, 190));
g.CubicBezierTo(new Point(25, 110), new Point(50, 56), new Point(100, 56));
g.EndFigure(true);
}
context.DrawGeometry(Body, new Pen(Rim, 2), body);
Point d = new(112, 112);
context.DrawRectangle(Dim, null, new Rect(d.X - 8, d.Y - 8, 16, 16));
Arm(context, GamepadInputCode.DpadUp, new Rect(d.X - 8, d.Y - 30, 16, 22));
Arm(context, GamepadInputCode.DpadDown, new Rect(d.X - 8, d.Y + 8, 16, 22));
Arm(context, GamepadInputCode.DpadLeft, new Rect(d.X - 30, d.Y - 8, 22, 16));
Arm(context, GamepadInputCode.DpadRight, new Rect(d.X + 8, d.Y - 8, 22, 16));
Point f = new(368, 112);
Face(context, GamepadInputCode.ButtonY, kind, new Point(f.X, f.Y - 27));
Face(context, GamepadInputCode.ButtonX, kind, new Point(f.X - 27, f.Y));
Face(context, GamepadInputCode.ButtonB, kind, new Point(f.X + 27, f.Y));
Face(context, GamepadInputCode.ButtonA, kind, new Point(f.X, f.Y + 27));
Pill(context, GamepadInputCode.ButtonSelect, kind, new Rect(166, 70, 52, 18));
Pill(context, GamepadInputCode.ButtonStart, kind, new Rect(262, 70, 52, 18));
Pill(context, GamepadInputCode.ButtonMode, kind, new Rect(218, 100, 44, 18));
Stick(context, GamepadInputCode.ButtonL3, new Point(176, 150), _lx, _ly);
Stick(context, GamepadInputCode.ButtonR3, new Point(304, 150), _rx, _ry);
}
}
private void Pill(DrawingContext context, GamepadInputCode code, ControllerKind kind, Rect r)
{
bool held = _held.Contains(code);
context.DrawRectangle(held ? Gold : Plate, RimFor(code), r, 8, 8);
FormattedText t = Label(GamepadCatalog.ShortLabel(code, kind), 11, held ? Ink : Muted);
context.DrawText(t, new Point(r.Center.X - t.Width / 2, r.Center.Y - t.Height / 2));
}
private void Arm(DrawingContext context, GamepadInputCode code, Rect r)
{
bool held = _held.Contains(code);
context.DrawRectangle(held ? Gold : Dim, held || !_seen.Contains(code) ? null : new Pen(Seen, 1.5), r, 3, 3);
}
private void Face(DrawingContext context, GamepadInputCode code, ControllerKind kind, Point c)
{
const double s = 26;
bool held = _held.Contains(code);
context.DrawEllipse(held ? Gold : Plate, RimFor(code, 2), c, s / 2, s / 2);
if (kind == ControllerKind.Generic)
return;
using (context.PushTransform(Matrix.CreateTranslation(c.X - s / 2, c.Y - s / 2)))
PadGlyph.DrawSymbol(context, code, kind, s, held ? Ink : null);
}
private void Stick(DrawingContext context, GamepadInputCode click, Point c, float x, float y)
{
bool moved = Math.Abs(x) > 0.15f || Math.Abs(y) > 0.15f;
bool held = _held.Contains(click);
context.DrawEllipse(Plate, new Pen(held ? Gold : _seen.Contains(click) ? Seen : Rim, 2), c, 24, 24);
Point knob = new(c.X + Math.Clamp(x, -1f, 1f) * 11, c.Y + Math.Clamp(y, -1f, 1f) * 11);
context.DrawEllipse(held || moved ? Gold : Dim, null, knob, 12, 12);
}
}
