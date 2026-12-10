using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
namespace MoVibeSkua.Android.Views;
public static class FriendlyPrompt
{
private static readonly IBrush Gold = new SolidColorBrush(Color.Parse("#E9B949"));
private static readonly IBrush GoldLine = new SolidColorBrush(Color.Parse("#C9A227"));
private static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#A9A290"));
private static readonly IBrush Text = new SolidColorBrush(Color.Parse("#E8E2D4"));
private static readonly IBrush Box = new SolidColorBrush(Color.Parse("#1E1A14"));
private static readonly IBrush BoxLine = new SolidColorBrush(Color.Parse("#3A3326"));
private static readonly IBrush Card = new SolidColorBrush(Color.Parse("#14110D"));
private static readonly IBrush Go = new SolidColorBrush(Color.Parse("#6B1D1A"));
private static readonly IBrush PillText = new SolidColorBrush(Color.Parse("#2A1A05"));
public sealed class Content
{
public string Title { get; init; } = string.Empty;
public string? Subtitle { get; init; }
public bool IsNew { get; init; }
public string? Intro { get; init; }
public IReadOnlyList<string> Bullets { get; init; } = Array.Empty<string>();
public string? QuoteLabel { get; init; }
public string? Quote { get; init; }
public string? Note { get; init; }
public string NoText { get; init; } = "Not now";
public string YesText { get; init; } = "OK";
}
public static bool Ask(Content content) =>
Platform.Modal.Run<bool>(close => Build(content, close), false);
public static Border NewPill() => new()
{
Background = GoldLine,
CornerRadius = new CornerRadius(8),
Padding = new Thickness(8, 1),
VerticalAlignment = VerticalAlignment.Center,
Child = new TextBlock { Text = "NEW", FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = PillText },
};
private static Control Build(Content content, Action<bool> close)
{
bool answered = false;
void Answer(bool yes)
{
if (answered)
return;
answered = true;
close(yes);
}
StackPanel stack = new() { Spacing = 8, Margin = new Thickness(18, 16), MaxWidth = 560 };
if (content.IsNew)
{
Border pill = NewPill();
pill.HorizontalAlignment = HorizontalAlignment.Center;
stack.Children.Add(pill);
}
stack.Children.Add(new TextBlock
{
Text = content.Title,
FontSize = 19,
FontWeight = FontWeight.SemiBold,
Foreground = Gold,
TextAlignment = TextAlignment.Center,
HorizontalAlignment = HorizontalAlignment.Center,
TextWrapping = TextWrapping.Wrap,
});
if (!string.IsNullOrWhiteSpace(content.Subtitle))
{
stack.Children.Add(new TextBlock
{
Text = content.Subtitle,
FontSize = 13,
Foreground = Muted,
TextAlignment = TextAlignment.Center,
HorizontalAlignment = HorizontalAlignment.Center,
TextWrapping = TextWrapping.Wrap,
Margin = new Thickness(0, -4, 0, 4),
});
}
StackPanel body = new() { Spacing = 8 };
if (!string.IsNullOrWhiteSpace(content.Intro))
body.Children.Add(new TextBlock { Text = content.Intro, FontSize = 14, Foreground = Text, TextWrapping = TextWrapping.Wrap });
if (content.Bullets.Count > 0)
{
StackPanel list = new() { Spacing = 3 };
foreach (string bullet in content.Bullets)
list.Children.Add(new TextBlock { Text = "•  " + bullet, FontSize = 14, Foreground = Text, TextWrapping = TextWrapping.Wrap });
body.Children.Add(list);
}
if (!string.IsNullOrWhiteSpace(content.Quote))
{
StackPanel quote = new() { Spacing = 2 };
if (!string.IsNullOrWhiteSpace(content.QuoteLabel))
quote.Children.Add(new TextBlock { Text = content.QuoteLabel, FontSize = 12, Foreground = Muted });
quote.Children.Add(new TextBlock { Text = content.Quote, FontSize = 14, Foreground = Text, TextWrapping = TextWrapping.Wrap });
body.Children.Add(new Border
{
Background = Box,
BorderBrush = BoxLine,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(8),
Padding = new Thickness(10, 8),
Child = quote,
});
}
if (!string.IsNullOrWhiteSpace(content.Note))
{
body.Children.Add(new Border
{
Background = Box,
CornerRadius = new CornerRadius(8),
Padding = new Thickness(10, 8),
Child = new TextBlock { Text = content.Note, FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
});
}
stack.Children.Add(new ScrollViewer { Content = body, MaxHeight = 300 });
Button no = Choice(content.NoText, Brushes.Transparent, Gold);
no.Click += (_, _) => Answer(false);
Button yes = Choice(content.YesText, Go, Brushes.White);
yes.Click += (_, _) => Answer(true);
Grid buttons = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, Margin = new Thickness(0, 6, 0, 0) };
Grid.SetColumn(yes, 1);
buttons.Children.Add(no);
buttons.Children.Add(yes);
stack.Children.Add(buttons);
Border card = new() { Child = stack, Background = Card, BorderBrush = GoldLine, BorderThickness = new Thickness(1) };
card.Classes.Add("mobile-dialog");
return card;
}
private static Button Choice(string text, IBrush background, IBrush foreground) => new()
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
}
