using Skua.Flash.Ruffle.Http;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Skua.Flash.Ruffle;
public sealed partial class RuffleHost : IDisposable
{
private static readonly string[] _forwardedRequestHeaders =
{
"Accept", "Accept-Language", "Content-Type", "If-None-Match", "If-Modified-Since", "Range", "ccid", "token"
};
private static readonly string[] _forwardedResponseHeaders =
{
"Cache-Control", "ETag", "Last-Modified", "Expires", "Content-Range", "Accept-Ranges"
};
private static readonly (string Host, int Port)[] _fallbackSockets = BuildFallbackSockets();
private readonly RuffleHostOptions _options;
private readonly CancellationTokenSource _cts = new();
private readonly ConcurrentDictionary<string, byte[]> _resourceCache = new();
private readonly CookieContainer _cookies = new();
private readonly object _proxyLock = new();
private readonly List<HttpClient> _retiredClients = new();
private volatile HttpClient _http;
private string? _proxyKey;
private volatile string? _activeProxyHost;
private int _trimRunning;
private long _cacheBytes = -1;
private long _lastTrimTick;
private const int MaxCacheFiles = 1500;
private readonly SemaphoreSlim _cacheWriteGate = new(2, 2);
private TcpListener? _listener;
private List<(string Host, int Port)>? _serverList;
public RuffleHost(RuffleHostOptions? options = null)
{
_options = options ?? new RuffleHostOptions();
Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
_http = CreateHttpClient(null, null);
if (!string.IsNullOrWhiteSpace(_options.CacheDirectory))
_ = Task.Run(TrimDiskCacheIfNeeded);
}
private HttpClient CreateHttpClient(Uri? proxyUri, string[]? bypassList)
{
SocketsHttpHandler handler = new()
{
AutomaticDecompression = DecompressionMethods.All,
UseCookies = true,
CookieContainer = _cookies,
AllowAutoRedirect = true,
PooledConnectionLifetime = TimeSpan.FromMinutes(5),
ConnectTimeout = TimeSpan.FromSeconds(20)
};
if (proxyUri is not null)
{
handler.UseProxy = true;
handler.Proxy = new WebProxy(proxyUri, BypassOnLocal: true, BypassList: bypassList is { Length: > 0 } ? bypassList : null);
}
return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) };
}
public void UpdateSystemProxy(Uri? proxyUri, string[]? bypassList = null)
{
string key = proxyUri is null
? string.Empty
: $"{proxyUri.AbsoluteUri}|{string.Join(",", bypassList ?? Array.Empty<string>())}";
bool changed;
lock (_proxyLock)
{
if (string.Equals(_proxyKey ?? string.Empty, key, StringComparison.Ordinal))
return;
_proxyKey = key;
_activeProxyHost = proxyUri is null ? null : $"{proxyUri.Host}:{proxyUri.Port}";
HttpClient next = CreateHttpClient(proxyUri, bypassList);
HttpClient prev = _http;
_http = next;
_retiredClients.Add(prev);
_ = Task.Delay(TimeSpan.FromSeconds(90)).ContinueWith(_ =>
{
lock (_proxyLock)
_retiredClients.Remove(prev);
try { prev.Dispose(); } catch { }
});
changed = true;
}
if (changed)
{
Trace.WriteLine(_activeProxyHost is null
? "[RuffleHost] system proxy cleared (direct connection)"
: $"[RuffleHost] system proxy active: {_activeProxyHost}");
if (_serverList is null)
_ = Task.Run(RefreshServerListAsync);
}
}
public ControlChannel Control { get; } = new();
public RuffleHostOptions Options => _options;
public string Token { get; }
public int Port { get; private set; }
public bool IsRunning => _listener is not null;
public string PageUrl => $"http://127.0.0.1:{Port}/{Token}/";
public void Start()
{
if (_listener is not null)
return;
TcpListener listener = new(IPAddress.Loopback, _options.Port);
try
{
listener.Start(64);
}
catch (SocketException ex) when (_options.Port != 0)
{
Trace.WriteLine($"[RuffleHost] port {_options.Port} unavailable ({ex.SocketErrorCode}), using a free port");
listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start(64);
}
_listener = listener;
Port = ((IPEndPoint)listener.LocalEndpoint).Port;
_ = Task.Run(() => AcceptLoop(listener, _cts.Token));
_ = Task.Run(RefreshServerListAsync);
}
private async Task AcceptLoop(TcpListener listener, CancellationToken ct)
{
while (!ct.IsCancellationRequested)
{
TcpClient client;
try
{
client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
}
catch (OperationCanceledException)
{
return;
}
catch (ObjectDisposedException)
{
return;
}
catch (SocketException ex)
{
Trace.WriteLine($"[RuffleHost] accept failed: {ex.Message}");
continue;
}
_ = Task.Run(() => HandleClient(client, ct));
}
}
private const int MaxBodyBytes = 8 * 1024 * 1024;
private async Task HandleClient(TcpClient client, CancellationToken ct)
{
client.NoDelay = true;
bool upgraded = false;
LineBufferedStream stream = new(client.GetStream());
try
{
while (!ct.IsCancellationRequested)
{
HttpRequestHead? head = await HttpRequestHead.ReadAsync(stream, ct).ConfigureAwait(false);
if (head is null)
return;
bool hasLength = long.TryParse(head["Content-Length"], out long length) && length > 0;
if (!TryStripToken(head.Path, out _) && (hasLength || head.Method != "OPTIONS"))
{
await WriteText(stream, 404, "Not Found", "text/plain", "not found", false, ct).ConfigureAwait(false);
return;
}
if (hasLength && length > MaxBodyBytes)
{
await WriteText(stream, 413, "Payload Too Large", "text/plain", "too large", false, ct).ConfigureAwait(false);
return;
}
byte[] body = Array.Empty<byte>();
if (hasLength)
body = await stream.ReadExactlyAsync((int)length, ct).ConfigureAwait(false);
if (head.IsWebSocketUpgrade)
{
upgraded = true;
await HandleWebSocket(head, stream, ct).ConfigureAwait(false);
return;
}
await Route(head, body, stream, ct).ConfigureAwait(false);
if (!head.KeepAlive)
return;
}
}
catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or EndOfStreamException or ObjectDisposedException)
{
}
catch (Exception ex)
{
Trace.WriteLine($"[RuffleHost] connection error: {ex}");
}
finally
{
if (!upgraded)
stream.Dispose();
client.Dispose();
}
}
private bool TryStripToken(string path, out string rest)
{
string prefix = "/" + Token + "/";
if (path.StartsWith(prefix, StringComparison.Ordinal))
{
rest = path[prefix.Length..];
return true;
}
rest = string.Empty;
return false;
}
private async Task Route(HttpRequestHead head, byte[] body, Stream stream, CancellationToken ct)
{
if (head.Method == "OPTIONS")
{
await WriteResponse(stream, 204, "No Content", null, Array.Empty<byte>(), head.KeepAlive, ct).ConfigureAwait(false);
return;
}
if (!TryStripToken(head.Path, out string path))
{
await WriteText(stream, 404, "Not Found", "text/plain", "not found", head.KeepAlive, ct).ConfigureAwait(false);
return;
}
if (path.StartsWith("p/", StringComparison.Ordinal))
{
await Proxy(head, path[2..], body, stream, ct).ConfigureAwait(false);
return;
}
switch (path)
{
case "":
case "index.html":
await WriteResource(stream, "web/index.html", head.KeepAlive, ct).ConfigureAwait(false);
return;
case "config.json":
await WriteText(stream, 200, "OK", "application/json", BuildConfigJson(), head.KeepAlive, ct).ConfigureAwait(false);
return;
case "skua.swf":
byte[] swf = _options.SwfProvider?.Invoke() ?? GetResource("web/skua.swf")!;
await WriteResponse(stream, 200, "OK", "application/x-shockwave-flash", swf, head.KeepAlive, ct).ConfigureAwait(false);
return;
}
if (!path.Contains("..", StringComparison.Ordinal) && GetResource("web/" + path) is not null)
{
await WriteResource(stream, "web/" + path, head.KeepAlive, ct).ConfigureAwait(false);
return;
}
await WriteText(stream, 404, "Not Found", "text/plain", "not found", head.KeepAlive, ct).ConfigureAwait(false);
}
#region Proxy
[GeneratedRegex(@"^[A-Za-z0-9.-]+(:\d{1,5})?$")]
private static partial Regex ProxyHostRegex();
public static volatile bool SkipGearDownloads;
private static int _gearSkipped;
public static int GearSkipped => Volatile.Read(ref _gearSkipped);
private static bool IsGearFile(string path) =>
path.Contains("/gamefiles/items/", StringComparison.OrdinalIgnoreCase)
&& path.EndsWith(".swf", StringComparison.OrdinalIgnoreCase);
private async Task Proxy(HttpRequestHead head, string target, byte[] body, Stream stream, CancellationToken ct)
{
int firstSlash = target.IndexOf('/');
int secondSlash = firstSlash < 0 ? -1 : target.IndexOf('/', firstSlash + 1);
string scheme = firstSlash < 0 ? string.Empty : target[..firstSlash];
if ((scheme != "http" && scheme != "https") || firstSlash < 0)
{
await WriteText(stream, 400, "Bad Request", "text/plain", "bad proxy target", head.KeepAlive, ct).ConfigureAwait(false);
return;
}
string host = secondSlash < 0 ? target[(firstSlash + 1)..] : target[(firstSlash + 1)..secondSlash];
if (!ProxyHostRegex().IsMatch(host))
{
await WriteText(stream, 400, "Bad Request", "text/plain", "bad proxy host", head.KeepAlive, ct).ConfigureAwait(false);
return;
}
string rest = secondSlash < 0 ? "/" : target[secondSlash..];
string query = head.Query.Length > 0 ? "?" + head.Query : string.Empty;
if (!Uri.TryCreate($"{scheme}://{host}{rest}{query}", UriKind.Absolute, out Uri? uri))
{
await WriteText(stream, 400, "Bad Request", "text/plain", "bad proxy url", head.KeepAlive, ct).ConfigureAwait(false);
return;
}
if (SkipGearDownloads && head.Method == "GET" && IsGearFile(uri.AbsolutePath))
{
int skipped = Interlocked.Increment(ref _gearSkipped);
if (skipped <= 20 || skipped % 50 == 0)
Trace.WriteLine($"[ArmyMemory] gear download skipped ({skipped}): {uri.AbsolutePath}");
await WriteText(stream, 404, "Not Found", "text/plain", "skipped while hidden", head.KeepAlive, ct).ConfigureAwait(false);
return;
}
bool cacheableSwf = head.Method == "GET" && IsCacheableSwf(uri) && string.IsNullOrEmpty(head["Range"]);
if (cacheableSwf && TryReadSwfCache(uri, out byte[] cachedSwf))
{
List<KeyValuePair<string, string>> cacheHeaders = new()
{
new("X-Content-Type-Options", "nosniff"),
new("Content-Security-Policy", "sandbox"),
new("Cache-Control", "no-store")
};
NoteGameFileServed(uri);
await WriteResponse(stream, 200, "OK", "application/x-shockwave-flash", cachedSwf, head.KeepAlive, ct, cacheHeaders).ConfigureAwait(false);
return;
}
HttpRequestMessage NewRequest()
{
HttpRequestMessage request = new(new HttpMethod(head.Method), uri);
if (body.Length > 0 || head.Method is "POST" or "PUT" or "PATCH")
request.Content = new ByteArrayContent(body);
foreach (string name in _forwardedRequestHeaders)
{
string? value = head[name];
if (value is null)
continue;
if (name == "Content-Type")
{
if (request.Content is not null && MediaTypeHeaderValue.TryParse(value, out MediaTypeHeaderValue? mt))
request.Content.Headers.ContentType = mt;
continue;
}
request.Headers.TryAddWithoutValidation(name, value);
}
request.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
request.Headers.TryAddWithoutValidation("Referer", "https://game.aq.com/game/");
request.Headers.TryAddWithoutValidation("X-Requested-With", "ShockwaveFlash/32.0.0.465");
return request;
}
try
{
bool idempotent = head.Method is "GET" or "HEAD";
int[] waits = { 2000, 3000, 5000, 8000 };
HttpResponseMessage? sent = null;
byte[]? content = null;
bool bodyRetried = false;
for (int attempt = 0; ; attempt++)
{
using HttpRequestMessage request = NewRequest();
try
{
sent = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
}
catch (HttpRequestException ex) when (idempotent && attempt < waits.Length && !ct.IsCancellationRequested)
{
Trace.WriteLine($"[RuffleHost] proxy {uri.Host}{uri.AbsolutePath} failed ({ex.Message}); trying again");
await Task.Delay(waits[attempt], ct).ConfigureAwait(false);
continue;
}
content = await ReadBodyOrStall(sent, uri, ct).ConfigureAwait(false);
if (content is not null)
break;
sent.Dispose();
if (!idempotent || bodyRetried)
throw new TaskCanceledException($"Response body from {uri.Host}{uri.AbsolutePath} stalled.");
bodyRetried = true;
Trace.WriteLine($"[RuffleHost] proxy {uri.Host}{uri.AbsolutePath} body stalled; asking once more");
}
using HttpResponseMessage response = sent;
NetMeter.Download(uri.AbsolutePath, content.Length + body.Length);
string contentType = response.Content.Headers.ContentType?.ToString() ?? GuessContentType(uri.AbsolutePath);
bool expectsGamePayload = IsSwfRequest(uri) || uri.AbsolutePath.Contains("/api/data/gameversion", StringComparison.OrdinalIgnoreCase);
if ((int)response.StatusCode is >= 200 and < 300 && expectsGamePayload && IsHtmlOrInvalidPayload(uri, contentType, content))
{
string detail = $"Unexpected response from {uri.Host} (captive Wi-Fi login or blocked page).";
Trace.WriteLine($"[RuffleHost] proxy {uri} returned non-game payload ({contentType}, {content.Length} B)");
if (IsStartupFile(uri))
{
NotifyLoadError("not-a-game", detail);
_ = ReloadWhenReachable(uri.Host);
}
List<KeyValuePair<string, string>> errHeaders = new() { new("X-MVS-Load-Failure", "not-a-game") };
await WriteResponse(stream, 502, "Bad Gateway", "text/plain", Encoding.UTF8.GetBytes(detail), head.KeepAlive, ct, errHeaders).ConfigureAwait(false);
return;
}
if ((int)response.StatusCode is >= 200 and < 300)
NoteGameFileServed(uri);
bool shouldCacheSwf = false;
if ((int)response.StatusCode == 407)
{
string detail = "Network proxy requires authentication (HTTP 407).";
if (IsStartupFile(uri))
NotifyLoadError("proxy", detail);
}
else if ((int)response.StatusCode >= 500 && IsStartupFile(uri))
{
NotifyLoadError("status", $"Game server returned HTTP {(int)response.StatusCode}.");
_ = ReloadWhenReachable(uri.Host);
}
else if ((int)response.StatusCode == 200 && cacheableSwf && HasValidSwfMagic(content) && !IsNoStore(response))
{
shouldCacheSwf = true;
}
List<KeyValuePair<string, string>> headers = new()
{
new("X-Content-Type-Options", "nosniff"),
new("Content-Security-Policy", "sandbox"),
new("Cache-Control", "no-store")
};
foreach (string name in _forwardedResponseHeaders)
{
if (name is "Cache-Control" or "ETag" or "Last-Modified" or "Expires")
continue;
if (response.Headers.TryGetValues(name, out IEnumerable<string>? values) || response.Content.Headers.TryGetValues(name, out values))
headers.Add(new(name, string.Join(", ", values)));
}
await WriteResponse(stream, (int)response.StatusCode, response.ReasonPhrase ?? "OK", contentType, content, head.KeepAlive, ct, headers).ConfigureAwait(false);
if (shouldCacheSwf)
QueueWriteSwfCache(uri, content);
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or AuthenticationException)
{
(string kind, string detail) = ClassifyException(ex, uri);
Trace.WriteLine($"[RuffleHost] proxy {uri} failed [{kind}]: {ex.Message}");
if (IsStartupFile(uri))
{
NotifyLoadError(kind, detail);
_ = ReloadWhenReachable(uri.Host);
}
List<KeyValuePair<string, string>> errHeaders = new() { new("X-MVS-Load-Failure", kind) };
await WriteResponse(stream, 502, "Bad Gateway", "text/plain", Encoding.UTF8.GetBytes(detail), head.KeepAlive, ct, errHeaders).ConfigureAwait(false);
}
}
private static bool IsStartupFile(Uri uri) =>
uri.AbsolutePath.Contains("/api/data/gameversion", StringComparison.OrdinalIgnoreCase)
|| uri.AbsolutePath.Contains("/gamefiles/Game", StringComparison.OrdinalIgnoreCase) && uri.AbsolutePath.EndsWith(".swf", StringComparison.OrdinalIgnoreCase);
private static readonly TimeSpan BodyStallLimit = TimeSpan.FromSeconds(30);
private static async Task<byte[]?> ReadBodyOrStall(HttpResponseMessage response, Uri uri, CancellationToken ct)
{
Stopwatch elapsed = Stopwatch.StartNew();
using CancellationTokenSource stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
stall.CancelAfter(BodyStallLimit);
try
{
await using Stream body = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
long? length = response.Content.Headers.ContentLength;
using MemoryStream buffer = length is > 0 and <= 64 * 1024 * 1024 ? new MemoryStream((int)length.Value) : new MemoryStream();
byte[] chunk = new byte[81920];
int read;
while ((read = await body.ReadAsync(chunk, stall.Token).ConfigureAwait(false)) > 0)
{
buffer.Write(chunk, 0, read);
stall.CancelAfter(BodyStallLimit);
}
return buffer.ToArray();
}
catch (OperationCanceledException) when (!ct.IsCancellationRequested)
{
Trace.WriteLine($"[RuffleHost] proxy {uri.Host}{uri.AbsolutePath} body stalled after {elapsed.ElapsedMilliseconds} ms");
return null;
}
}
private int _recovering;
private int _startupFailures;
private static readonly int[] _startupRetrySeconds = { 5, 15, 60, 300 };
private void NoteGameFileServed(Uri uri)
{
if (IsSwfRequest(uri) && IsStartupFile(uri))
Interlocked.Exchange(ref _startupFailures, 0);
}
private async Task ReloadWhenReachable(string host)
{
if (Interlocked.Exchange(ref _recovering, 1) == 1)
return;
try
{
int failures = Interlocked.Increment(ref _startupFailures);
int wait = _startupRetrySeconds[Math.Min(failures, _startupRetrySeconds.Length) - 1];
Trace.WriteLine($"[RuffleHost] the game couldn't start ({host}, failure {failures} in a row); reload scheduled in {wait} s, once the connection is back");
DateTime until = DateTime.UtcNow.AddMinutes(15);
while (DateTime.UtcNow < until)
{
await Task.Delay(wait * 1000).ConfigureAwait(false);
wait = 5;
if (Volatile.Read(ref _startupFailures) == 0)
{
Trace.WriteLine("[RuffleHost] the game started meanwhile; reload dropped");
return;
}
try
{
bool reachable = false;
if (_activeProxyHost is null)
{
reachable = (await Dns.GetHostAddressesAsync(host).ConfigureAwait(false)).Length > 0;
}
else
{
using HttpRequestMessage probe = new(HttpMethod.Head, _options.ServerListUrl);
using HttpResponseMessage resp = await _http.SendAsync(probe, _cts.Token).ConfigureAwait(false);
reachable = (int)resp.StatusCode < 500;
}
if (reachable)
{
Trace.WriteLine("[RuffleHost] connection back: reloading the game");
Control.Post("{\"t\":\"loadClear\"}");
Control.Post("{\"t\":\"reload\"}");
return;
}
}
catch
{
}
}
Trace.WriteLine("[RuffleHost] connection still down after 15 min; restart MVS when it's back");
}
finally
{
Interlocked.Exchange(ref _recovering, 0);
}
}
private void NotifyLoadError(string kind, string detail)
{
string payload = JsonSerializer.Serialize(new { t = "loadError", kind, detail });
Control.Post(payload);
}
private (string Kind, string Detail) ClassifyException(Exception ex, Uri uri)
{
for (Exception? cur = ex; cur is not null; cur = cur.InnerException)
{
if (cur is AuthenticationException auth)
{
string msg = auth.Message;
bool dateIssue = msg.Contains("expired", StringComparison.OrdinalIgnoreCase)
|| msg.Contains("not yet valid", StringComparison.OrdinalIgnoreCase)
|| msg.Contains("valid", StringComparison.OrdinalIgnoreCase);
return dateIssue
? ("certificate-date", "SSL certificate date mismatch. Check your device clock and date.")
: ("certificate", $"SSL/TLS certificate verification failed for {uri.Host}.");
}
if (cur is HttpRequestException hre)
{
if (hre.StatusCode == HttpStatusCode.ProxyAuthenticationRequired || hre.HttpRequestError == HttpRequestError.ProxyTunnelError)
return ("proxy", "Network proxy rejected or failed to tunnel the game connection.");
if (hre.StatusCode is { } sc)
return ("status", $"Game server returned HTTP {(int)sc}.");
}
}
return _activeProxyHost is { } proxy
? ("proxy", $"Unable to reach {uri.Host} through proxy {proxy}.")
: ("no-connection", $"No internet connection or {uri.Host} is unreachable.");
}
private static bool IsSwfRequest(Uri uri) =>
uri.AbsolutePath.EndsWith(".swf", StringComparison.OrdinalIgnoreCase);
private bool IsCacheableSwf(Uri uri) =>
!string.IsNullOrWhiteSpace(_options.CacheDirectory)
&& IsSwfRequest(uri)
&& (uri.Host.Equals("aq.com", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".aq.com", StringComparison.OrdinalIgnoreCase))
&& !uri.AbsolutePath.Contains("/api/", StringComparison.OrdinalIgnoreCase);
private static bool HasValidSwfMagic(byte[] data) =>
data.Length >= 8 && data[1] == (byte)'W' && data[2] == (byte)'S'
&& (data[0] == (byte)'F' || data[0] == (byte)'C' || data[0] == (byte)'Z');
private static bool IsHtmlOrInvalidPayload(Uri uri, string contentType, byte[] content)
{
if (contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
return true;
if (IsSwfRequest(uri))
return !HasValidSwfMagic(content);
if (content.Length > 0)
{
int i = 0;
while (i < content.Length && content[i] <= 32) i++;
if (i < content.Length && content[i] == (byte)'<')
return true;
}
return false;
}
private static bool IsNoStore(HttpResponseMessage response)
{
CacheControlHeaderValue? cc = response.Headers.CacheControl;
return cc is not null && (cc.NoStore || (cc.MaxAge.HasValue && cc.MaxAge.Value <= TimeSpan.Zero));
}
private string CachePathFor(Uri uri)
{
byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri));
return Path.Combine(_options.CacheDirectory!, Convert.ToHexString(hash).ToLowerInvariant() + ".swf");
}
private bool TryReadSwfCache(Uri uri, out byte[] data)
{
data = Array.Empty<byte>();
try
{
string path = CachePathFor(uri);
if (!File.Exists(path))
return false;
byte[] bytes = File.ReadAllBytes(path);
if (!HasValidSwfMagic(bytes))
{
try { File.Delete(path); } catch { }
return false;
}
DateTime now = DateTime.UtcNow;
if ((now - File.GetLastWriteTimeUtc(path)).TotalHours >= 1)
{
try { File.SetLastWriteTimeUtc(path, now); } catch { }
}
data = bytes;
return true;
}
catch
{
return false;
}
}
private void QueueWriteSwfCache(Uri uri, byte[] data)
{
if (string.IsNullOrWhiteSpace(_options.CacheDirectory) || !_cacheWriteGate.Wait(0))
return;
_ = Task.Run(() =>
{
try { TryWriteSwfCache(uri, data); }
finally { _cacheWriteGate.Release(); }
});
}
private void TryWriteSwfCache(Uri uri, byte[] data)
{
string? dir = _options.CacheDirectory;
if (string.IsNullOrWhiteSpace(dir))
return;
try
{
Directory.CreateDirectory(dir);
string target = CachePathFor(uri);
long prevLen = File.Exists(target) ? new FileInfo(target).Length : 0;
string tmp = $"{target}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp";
File.WriteAllBytes(tmp, data);
File.Move(tmp, target, overwrite: true);
long cur = Interlocked.Read(ref _cacheBytes);
long nextBytes = cur < 0 ? data.Length : Math.Max(0, cur - prevLen + data.Length);
Interlocked.Exchange(ref _cacheBytes, nextBytes);
if (nextBytes > _options.MaxCacheBytes
&& Environment.TickCount64 - Interlocked.Read(ref _lastTrimTick) >= 60_000
&& Interlocked.Exchange(ref _trimRunning, 1) == 0)
{
_ = Task.Run(TrimDiskCacheIfNeeded);
}
}
catch
{
}
}
private void TrimDiskCacheIfNeeded()
{
try
{
string? dir = _options.CacheDirectory;
if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
{
Interlocked.Exchange(ref _cacheBytes, 0);
return;
}
DateTime staleTmpCutoff = DateTime.UtcNow.AddMinutes(-5);
foreach (string tmp in Directory.EnumerateFiles(dir, "*.tmp"))
{
try
{
if (File.GetLastWriteTimeUtc(tmp) < staleTmpCutoff)
File.Delete(tmp);
}
catch { }
}
long budget = _options.MaxCacheBytes;
List<FileInfo> files = new DirectoryInfo(dir).GetFiles("*.swf").OrderBy(f => f.LastWriteTimeUtc).ToList();
long total = files.Sum(f => f.Length);
int count = files.Count;
if ((budget > 0 && total > budget) || count > MaxCacheFiles)
{
long targetBytes = budget > 0 ? (long)(budget * 0.8) : long.MaxValue;
int targetCount = (int)(MaxCacheFiles * 0.8);
foreach (FileInfo f in files)
{
if (total <= targetBytes && count <= targetCount)
break;
long len = f.Length;
try
{
f.Delete();
total -= len;
count--;
}
catch { }
}
}
Interlocked.Exchange(ref _cacheBytes, Math.Max(0, total));
Interlocked.Exchange(ref _lastTrimTick, Environment.TickCount64);
}
catch
{
}
finally
{
Interlocked.Exchange(ref _trimRunning, 0);
}
}
public long GetGameCacheSizeBytes()
{
long cached = Volatile.Read(ref _cacheBytes);
if (cached >= 0)
return cached;
if (!string.IsNullOrWhiteSpace(_options.CacheDirectory) && Interlocked.Exchange(ref _trimRunning, 1) == 0)
_ = Task.Run(TrimDiskCacheIfNeeded);
return 0;
}
public int ClearGameCache()
{
string? dir = _options.CacheDirectory;
Interlocked.Exchange(ref _cacheBytes, 0);
if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
return 0;
int removed = 0;
try
{
foreach (string path in Directory.EnumerateFiles(dir))
{
try
{
File.Delete(path);
removed++;
}
catch { }
}
}
catch { }
return removed;
}
#endregion
#region WebSockets
private async Task HandleWebSocket(HttpRequestHead head, LineBufferedStream stream, CancellationToken ct)
{
if (!TryStripToken(head.Path, out string path) || (path != "ws/ctl" && path != "ws/sock"))
{
await WriteText(stream, 404, "Not Found", "text/plain", "not found", false, ct).ConfigureAwait(false);
return;
}
string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(head["Sec-WebSocket-Key"] + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
StringBuilder response = new StringBuilder()
.Append("HTTP/1.1 101 Switching Protocols\r\n")
.Append("Upgrade: websocket\r\n")
.Append("Connection: Upgrade\r\n")
.Append("Sec-WebSocket-Accept: ").Append(accept).Append("\r\n");
string? protocol = head["Sec-WebSocket-Protocol"]?.Split(',')[0].Trim();
if (!string.IsNullOrEmpty(protocol))
response.Append("Sec-WebSocket-Protocol: ").Append(protocol).Append("\r\n");
response.Append("\r\n");
await stream.WriteAsync(Encoding.ASCII.GetBytes(response.ToString()), ct).ConfigureAwait(false);
using WebSocket socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
{
IsServer = true,
SubProtocol = string.IsNullOrEmpty(protocol) ? null : protocol,
KeepAliveInterval = TimeSpan.FromSeconds(20)
});
if (path == "ws/ctl")
{
await Control.RunAsync(socket, ct).ConfigureAwait(false);
return;
}
string? host = head.QueryValue("h");
if (string.IsNullOrEmpty(host) || !int.TryParse(head.QueryValue("p"), out int port))
{
await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "missing target", ct).ConfigureAwait(false);
return;
}
await BridgeSocket(socket, host, port, ct).ConfigureAwait(false);
}
private static readonly TimeSpan SocketConnectLimit = TimeSpan.FromSeconds(10);
private static async Task<TcpClient> ConnectSocket(string host, int port, CancellationToken ct)
{
Stopwatch elapsed = Stopwatch.StartNew();
for (int attempt = 0; ; attempt++)
{
TcpClient tcp = new() { NoDelay = true };
using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
limit.CancelAfter(SocketConnectLimit);
try
{
await tcp.ConnectAsync(host, port, limit.Token).ConfigureAwait(false);
Trace.WriteLine($"[RuffleHost] socket connect {host}:{port} took {elapsed.ElapsedMilliseconds} ms");
return tcp;
}
catch (Exception ex) when (attempt == 0 && !ct.IsCancellationRequested)
{
tcp.Dispose();
string why = limit.IsCancellationRequested ? "timed out" : ex.Message;
Trace.WriteLine($"[RuffleHost] socket connect {host}:{port} failed after {elapsed.ElapsedMilliseconds} ms ({why}); trying once more");
}
catch (Exception ex)
{
tcp.Dispose();
Trace.WriteLine($"[RuffleHost] socket connect {host}:{port} gave up after {elapsed.ElapsedMilliseconds} ms ({ex.GetType().Name})");
throw;
}
}
}
private static async Task BridgeSocket(WebSocket socket, string host, int port, CancellationToken ct)
{
TcpClient? connected = null;
try
{
connected = await ConnectSocket(host, port, ct).ConfigureAwait(false);
}
catch (Exception ex)
{
Trace.WriteLine($"[RuffleHost] socket connect {host}:{port} failed: {ex.Message}");
try { await socket.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, "connect failed", ct).ConfigureAwait(false); } catch { }
return;
}
using TcpClient tcp = connected;
Trace.WriteLine($"[RuffleHost] socket bridged to {host}:{port}");
NetworkStream net = tcp.GetStream();
using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
CancellationToken token = linked.Token;
Task upstream = Task.Run(async () =>
{
byte[] buffer = new byte[32 * 1024];
while (socket.State == WebSocketState.Open)
{
WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, token).ConfigureAwait(false);
if (result.MessageType == WebSocketMessageType.Close)
break;
await net.WriteAsync(buffer.AsMemory(0, result.Count), token).ConfigureAwait(false);
NetMeter.Socket(result.Count);
}
}, token);
Task downstream = Task.Run(async () =>
{
byte[] buffer = new byte[32 * 1024];
int read;
while ((read = await net.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
{
NetMeter.Socket(read);
await socket.SendAsync(buffer.AsMemory(0, read), WebSocketMessageType.Binary, true, token).ConfigureAwait(false);
}
}, token);
try
{
await Task.WhenAny(upstream, downstream).ConfigureAwait(false);
}
finally
{
linked.Cancel();
try
{
if (socket.State == WebSocketState.Open)
await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "closed", CancellationToken.None).ConfigureAwait(false);
}
catch { }
try { tcp.Close(); } catch { }
try { await Task.WhenAll(upstream, downstream).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); } catch { }
_ = upstream.Exception;
_ = downstream.Exception;
Trace.WriteLine($"[RuffleHost] socket {host}:{port} closed");
}
}
#endregion
#region Config
private async Task RefreshServerListAsync()
{
try
{
using HttpRequestMessage request = new(HttpMethod.Get, _options.ServerListUrl);
request.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
using HttpResponseMessage response = await _http.SendAsync(request, _cts.Token).ConfigureAwait(false);
string json = await response.Content.ReadAsStringAsync(_cts.Token).ConfigureAwait(false);
using JsonDocument doc = JsonDocument.Parse(json);
List<(string, int)> list = new();
foreach (JsonElement server in doc.RootElement.EnumerateArray())
{
if (server.TryGetProperty("sIP", out JsonElement ip) && server.TryGetProperty("iPort", out JsonElement port) && port.TryGetInt32(out int p))
list.Add((ip.GetString() ?? string.Empty, p));
}
_serverList = list;
}
catch (Exception ex)
{
Trace.WriteLine($"[RuffleHost] server list fetch failed: {ex.Message}");
}
}
private static (string Host, int Port)[] BuildFallbackSockets()
{
List<(string, int)> list = new();
for (int i = 1; i <= 20; i++)
{
for (int port = 5588; port <= 5600; port++)
list.Add(($"sock{i}.aq.com", port));
}
foreach (string host in new[] { "asia.game.artix.com", "euro.aqw.artix.com" })
{
for (int port = 5588; port <= 5600; port++)
list.Add((host, port));
}
return list.ToArray();
}
private volatile bool _canvasFallbackArmed;
private volatile bool _canvasFallbackSticky;
public void ArmCanvasFallback(bool sticky = false)
{
_canvasFallbackArmed = true;
if (sticky)
_canvasFallbackSticky = true;
}
private string BuildConfigJson()
{
if (_serverList is null)
RefreshServerListAsync().Wait(TimeSpan.FromSeconds(8));
HashSet<(string, int)> sockets = new(_fallbackSockets);
if (_serverList is not null)
sockets.UnionWith(_serverList);
using MemoryStream ms = new();
using (Utf8JsonWriter w = new(ms))
{
w.WriteStartObject();
w.WriteString("quality", _options.Quality);
w.WriteNumber("frameRate", _options.FrameRate);
w.WriteNumber("maxPixelRatio", _options.MaxPixelRatio);
w.WriteString("preferredRenderer", _options.PreferredRenderer);
w.WriteBoolean("legacyWebView", _options.LegacyWebView);
bool useCanvasFallback = _canvasFallbackSticky || _canvasFallbackArmed;
_canvasFallbackArmed = false;
if (useCanvasFallback)
w.WriteBoolean("canvasFallback", true);
w.WriteNumber("touchRowH", _options.TouchListRowHeight);
w.WriteString("engineMemory", _options.EngineMemory);
w.WriteStartArray("socketProxy");
foreach ((string host, int port) in sockets)
{
w.WriteStartObject();
w.WriteString("host", host);
w.WriteNumber("port", port);
w.WriteString("proxyUrl", $"ws://127.0.0.1:{Port}/{Token}/ws/sock?h={Uri.EscapeDataString(host)}&p={port}");
w.WriteEndObject();
}
w.WriteEndArray();
w.WriteEndObject();
}
return Encoding.UTF8.GetString(ms.ToArray());
}
#endregion
#region Resources and responses
private byte[]? GetResource(string name)
{
if (_resourceCache.TryGetValue(name, out byte[]? cached))
return cached;
Assembly assembly = typeof(RuffleHost).Assembly;
string? actual = assembly.GetManifestResourceNames().FirstOrDefault(n => n.Replace('\\', '/') == name);
using Stream? s = actual is null ? null : assembly.GetManifestResourceStream(actual);
if (s is null)
return null;
using MemoryStream ms = new();
s.CopyTo(ms);
byte[] data = ms.ToArray();
if (name == "web/ruffle/ruffle.js")
data = PatchRuffle(data);
_resourceCache[name] = data;
return data;
}
private static byte[] PatchRuffle(byte[] data)
{
string js = Encoding.UTF8.GetString(data);
string patched = ExternalCallRegex().Replace(js, m =>
$"return window.__skuaExt?window.__skuaExt({m.Groups[1].Value},{m.Groups[2].Value}):new Function(`return (${{{m.Groups[1].Value}}})(...arguments);`)(...{m.Groups[2].Value})");
if (ReferenceEquals(patched, js) || patched == js)
Trace.WriteLine("[RuffleHost] WARNING: ExternalInterface patch did not apply; names that are not JS identifiers will fail.");
foreach (string method in new[] { "openVirtualKeyboard", "closeVirtualKeyboard" })
{
string definition = method + "(){";
if (!patched.Contains(definition, StringComparison.Ordinal))
Trace.WriteLine($"[RuffleHost] WARNING: {method} patch did not apply; typing into game text fields may not work.");
patched = patched.Replace(definition, $"{definition}if(window.__skuaKeyboard)return window.__skuaKeyboard.{method}(this);", StringComparison.Ordinal);
}
const string hiddenCheck = "document.hidden?(this.lastActivePlayingState";
if (patched.Contains(hiddenCheck, StringComparison.Ordinal))
patched = patched.Replace(hiddenCheck, "(document.hidden||window.__mvsBackground)?(this.lastActivePlayingState", StringComparison.Ordinal);
else
Trace.WriteLine("[RuffleHost] WARNING: background tick patch did not apply; the game may stop in the background.");
string paced = WorkerWaitRegex().Replace(patched,
"let next = Date.now() + intervalMs;\n            self.onmessage = () => {\n                next = Math.max(next + intervalMs, Date.now());\n                setTimeout(() => self.postMessage(\"tick\"), Math.max(0, next - Date.now()));\n            };");
if (!ReferenceEquals(paced, patched) && paced != patched)
patched = paced;
else
Trace.WriteLine("[RuffleHost] WARNING: background tick pacing patch did not apply.");
return Encoding.UTF8.GetBytes(patched);
}
[GeneratedRegex(@"return new Function\(`return \(\$\{(\w+)\}\)\(\.\.\.arguments\);`\)\(\.\.\.(\w+)\)")]
private static partial Regex ExternalCallRegex();
[GeneratedRegex(@"self\.onmessage\s*=\s*\(\)\s*=>\s*\{\r?\n\s*setTimeout\(\(\)\s*=>\s*self\.postMessage\(""tick""\),\s*intervalMs\);\r?\n\s*\};")]
private static partial Regex WorkerWaitRegex();
private async Task WriteResource(Stream stream, string name, bool keepAlive, CancellationToken ct)
{
byte[]? data = GetResource(name);
if (data is null)
{
await WriteText(stream, 404, "Not Found", "text/plain", "not found", keepAlive, ct).ConfigureAwait(false);
return;
}
List<KeyValuePair<string, string>> headers = new() { new("Cache-Control", name.EndsWith(".wasm") ? "max-age=31536000, immutable" : "no-cache") };
await WriteResponse(stream, 200, "OK", GuessContentType(name), data, keepAlive, ct, headers).ConfigureAwait(false);
}
private static string GuessContentType(string path)
{
string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
return ext switch
{
".html" => "text/html; charset=utf-8",
".js" => "application/javascript; charset=utf-8",
".json" => "application/json",
".wasm" => "application/wasm",
".swf" => "application/x-shockwave-flash",
".xml" => "text/xml",
".png" => "image/png",
".jpg" or ".jpeg" => "image/jpeg",
".mp3" => "audio/mpeg",
_ => "application/octet-stream"
};
}
private static Task WriteText(Stream stream, int status, string reason, string contentType, string text, bool keepAlive, CancellationToken ct)
=> WriteResponse(stream, status, reason, contentType, Encoding.UTF8.GetBytes(text), keepAlive, ct);
private static async Task WriteResponse(Stream stream, int status, string reason, string? contentType, byte[] body, bool keepAlive, CancellationToken ct, IEnumerable<KeyValuePair<string, string>>? extraHeaders = null)
{
StringBuilder sb = new StringBuilder()
.Append("HTTP/1.1 ").Append(status).Append(' ').Append(reason).Append("\r\n")
.Append("Content-Length: ").Append(body.Length).Append("\r\n")
.Append("Access-Control-Allow-Origin: *\r\n")
.Append("Access-Control-Allow-Headers: *\r\n")
.Append("Access-Control-Allow-Methods: GET, POST, PUT, OPTIONS\r\n")
.Append("Connection: ").Append(keepAlive ? "keep-alive" : "close").Append("\r\n");
if (contentType is not null)
sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
if (extraHeaders is not null)
{
foreach (KeyValuePair<string, string> h in extraHeaders)
sb.Append(h.Key).Append(": ").Append(h.Value).Append("\r\n");
}
sb.Append("\r\n");
await stream.WriteAsync(Encoding.Latin1.GetBytes(sb.ToString()), ct).ConfigureAwait(false);
if (body.Length > 0)
await stream.WriteAsync(body, ct).ConfigureAwait(false);
await stream.FlushAsync(ct).ConfigureAwait(false);
}
#endregion
public void Dispose()
{
_cts.Cancel();
try { _listener?.Stop(); } catch { }
_listener = null;
Control.Dispose();
lock (_proxyLock)
{
_http.Dispose();
foreach (HttpClient old in _retiredClients)
old.Dispose();
_retiredClients.Clear();
}
_cts.Dispose();
}
}
