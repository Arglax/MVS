using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Skua.Shared.Avalonia.Services;
namespace ButlerV5;
public sealed class RosterWindow : UserControl
{
private readonly ButlerV5Plugin _plugin;
private readonly DispatcherTimer _timer;
private readonly StackPanel _rows;
private readonly TextBlock _meText;
private readonly TextBlock _stateText;
private readonly Button _stopButton;
private readonly Button _releaseAllButton;
private readonly Button _summonAllButton;
private readonly TextBlock _footerText;
private readonly TextBox _targetPlayerText;
private readonly WrapPanel _targetHistory;
private readonly TextBlock _targetHistoryLabel;
private readonly Flyout? _targetFlyout;
private readonly Border? _inlineTargetBar;
private readonly Button _sendToPlayerButton;
private string _lastSnapshot = "";
private int _refreshing;
private long _lastSyncRefreshTick;
private bool _closed;
public RosterWindow(ButlerV5Plugin plugin)
{
_plugin = plugin;
AvaloniaUi.PrepareView(this);
bool useInlineTargetBar = PluginWindow.PageHost != null;
Grid root = new()
{
Margin = new Thickness(14),
RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"),
};
Grid header = new()
{
Margin = new Thickness(2, 0, 2, 12),
ColumnDefinitions = new ColumnDefinitions("*,Auto"),
};
StackPanel headerLeft = new();
_meText = AvaloniaUi.TextBlock(16);
_meText.FontWeight = FontWeight.SemiBold;
_stateText = AvaloniaUi.TextBlock(12, AvaloniaUi.SubText);
_stateText.Margin = new Thickness(0, 2, 0, 0);
headerLeft.Children.Add(_meText);
headerLeft.Children.Add(_stateText);
header.Children.Add(headerLeft);
StackPanel headerButtons = new()
{
Orientation = Orientation.Horizontal,
Spacing = 6,
VerticalAlignment = VerticalAlignment.Center,
Margin = new Thickness(8, 0, 0, 0),
};
_stopButton = AvaloniaUi.Button("Stop following", () =>
{
RunPluginAction(() => _plugin.StopFollow());
}, AvaloniaUi.Red);
headerButtons.Children.Add(_stopButton);
_releaseAllButton = AvaloniaUi.Button("Release all", () =>
{
RunPluginAction(() => _plugin.ReleaseFollowers());
}, AvaloniaUi.OrangeButton);
AvaloniaUi.SetToolTip(_releaseAllButton, "Clear this account's followers list; released butlers park at their configured location.");
headerButtons.Children.Add(_releaseAllButton);
Grid.SetColumn(headerButtons, 1);
header.Children.Add(headerButtons);
root.Children.Add(header);
StackPanel targetPanel = new();
if (!useInlineTargetBar)
targetPanel.Width = 340;
TextBlock targetCaption = AvaloniaUi.TextBlock(12, AvaloniaUi.SubText);
targetCaption.Text = "/goto a player with this account and every available butler.";
targetCaption.TextWrapping = TextWrapping.Wrap;
targetCaption.Margin = new Thickness(0, 0, 0, 8);
targetPanel.Children.Add(targetCaption);
Grid targetRow = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
_targetPlayerText = new TextBox
{
Watermark = "Player name (not one of your butlers)",
VerticalContentAlignment = VerticalAlignment.Center,
MinHeight = 32,
Margin = new Thickness(0, 0, 6, 0),
};
_targetPlayerText.TextChanged += (_, _) =>
{
if (!_settingTargetChip)
_selectedRawTarget = null;
};
_targetPlayerText.KeyDown += (_, e) =>
{
if (e.Key != Key.Enter)
return;
e.Handled = true;
SendAllToPlayer();
};
targetRow.Children.Add(_targetPlayerText);
Button sendAllToPlayer = AvaloniaUi.Button("Send", SendAllToPlayer, AvaloniaUi.Accent);
Grid.SetColumn(sendAllToPlayer, 1);
targetRow.Children.Add(sendAllToPlayer);
targetPanel.Children.Add(targetRow);
_targetHistoryLabel = AvaloniaUi.TextBlock(11, AvaloniaUi.SubText);
_targetHistoryLabel.Text = "Recent";
_targetHistoryLabel.Margin = new Thickness(0, 10, 0, 4);
targetPanel.Children.Add(_targetHistoryLabel);
_targetHistory = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
targetPanel.Children.Add(_targetHistory);
if (useInlineTargetBar)
{
_inlineTargetBar = new Border
{
Child = targetPanel,
Background = AvaloniaUi.PanelRaised,
BorderBrush = AvaloniaUi.Divider,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(7),
Padding = new Thickness(10, 8),
Margin = new Thickness(0, 8, 0, 0),
IsVisible = false,
};
Grid.SetRow(_inlineTargetBar, 2);
root.Children.Add(_inlineTargetBar);
}
else
{
_targetFlyout = new Flyout { Content = targetPanel, Placement = PlacementMode.TopEdgeAlignedRight };
_targetFlyout.Opened += (_, _) =>
{
UpdateTargetHistory();
_targetPlayerText.Focus();
};
}
_rows = new StackPanel();
ScrollViewer scroll = new()
{
Content = _rows,
VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
};
Border listPanel = new()
{
Child = scroll,
Background = AvaloniaUi.PanelRaised,
BorderBrush = AvaloniaUi.Divider,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(7),
Padding = new Thickness(6, 4),
};
Grid.SetRow(listPanel, 1);
root.Children.Add(listPanel);
FooterBar footer = new();
_footerText = AvaloniaUi.TextBlock(11, AvaloniaUi.SubText);
_footerText.TextWrapping = TextWrapping.Wrap;
_footerText.Background = Brushes.Transparent;
footer.Children.Add(_footerText);
WrapPanel footerActions = new()
{
Orientation = Orientation.Horizontal,
ItemsAlignment = WrapPanelItemsAlignment.End,
ItemSpacing = 6,
LineSpacing = 6,
};
_sendToPlayerButton = AvaloniaUi.Button("Send to player", () =>
{
if (_inlineTargetBar == null)
return;
_inlineTargetBar.IsVisible = !_inlineTargetBar.IsVisible;
if (_inlineTargetBar.IsVisible)
{
UpdateTargetHistory();
_targetPlayerText.Focus();
}
});
if (_targetFlyout != null)
_sendToPlayerButton.Flyout = _targetFlyout;
footerActions.Children.Add(_sendToPlayerButton);
_summonAllButton = AvaloniaUi.Button("Summon all", () =>
{
RunPluginAction(() => _plugin.SummonAll());
});
footerActions.Children.Add(_summonAllButton);
Button settings = AvaloniaUi.Button("Settings", _plugin.OpenSettings);
AvaloniaUi.SetToolTip(settings, "Open Butler's settings and debug log.");
footerActions.Children.Add(settings);
footer.Children.Add(footerActions);
footer.Margin = new Thickness(2, 12, 2, 2);
Grid.SetRow(footer, 3);
root.Children.Add(footer);
Content = root;
_plugin.SyncFilesChanged += OnSyncFilesChanged;
_timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
_timer.Tick += (_, _) => { if (IsVisible) Refresh(); };
AttachedToVisualTree += (_, _) => { if (!_closed) { _timer.Start(); Refresh(force: true); } };
DetachedFromVisualTree += (_, _) => _timer.Stop();
_timer.Start();
Refresh(force: true);
}
private string? _selectedRawTarget;
private bool _settingTargetChip;
private int _pendingForceRefresh;
private void RunPluginAction(Action action)
{
_ = System.Threading.Tasks.Task.Run(() =>
{
try { action(); } catch { }
try { Dispatcher.UIThread.Post(() => { if (!_closed) Refresh(force: true); }); } catch { }
});
}
private void SendAllToPlayer()
{
string target = (_selectedRawTarget ?? Skua.Core.Scripts.ScriptOption.Unmask(_targetPlayerText.Text))?.Trim() ?? "";
_selectedRawTarget = null;
if (target.Length > 0)
{
_targetFlyout?.Hide();
if (_inlineTargetBar != null)
_inlineTargetBar.IsVisible = false;
}
RunPluginAction(() => _plugin.SendAllToPlayer(target));
}
private void UpdateTargetHistory()
{
_targetHistory.Children.Clear();
foreach (string name in _plugin.RecentPlayerTargets.Take(8))
{
string masked = Skua.Core.Scripts.ScriptOption.Mask(name);
Button chip = new()
{
Content = masked,
FontSize = 11,
Padding = new Thickness(8, 2),
MinHeight = 24,
};
chip.Classes.Add("skua-button");
AvaloniaUi.SetToolTip(chip, $"Use {name}.");
chip.Click += (_, _) =>
{
_selectedRawTarget = name;
_settingTargetChip = true;
try
{
_targetPlayerText.Text = masked;
_targetPlayerText.CaretIndex = masked.Length;
}
finally
{
_settingTargetChip = false;
}
_targetPlayerText.Focus();
};
_targetHistory.Children.Add(chip);
}
_targetHistoryLabel.IsVisible = _targetHistory.Children.Count > 0;
}
public void OnClosed()
{
_closed = true;
_timer.Stop();
_plugin.SyncFilesChanged -= OnSyncFilesChanged;
}
private void OnSyncFilesChanged()
{
long now = Environment.TickCount64;
if (now - Interlocked.Read(ref _lastSyncRefreshTick) < 500)
return;
Interlocked.Exchange(ref _lastSyncRefreshTick, now);
try { Dispatcher.UIThread.Post(() => { if (!_closed && IsVisible) Refresh(); }); }
catch { }
}
public void RefreshRoster() => Refresh(force: true);
private void Refresh(bool force = false)
{
if (_closed)
return;
if (Interlocked.CompareExchange(ref _refreshing, 1, 0) != 0)
{
if (force)
Interlocked.Exchange(ref _pendingForceRefresh, 1);
return;
}
_ = System.Threading.Tasks.Task.Run(() =>
{
string? me;
IReadOnlyList<string> followers;
List<SyncData> online;
try
{
me = _plugin.OwnUsername;
followers = _plugin.CurrentFollowers;
online = Roster.GetOnline(me);
}
catch
{
Interlocked.Exchange(ref _refreshing, 0);
if (Interlocked.Exchange(ref _pendingForceRefresh, 0) == 1 && !_closed)
try { Dispatcher.UIThread.Post(() => Refresh(force: true)); } catch { }
return;
}
try
{
Dispatcher.UIThread.Post(() =>
{
try
{
if (!_closed)
ApplyRoster(me, followers, online, force);
}
finally
{
Interlocked.Exchange(ref _refreshing, 0);
if (Interlocked.Exchange(ref _pendingForceRefresh, 0) == 1 && !_closed)
Refresh(force: true);
}
});
}
catch
{
Interlocked.Exchange(ref _refreshing, 0);
}
});
}
private void ApplyRoster(string? ownUsername, IReadOnlyList<string> currentFollowers, List<SyncData> online, bool force = false)
{
HashSet<string> myFollowers = new(currentFollowers, StringComparer.OrdinalIgnoreCase);
string? followingWho = _plugin.FollowingWho;
bool pluginOff = !_plugin.PluginEnabled;
_meText.Text = Skua.Core.Scripts.ScriptOption.Mask(ownUsername ?? "(not logged in)");
_stateText.Text = Skua.Core.Scripts.ScriptOption.Mask(followingWho != null
? $"Following {followingWho} ({(_plugin.FollowingHow == FollowSource.Ordered ? "summoned" : "manual")})"
: "Not following anyone");
_stateText.Foreground = followingWho != null ? AvaloniaUi.Green : AvaloniaUi.SubText;
_stopButton.IsVisible = followingWho != null;
_stopButton.IsEnabled = !pluginOff;
_releaseAllButton.IsVisible = myFollowers.Count > 0;
_releaseAllButton.IsEnabled = !pluginOff;
_summonAllButton.IsEnabled = !pluginOff && followingWho == null;
_sendToPlayerButton.IsEnabled = !pluginOff;
AvaloniaUi.SetToolTip(_sendToPlayerButton, pluginOff
? "Butler is disabled. Turn it on in Settings first."
: "Send this account and every available butler to another player.");
AvaloniaUi.SetToolTip(_summonAllButton, pluginOff
? "Butler is disabled. Turn it on in Settings first."
: followingWho == null
? "Order every available Butler account on this server to follow this one."
: $"You're following {followingWho}; stop before summoning anyone.");
int refreshSeconds = Math.Clamp(_plugin.RosterRefreshSeconds, 1, 30);
TimeSpan interval = TimeSpan.FromSeconds(refreshSeconds);
if (_timer.Interval != interval)
_timer.Interval = interval;
_footerText.Text = pluginOff
? "Butler is DISABLED - turn it on in Settings"
: $"{online.Count} other plugin account{(online.Count == 1 ? "" : "s")} online";
AvaloniaUi.SetToolTip(_footerText, pluginOff
? "Open Settings and turn on 'Enable Butler'."
: $"The list updates as soon as an account changes, and checks again every {refreshSeconds}s.");
string myServer = _plugin.MyServerName;
string snapshot = string.Join(";", online.Select(d =>
$"{d.Username}|{d.MapWithRoom}|{(d.Attacking ? 1 : 0)}|{(myFollowers.Contains(d.Username) ? 1 : 0)}" +
$"|{d.Following}|{(d.ScriptOn ? 1 : 0)}|{d.ScriptName}|{(d.Parking ? 1 : 0)}|{d.Followers.Count}|{d.Server}|{d.ClassName}")) +
$"@{ownUsername}@{followingWho}@{myServer}@{pluginOff}";
if (!force && snapshot == _lastSnapshot)
return;
_lastSnapshot = snapshot;
_rows.Children.Clear();
if (online.Count == 0)
{
TextBlock empty = AvaloniaUi.TextBlock(12, AvaloniaUi.SubText);
empty.Text = "No other Butler accounts online.\nAccounts appear after they log in with the plugin installed.";
empty.TextAlignment = TextAlignment.Center;
empty.TextWrapping = TextWrapping.Wrap;
empty.Margin = new Thickness(0, 40, 0, 0);
_rows.Children.Add(empty);
return;
}
bool firstRow = true;
foreach (SyncData account in online)
{
if (!firstRow)
_rows.Children.Add(MakeSeparator());
firstRow = false;
_rows.Children.Add(BuildRow(account, myFollowers.Contains(account.Username),
account.Username.Equals(followingWho, StringComparison.OrdinalIgnoreCase)));
}
}
private static Border MakeSeparator() => new()
{
Height = 1,
Margin = new Thickness(4, 0),
Background = AvaloniaUi.Divider,
};
private Border BuildRow(SyncData account, bool summonedByMe, bool amFollowing)
{
bool iAmButler = _plugin.FollowingWho != null;
bool pluginOff = !_plugin.PluginEnabled;
bool followingMe = !string.IsNullOrEmpty(account.Following) &&
account.Following.Equals(_plugin.OwnUsername ?? "", StringComparison.OrdinalIgnoreCase);
bool followingOther = !string.IsNullOrEmpty(account.Following) && !followingMe;
string myServer = _plugin.MyServerName;
bool differentServer = !GameServer.Same(account.Server, myServer, account.Username);
Grid grid = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
StackPanel info = new() { VerticalAlignment = VerticalAlignment.Center };
WrapPanel nameLine = new() { Orientation = Orientation.Horizontal };
TextBlock name = AvaloniaUi.TextBlock(14);
name.Text = Skua.Core.Scripts.ScriptOption.Mask(account.Username);
name.FontWeight = FontWeight.SemiBold;
nameLine.Children.Add(name);
if (account.Attacking)
nameLine.Children.Add(MakeChip("fighting", AvaloniaUi.Orange));
if (followingMe)
nameLine.Children.Add(MakeChip("following me", AvaloniaUi.Green));
else if (followingOther)
nameLine.Children.Add(MakeChip(Skua.Core.Scripts.ScriptOption.Mask($"following {account.Following}"), AvaloniaUi.Accent));
else if (summonedByMe)
nameLine.Children.Add(MakeChip("summoned", AvaloniaUi.SubText));
if (account.ScriptOn)
nameLine.Children.Add(MakeChip($"busy: {(string.IsNullOrEmpty(account.ScriptName) ? "script" : account.ScriptName)}", AvaloniaUi.Orange));
if (account.Parking)
nameLine.Children.Add(MakeChip("parking", AvaloniaUi.SubText));
if (differentServer)
nameLine.Children.Add(MakeChip("different server", AvaloniaUi.Red));
info.Children.Add(nameLine);
TextBlock location = AvaloniaUi.TextBlock(11, AvaloniaUi.SubText);
location.Text = string.Join("   ·   ", new[] { account.MapWithRoom, account.Server, account.ClassName }
.Where(value => !string.IsNullOrEmpty(value)));
location.TextTrimming = TextTrimming.CharacterEllipsis;
ToolTip.SetTip(location, location.Text);
location.Margin = new Thickness(0, 2, 0, 0);
info.Children.Add(location);
grid.Children.Add(info);
Button follow = amFollowing
? AvaloniaUi.Button("Stop", () => RunPluginAction(() => _plugin.StopFollow()), AvaloniaUi.Red)
: AvaloniaUi.Button("Follow", () =>
{
if (_plugin.IsScriptRunning)
{
_plugin.ShowMessage($"A script is running on this account ({_plugin.RunningScriptName}).\nStop it before following someone.");
return;
}
RunPluginAction(() => _plugin.StartFollow(account.Username, FollowSource.Manual));
});
follow.Margin = new Thickness(8, 0, 0, 0);
follow.VerticalAlignment = VerticalAlignment.Center;
string? followBlock = null;
if (pluginOff)
followBlock = "Butler is disabled.";
else if (!amFollowing)
followBlock = iAmButler ? $"You're following {_plugin.FollowingWho}; stop first."
: summonedByMe ? $"Release {account.Username} before following them."
: followingMe ? $"{account.Username} is following you."
: followingOther ? $"{account.Username} is following {account.Following}."
: differentServer ? $"{account.Username} is on {account.Server}; cross-server following is unavailable."
: null;
if (followBlock != null)
{
follow.IsEnabled = false;
AvaloniaUi.SetToolTip(follow, followBlock);
}
else
{
AvaloniaUi.SetToolTip(follow, amFollowing ? "Stop following this account." : $"Follow {account.Username}.");
}
Grid.SetColumn(follow, 1);
grid.Children.Add(follow);
Button summon = summonedByMe
? AvaloniaUi.Button("Release", () => RunPluginAction(() => _plugin.ToggleFollower(account.Username)), AvaloniaUi.OrangeButton)
: AvaloniaUi.Button("Summon", () => RunPluginAction(() => _plugin.ToggleFollower(account.Username)), AvaloniaUi.Green);
summon.Margin = new Thickness(6, 0, 0, 0);
summon.VerticalAlignment = VerticalAlignment.Center;
string? summonBlock = null;
if (!summonedByMe)
summonBlock = pluginOff ? "Butler is disabled."
: iAmButler ? $"You're following {_plugin.FollowingWho}; stop before summoning anyone."
: amFollowing ? $"You're following {account.Username}; stop first."
: followingMe ? $"{account.Username} is already following you manually."
: followingOther ? $"{account.Username} is already following {account.Following}."
: differentServer ? $"{account.Username} is on {account.Server}; cross-server summoning is unavailable."
: account.ScriptOn ? $"{account.Username} is running a script."
: account.Followers.Count > 0 ? $"{account.Username} has summoned butlers of their own."
: account.Parking ? $"{account.Username} is parking; wait until it settles."
: null;
if (summonBlock != null)
{
summon.IsEnabled = false;
AvaloniaUi.SetToolTip(summon, summonBlock);
}
else
{
AvaloniaUi.SetToolTip(summon, summonedByMe
? $"Release {account.Username}."
: $"Order {account.Username} to follow me.");
}
Grid.SetColumn(summon, 2);
grid.Children.Add(summon);
return new Border { Padding = new Thickness(8, 9), Child = grid };
}
private static Border MakeChip(string text, IBrush color) => new()
{
BorderBrush = color,
BorderThickness = new Thickness(1),
CornerRadius = new CornerRadius(8),
Padding = new Thickness(7, 1),
Margin = new Thickness(8, 0, 0, 0),
VerticalAlignment = VerticalAlignment.Center,
Child = new TextBlock { Text = text, FontSize = 10, Foreground = color },
};
}
