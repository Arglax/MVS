using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.DependencyInjection;
namespace MoVibeSkua.Android.Input;
public static class PadMenuNav
{
public static event Action? HintsChanged;
public static bool HintsVisible { get; private set; }
public static bool Suspended { get; set; }
public static bool IsNavInput(GamepadInputCode code)
=> code is GamepadInputCode.DpadUp or GamepadInputCode.DpadDown or GamepadInputCode.DpadLeft or GamepadInputCode.DpadRight
or GamepadInputCode.ButtonA or GamepadInputCode.ButtonB or GamepadInputCode.ButtonL1 or GamepadInputCode.ButtonR1;
public static bool IsActive()
{
if (Platform.Headless.Active)
return false;
ViewModels.ShellViewModel? shell = Ioc.Default.GetService<ViewModels.ShellViewModel>();
if (shell is null)
return false;
return (shell.HasPage && !shell.IsGameMaximized) || shell.IsMenuOpen || DialogLayer() is not null;
}
public static void RefreshHints() => HintsChanged?.Invoke();
public static void SetHints(bool visible)
{
if (HintsVisible == visible)
return;
HintsVisible = visible;
if (!visible)
ShowRing(null);
HintsChanged?.Invoke();
}
public static bool Handle(GamepadInputCode code, bool down, bool repeat)
{
if (!IsNavInput(code))
return false;
if (!down)
return true;
bool isDpad = code is GamepadInputCode.DpadUp or GamepadInputCode.DpadDown or GamepadInputCode.DpadLeft or GamepadInputCode.DpadRight;
if (repeat && !isDpad)
return true;
try
{
TopLevel? top = MoVibeSkua.Android.App.MainView is { } view ? TopLevel.GetTopLevel(view) : null;
if (top is null)
return false;
ViewModels.ShellViewModel? shell = Ioc.Default.GetService<ViewModels.ShellViewModel>();
if (shell is { HasPage: true })
SetHints(true);
Visual scope = Scope(top);
InputElement? focused = top.FocusManager?.GetFocusedElement() as InputElement;
if (focused is not null && (!focused.IsEffectivelyVisible || !focused.IsEffectivelyEnabled
|| (!ReferenceEquals(scope, top) && !scope.IsVisualAncestorOf(focused) && focused is not ComboBoxItem)))
focused = null;
switch (code)
{
case GamepadInputCode.ButtonB:
if (focused is ComboBoxItem || focused is ComboBox { IsDropDownOpen: true })
SendKey(focused, Key.Escape);
else if (DialogLayer() is not null)
SendKey(focused ?? top, Key.Escape);
else
shell?.HandleBack();
if (shell is { HasPage: false })
SetHints(false);
return true;
case GamepadInputCode.ButtonA:
if (focused is null)
MoveFocus(top, null, code);
else
Activate(focused);
return true;
case GamepadInputCode.ButtonL1:
case GamepadInputCode.ButtonR1:
ScrollPage(top, focused, code == GamepadInputCode.ButtonR1);
return true;
}
Key arrow = code switch
{
GamepadInputCode.DpadUp => Key.Up,
GamepadInputCode.DpadDown => Key.Down,
GamepadInputCode.DpadLeft => Key.Left,
_ => Key.Right,
};
if (focused is ComboBoxItem || focused is ComboBox { IsDropDownOpen: true })
{
SendKey(focused, arrow);
return true;
}
if (focused is Slider && arrow is Key.Left or Key.Right)
{
SendKey(focused!, arrow);
return true;
}
MoveFocus(top, focused, code);
return true;
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] menu navigation failed: {ex.Message}");
return false;
}
}
private static bool _railOn;
private static long _railUntil;
private const int RailIdleMs = 6000;
public static bool RailActive
{
get
{
if (!_railOn)
return false;
if (_ringTarget is null || global::System.Environment.TickCount64 > _railUntil)
{
RailOff();
return false;
}
return true;
}
}
public static void RailOff()
{
if (!_railOn)
return;
_railOn = false;
ShowRing(null);
}
public static void RailKey(GamepadInputCode code)
{
try
{
TopLevel? top = MoVibeSkua.Android.App.MainView is { } view ? TopLevel.GetTopLevel(view) : null;
if (top is null)
return;
Control? cur = _railOn ? _ringTarget : null;
if (cur is not null && (!cur.IsEffectivelyVisible || !cur.IsEffectivelyEnabled))
cur = null;
switch (code)
{
case GamepadInputCode.ButtonB:
RailOff();
return;
case GamepadInputCode.ButtonA:
if (cur is not null)
{
_railUntil = global::System.Environment.TickCount64 + RailIdleMs;
SendKey(cur, Key.Enter);
}
return;
}
_rail = true;
try
{
MoveFocus(top, cur, code);
}
finally
{
_rail = false;
}
_railOn = _ringTarget is not null;
_railUntil = global::System.Environment.TickCount64 + RailIdleMs;
_railTimer ??= new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
_railTimer.Tick -= OnRailTick;
_railTimer.Tick += OnRailTick;
_railTimer.Start();
}
catch (Exception ex)
{
Trace.WriteLine($"[Gamepad] side button navigation failed: {ex.Message}");
}
}
private static bool _rail;
private static Avalonia.Threading.DispatcherTimer? _railTimer;
private static void OnRailTick(object? sender, EventArgs e)
{
if (!RailActive)
_railTimer?.Stop();
}
private static bool IsRailButton(InputElement el)
=> el.Classes.Contains("mobile-rail") || el.Classes.Contains("mobile-icon");
private static Visual? DialogLayer()
=> Named("DialogLayer") is { IsVisible: true } layer ? layer : null;
private static Control? Named(string name)
{
if (MoVibeSkua.Android.App.MainView is not Control view)
return null;
foreach (Visual v in view.GetVisualDescendants())
{
if (v is Control c && c.Name == name)
return c;
}
return null;
}
private static Visual Scope(TopLevel top)
{
if (DialogLayer() is { } dialog)
return dialog;
ViewModels.ShellViewModel? shell = Ioc.Default.GetService<ViewModels.ShellViewModel>();
if (shell is { IsMenuOpen: true } && Named("Split") is SplitView { Pane: Visual pane })
return pane;
if (shell is { HasPage: true } && Named("PageFrame") is { IsVisible: true } page)
return page;
return top;
}
private static Border? _ring;
private static Control? _ringTarget;
private static void ShowRing(Control? target)
{
if (_ringTarget is not null)
_ringTarget.PropertyChanged -= OnRingTargetChanged;
_ringTarget = null;
if (_ring is not null && _ring.Parent is AdornerLayer old)
old.Children.Remove(_ring);
if (target is null || AdornerLayer.GetAdornerLayer(target) is not { } layer)
return;
_ring ??= new Border
{
BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#F7C948")),
BorderThickness = new Thickness(2.5),
CornerRadius = new CornerRadius(9),
Margin = new Thickness(-3),
IsHitTestVisible = false,
HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
};
_ring.Width = target.Bounds.Width + 6;
_ring.Height = target.Bounds.Height + 6;
_ringTarget = target;
target.PropertyChanged += OnRingTargetChanged;
AdornerLayer.SetIsClipEnabled(_ring, false);
AdornerLayer.SetAdornedElement(_ring, target);
layer.Children.Add(_ring);
}
private static void OnRingTargetChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
{
if (_ring is null || sender is not Control c)
return;
if (e.Property == Visual.BoundsProperty)
{
_ring.Width = c.Bounds.Width + 6;
_ring.Height = c.Bounds.Height + 6;
}
else if (e.Property == InputElement.IsFocusedProperty && !c.IsFocused)
{
ShowRing(null);
}
}
private static void SendKey(InputElement target, Key key)
{
target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, Source = target });
target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = key, Source = target });
}
private static void Activate(InputElement focused)
{
switch (focused)
{
case ComboBox combo:
combo.IsDropDownOpen = !combo.IsDropDownOpen;
break;
case TextBox:
break;
default:
SendKey(focused, Key.Enter);
break;
}
}
private static void ScrollPage(TopLevel top, InputElement? focused, bool down)
{
ScrollViewer? target = null;
if (focused is not null)
{
foreach (Visual v in focused.GetVisualAncestors())
{
if (v is ScrollViewer sv && sv.Extent.Height > sv.Viewport.Height + 1)
{
target = sv;
break;
}
}
}
if (target is null)
{
double best = 0;
foreach (Visual v in Scope(top).GetVisualDescendants())
{
if (v is ScrollViewer sv && sv.IsEffectivelyVisible && sv.Extent.Height > sv.Viewport.Height + 1)
{
double area = sv.Bounds.Width * sv.Bounds.Height;
if (area > best)
{
best = area;
target = sv;
}
}
}
}
if (target is null)
return;
double step = target.Viewport.Height * 0.8 * (down ? 1 : -1);
double max = Math.Max(0, target.Extent.Height - target.Viewport.Height);
target.Offset = new Vector(target.Offset.X, Math.Clamp(target.Offset.Y + step, 0, max));
}
private static void MoveFocus(TopLevel top, InputElement? focused, GamepadInputCode code)
{
Visual scope = _rail ? top : Scope(top);
Rect area = scope is Control sc && sc.TranslatePoint(default, top) is { } so
? new Rect(so, sc.Bounds.Size)
: new Rect(top.ClientSize);
List<(InputElement el, Rect box)> all = new();
foreach (Visual v in scope.GetVisualDescendants())
{
if (v is not InputElement { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true } el)
continue;
if (el.Bounds.Width < 4 || el.Bounds.Height < 4)
continue;
if (_rail && !IsRailButton(el))
continue;
if (el.TranslatePoint(default, top) is not { } origin)
continue;
Rect box = new Rect(origin, el.Bounds.Size);
if (box.Right < area.Left + 2 || box.Left > area.Right - 2)
continue;
all.Add((el, box));
}
if (all.Count == 0)
return;
InputElement? next = null;
if (focused is null || focused.TranslatePoint(default, top) is not { } from)
{
double bestKey = double.MaxValue;
foreach ((InputElement el, Rect box) in all)
{
bool chrome = !_rail && IsRailButton(el);
double side = !_rail ? box.X : code == GamepadInputCode.DpadLeft ? box.X * 100 : (area.Right - box.Right) * 100;
double key = box.Y * 4 + side + (chrome ? 1e7 : 0);
if (key < bestKey)
{
bestKey = key;
next = el;
}
}
}
else
{
Rect cur = new Rect(from, focused.Bounds.Size);
bool horizontal = code is GamepadInputCode.DpadLeft or GamepadInputCode.DpadRight;
int sign = code is GamepadInputCode.DpadRight or GamepadInputCode.DpadDown ? 1 : -1;
double best = double.MaxValue;
foreach ((InputElement el, Rect box) in all)
{
if (ReferenceEquals(el, focused))
continue;
double primary = horizontal
? (box.Center.X - cur.Center.X) * sign
: (box.Center.Y - cur.Center.Y) * sign;
if (primary < 2)
continue;
double ortho = horizontal
? Math.Max(0, Math.Max(box.Top - cur.Bottom, cur.Top - box.Bottom))
: Math.Max(0, Math.Max(box.Left - cur.Right, cur.Left - box.Right));
double score = primary + ortho * 3;
if (score < best)
{
best = score;
next = el;
}
}
}
if (next is null)
return;
next.Focus(NavigationMethod.Directional);
(next as Control)?.BringIntoView();
ShowRing(next as Control);
}
}
