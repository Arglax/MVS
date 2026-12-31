using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Android.Content;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using CommunityToolkit.Mvvm.DependencyInjection;
using Material.Icons;
using Material.Icons.Avalonia;
using MoVibeSkua.Android.ViewModels;
using Skua.Core.Interfaces;
namespace MoVibeSkua.Android.Views;
internal static class HelpLook
{
public static readonly IBrush Gold = new SolidColorBrush(Color.Parse("#F7C948"));
public static readonly IBrush GoldLine = new SolidColorBrush(Color.Parse("#C9A227"));
public static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#A9A290"));
public static readonly IBrush Text = new SolidColorBrush(Color.Parse("#E8E2D4"));
public static readonly IBrush Box = new SolidColorBrush(Color.Parse("#1E1A14"));
public static readonly IBrush BoxLine = new SolidColorBrush(Color.Parse("#3A3326"));
public static readonly IBrush Card = new SolidColorBrush(Color.Parse("#14110D"));
public static readonly IBrush Raised = new SolidColorBrush(Color.Parse("#2A1D10"));
public static readonly IBrush Trim = new SolidColorBrush(Color.Parse("#8C6A2B"));
public static readonly IBrush Maroon = new SolidColorBrush(Color.Parse("#6B1D1A"));
public static readonly IBrush BadgeText = new SolidColorBrush(Color.Parse("#2A1A05"));
public static readonly IBrush Green = new LinearGradientBrush
{
StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
GradientStops = { new GradientStop(Color.Parse("#4E9E36"), 0), new GradientStop(Color.Parse("#1F5C17"), 1) },
};
public static TextBlock Marked(string markup, double size, IBrush foreground)
{
TextBlock block = new() { FontSize = size, Foreground = foreground, TextWrapping = TextWrapping.Wrap, LineHeight = size + 6 };
InlineCollection inlines = new();
string[] parts = markup.Split('*');
for (int i = 0; i < parts.Length; i++)
{
if (parts[i].Length == 0)
continue;
inlines.Add(i % 2 == 1
? new Run(parts[i]) { Foreground = Gold, FontWeight = FontWeight.SemiBold }
: new Run(parts[i]));
}
block.Inlines = inlines;
return block;
}
public static Button Choice(string text, IBrush background, IBrush foreground)
{
Button button = new()
{
Content = new TextBlock { Text = text, FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = foreground, TextAlignment = TextAlignment.Center },
Background = background,
BorderBrush = GoldLine,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(10),
Padding = new Thickness(12, 10),
MinHeight = 44,
HorizontalAlignment = HorizontalAlignment.Stretch,
HorizontalContentAlignment = HorizontalAlignment.Center,
};
return button;
}
public static Border Window(string? kicker, string title, Control body, Action close, params Button[] buttons)
{
Grid header = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(18, 12, 6, 6) };
StackPanel titles = new() { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
if (!string.IsNullOrWhiteSpace(kicker))
titles.Children.Add(new TextBlock { Text = kicker, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Gold, LetterSpacing = 0.6 });
titles.Children.Add(new TextBlock { Text = title, FontSize = kicker is null ? 19 : 24, FontWeight = FontWeight.Bold, Foreground = kicker is null ? Gold : Text, TextWrapping = TextWrapping.Wrap });
header.Children.Add(titles);
Button x = new() { Content = new MaterialIcon { Kind = MaterialIconKind.Close, Width = 22, Height = 22, Foreground = Muted } };
x.Classes.Add("mobile-icon");
x.VerticalAlignment = VerticalAlignment.Top;
x.Click += (_, _) => close();
Grid.SetColumn(x, 1);
header.Children.Add(x);
ScrollViewer scroller = new()
{
Content = body,
HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
Padding = new Thickness(18, 0, 18, 4),
};
Grid row = new() { ColumnSpacing = 8, Margin = new Thickness(18, 10, 18, 14) };
for (int i = 0; i < buttons.Length; i++)
{
row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
Grid.SetColumn(buttons[i], i);
row.Children.Add(buttons[i]);
}
Grid layout = new() { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
Grid.SetRow(scroller, 1);
Grid.SetRow(row, 2);
layout.Children.Add(header);
layout.Children.Add(scroller);
layout.Children.Add(row);
Border card = new() { Child = layout, Background = Card, BorderBrush = GoldLine, BorderThickness = new Thickness(1) };
card.Classes.Add("mobile-dialog");
return card;
}
}
public static class HelpWindow
{
public static void Show(HelpEntry entry, Action openGuide)
{
try
{
Platform.Modal.Show(close => Build(entry, () => close(string.Empty), openGuide));
}
catch (Exception ex)
{
Trace.WriteLine($"[Help] {entry.Title}: {ex}");
}
}
private static Control Build(HelpEntry entry, Action close, Action openGuide)
{
StackPanel body = new() { Spacing = 10 };
body.Children.Add(HelpLook.Marked(entry.Intro, 14, HelpLook.Text));
StackPanel steps = new() { Spacing = 8, Margin = new Thickness(0, 4, 0, 0) };
for (int i = 0; i < entry.Steps.Count; i++)
steps.Children.Add(Step(i + 1, entry.Steps[i]));
body.Children.Add(steps);
if (entry.Notes.Count > 0)
body.Children.Add(GoodToKnow(entry.Notes));
Button guide = HelpLook.Choice("Open full guide", Brushes.Transparent, HelpLook.Gold);
guide.Click += (_, _) =>
{
close();
try
{
openGuide();
}
catch (Exception ex)
{
Trace.WriteLine($"[Help] guide: {ex.Message}");
}
};
Button gotIt = HelpLook.Choice("Got it", HelpLook.Maroon, Brushes.White);
gotIt.Click += (_, _) => close();
return HelpLook.Window(null, "How to use: " + entry.Title, body, close, guide, gotIt);
}
private static Control Step(int number, string text)
{
Grid row = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10 };
Border badge = new()
{
Width = 26,
Height = 26,
CornerRadius = new CornerRadius(13),
Background = HelpLook.Gold,
BorderBrush = HelpLook.Trim,
BorderThickness = new Thickness(1),
VerticalAlignment = VerticalAlignment.Top,
Child = new TextBlock
{
Text = number.ToString(),
FontSize = 13,
FontWeight = FontWeight.Bold,
Foreground = HelpLook.BadgeText,
HorizontalAlignment = HorizontalAlignment.Center,
VerticalAlignment = VerticalAlignment.Center,
},
};
TextBlock line = HelpLook.Marked(text, 14, HelpLook.Text);
line.VerticalAlignment = VerticalAlignment.Center;
line.Margin = new Thickness(0, 2, 0, 0);
Grid.SetColumn(line, 1);
row.Children.Add(badge);
row.Children.Add(line);
return row;
}
private static Control GoodToKnow(IReadOnlyList<string> notes)
{
StackPanel stack = new() { Spacing = 5 };
StackPanel head = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
head.Children.Add(new MaterialIcon { Kind = MaterialIconKind.LightbulbOnOutline, Width = 16, Height = 16, Foreground = HelpLook.Gold, VerticalAlignment = VerticalAlignment.Center });
head.Children.Add(new TextBlock { Text = "Good to know", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = HelpLook.Gold, VerticalAlignment = VerticalAlignment.Center });
stack.Children.Add(head);
foreach (string note in notes)
{
Grid row = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 6 };
row.Children.Add(new TextBlock { Text = "•", FontSize = 13, Foreground = HelpLook.Gold });
TextBlock line = HelpLook.Marked(note, 13, HelpLook.Muted);
Grid.SetColumn(line, 1);
row.Children.Add(line);
stack.Children.Add(row);
}
return new Border
{
Background = HelpLook.Box,
BorderBrush = HelpLook.BoxLine,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(8),
Padding = new Thickness(12, 9),
Margin = new Thickness(0, 4, 0, 0),
Child = stack,
};
}
}
public static class WhatsNewWindow
{
public const string ReleasesUrl = "https://github.com/Arglax/MVS/releases";
private const string PrefsName = "movibeskua.shell";
private const string ShownKey = "whatsNewShown";
public static void ShowOnceWhenReady()
{
if (!Platform.Army.IsFirst)
return;
_ = Task.Run(async () =>
{
try
{
string version = WhatsNewContent.Normalize(CurrentVersion());
ISharedPreferences? prefs = global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private);
string? shown = prefs?.GetString(ShownKey, null);
if (string.Equals(shown, version, StringComparison.OrdinalIgnoreCase))
return;
if (WhatsNewContent.For(version) is null)
{
prefs?.Edit()?.PutString(ShownKey, version)?.Apply();
return;
}
for (int i = 0; i < 120 && (MobileShellView.Instance is null || Diagnostics.CrashPrompt.IsShowing); i++)
await Task.Delay(1000);
if (MobileShellView.Instance is null)
return;
Diagnostics.RunNotifier.ShowWhenOnScreen(() =>
{
try
{
if (Show(version))
prefs?.Edit()?.PutString(ShownKey, version)?.Apply();
}
catch (Exception ex)
{
Trace.WriteLine($"[WhatsNew] not shown: {ex}");
}
});
}
catch (Exception ex)
{
Trace.WriteLine($"[WhatsNew] check failed: {ex}");
}
});
}
public static void ShowNow()
{
try
{
if (!Show(WhatsNewContent.Normalize(CurrentVersion())))
Trace.WriteLine("[WhatsNew] no cards for this version");
}
catch (Exception ex)
{
Trace.WriteLine($"[WhatsNew] menu: {ex}");
}
}
private static bool Show(string version)
{
if (WhatsNewContent.For(version) is not { } cards)
return false;
Platform.Modal.Show(close => Build(version, cards, () => close(string.Empty)));
Trace.WriteLine($"[WhatsNew] shown for {version}");
return true;
}
private static string CurrentVersion()
{
Context context = global::Android.App.Application.Context;
return context.PackageManager?.GetPackageInfo(context.PackageName!, 0)?.VersionName ?? "0";
}
private static Control Build(string version, IReadOnlyList<WhatsNewCard> cards, Action close)
{
StackPanel body = new() { Spacing = 8 };
foreach (WhatsNewCard card in cards)
body.Children.Add(Card(card, close));
Button all = HelpLook.Choice("See all changes", Brushes.Transparent, HelpLook.Gold);
all.Click += (_, _) =>
{
try
{
Ioc.Default.GetService<IProcessService>()?.OpenLink(ReleasesUrl);
}
catch (Exception ex)
{
Trace.WriteLine($"[WhatsNew] releases link: {ex.Message}");
}
};
Button play = HelpLook.Choice("Start playing", HelpLook.Green, Brushes.White);
play.Click += (_, _) => close();
return HelpLook.Window("MVS " + version, "What's new", body, close, all, play);
}
private static Control Card(WhatsNewCard card, Action close)
{
Grid grid = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 12 };
Border icon = new()
{
Width = 40,
Height = 40,
CornerRadius = new CornerRadius(10),
Background = HelpLook.Box,
BorderBrush = HelpLook.Trim,
BorderThickness = new Thickness(1),
VerticalAlignment = VerticalAlignment.Top,
Child = new MaterialIcon { Kind = card.Icon, Width = 22, Height = 22, Foreground = HelpLook.Gold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
};
grid.Children.Add(icon);
StackPanel text = new() { Spacing = 3 };
text.Children.Add(new TextBlock { Text = card.Title, FontSize = 15, FontWeight = FontWeight.Bold, Foreground = HelpLook.Text, TextWrapping = TextWrapping.Wrap });
text.Children.Add(new TextBlock { Text = card.Text, FontSize = 13, LineHeight = 19, Foreground = HelpLook.Muted, TextWrapping = TextWrapping.Wrap });
if (card.HasAction)
{
StackPanel line = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
line.Children.Add(new TextBlock { Text = card.ActionText, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = HelpLook.Gold, VerticalAlignment = VerticalAlignment.Center });
line.Children.Add(new MaterialIcon { Kind = MaterialIconKind.ChevronRight, Width = 16, Height = 16, Foreground = HelpLook.Gold, VerticalAlignment = VerticalAlignment.Center });
Button action = new()
{
Content = line,
Background = Brushes.Transparent,
BorderThickness = new Thickness(0),
Padding = new Thickness(0, 6, 8, 2),
MinHeight = 32,
HorizontalAlignment = HorizontalAlignment.Left,
};
string target = card.Target!;
action.Click += (_, _) =>
{
if (!target.StartsWith("help:", StringComparison.OrdinalIgnoreCase))
close();
try
{
Ioc.Default.GetService<ShellViewModel>()?.Navigate(target);
}
catch (Exception ex)
{
Trace.WriteLine($"[WhatsNew] {target}: {ex.Message}");
}
};
text.Children.Add(action);
}
Grid.SetColumn(text, 1);
grid.Children.Add(text);
return new Border
{
Background = HelpLook.Raised,
BorderBrush = HelpLook.Trim,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(9),
Padding = new Thickness(12, 10),
Child = grid,
};
}
}
