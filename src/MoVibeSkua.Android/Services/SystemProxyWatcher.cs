using System;
using System.Diagnostics;
using Android.Content;
using Android.Net;
using Skua.Flash.Ruffle;
namespace MoVibeSkua.Android.Services;
public sealed class SystemProxyWatcher
{
private static SystemProxyWatcher? _instance;
private readonly RuffleHost _host;
private ConnectivityManager? _cm;
private ProxyNetworkCallback? _networkCallback;
private ProxyChangeReceiver? _receiver;
private SystemProxyWatcher(RuffleHost host)
{
_host = host;
}
public static void Start(Context context, RuffleHost host)
{
if (_instance is not null)
{
_instance.Refresh();
return;
}
SystemProxyWatcher watcher = new(host);
_instance = watcher;
watcher.Register(context.ApplicationContext ?? context);
}
private void Register(Context appContext)
{
try
{
_cm = appContext.GetSystemService(Context.ConnectivityService) as ConnectivityManager;
if (_cm is not null)
{
_networkCallback = new ProxyNetworkCallback(this);
_cm.RegisterDefaultNetworkCallback(_networkCallback);
}
}
catch (Exception ex)
{
Trace.WriteLine($"[ProxyWatcher] RegisterDefaultNetworkCallback failed: {ex.Message}");
}
try
{
_receiver = new ProxyChangeReceiver(this);
IntentFilter filter = new("android.intent.action.PROXY_CHANGE");
if (OperatingSystem.IsAndroidVersionAtLeast(33))
appContext.RegisterReceiver(_receiver, filter, ReceiverFlags.NotExported);
else
appContext.RegisterReceiver(_receiver, filter);
}
catch (Exception ex)
{
Trace.WriteLine($"[ProxyWatcher] RegisterReceiver failed: {ex.Message}");
}
Refresh();
}
public void Refresh(LinkProperties? linkProperties = null)
{
try
{
ProxyInfo? info = linkProperties?.HttpProxy;
if (info is null && _cm is not null)
{
info = _cm.DefaultProxy;
if (info is null && _cm.ActiveNetwork is { } net)
info = _cm.GetLinkProperties(net)?.HttpProxy;
}
if (info is null)
{
_host.UpdateSystemProxy(null);
return;
}
if (info.PacFileUrl is { } pac && !string.IsNullOrEmpty(pac.ToString()) && string.IsNullOrWhiteSpace(info.Host))
{
Trace.WriteLine($"[ProxyWatcher] PAC URL configured ({pac}); direct proxy host unavailable, keeping direct routing");
_host.UpdateSystemProxy(null);
return;
}
string? host = info.Host;
int port = info.Port;
if (string.IsNullOrWhiteSpace(host) || port <= 0)
{
_host.UpdateSystemProxy(null);
return;
}
UriBuilder ub = new("http", host.Trim(), port);
string[]? exclusion = info.GetExclusionList();
string[]? bypass = exclusion is { Length: > 0 } ? ConvertBypassList(exclusion) : null;
_host.UpdateSystemProxy(ub.Uri, bypass);
}
catch (Exception ex)
{
Trace.WriteLine($"[ProxyWatcher] Refresh error: {ex.Message}");
}
}
private static string[] ConvertBypassList(string[] exclusions)
{
string[] list = new string[exclusions.Length];
for (int i = 0; i < exclusions.Length; i++)
{
string entry = exclusions[i].Trim();
if (entry.StartsWith('.'))
entry = "*" + entry;
list[i] = System.Text.RegularExpressions.Regex.Escape(entry).Replace("\\*", ".*");
}
return list;
}
private sealed class ProxyNetworkCallback : ConnectivityManager.NetworkCallback
{
private readonly SystemProxyWatcher _watcher;
public ProxyNetworkCallback(SystemProxyWatcher watcher) => _watcher = watcher;
public override void OnAvailable(Network network) => _watcher.Refresh();
public override void OnLinkPropertiesChanged(Network network, LinkProperties linkProperties) => _watcher.Refresh(linkProperties);
public override void OnLost(Network network) => _watcher.Refresh();
}
private sealed class ProxyChangeReceiver : BroadcastReceiver
{
private readonly SystemProxyWatcher _watcher;
public ProxyChangeReceiver(SystemProxyWatcher watcher) => _watcher = watcher;
public override void OnReceive(Context? context, Intent? intent) => _watcher.Refresh();
}
}
