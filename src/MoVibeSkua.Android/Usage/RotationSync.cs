using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Skua.Core.Models;
namespace MoVibeSkua.Android.Usage;
internal static class RotationSync
{
public const string Collection = "movibeskua_rotations";
private const int MaxPerRun = 4, MaxEncoded = 400_000, MaxFights = 500;
private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
private static int _running;
private static string Outbox => Path.Combine(ClientFileSources.SkuaDIR, "ClassAI", "outbox");
public static async Task UploadAsync()
{
if (Interlocked.Exchange(ref _running, 1) != 0)
return;
try
{
if (!UsageSync.Configured || UsageSync.Backoff.Active || !Directory.Exists(Outbox))
return;
foreach (string stuck in Directory.GetFiles(Outbox, "*.sending"))
if (DateTime.UtcNow - File.GetLastWriteTimeUtc(stuck) > TimeSpan.FromMinutes(15))
TryMove(stuck, Path.ChangeExtension(stuck, ".jsonl"));
string[] files = Directory.GetFiles(Outbox, "*.jsonl").OrderBy(f => f, StringComparer.Ordinal).Take(MaxPerRun).ToArray();
if (files.Length == 0)
return;
if (await UsageSync.SignedInAsync() is not { } auth)
return;
foreach (string file in files)
{
string claimed = Path.ChangeExtension(file, ".sending");
if (!TryMove(file, claimed))
continue;
File.SetLastWriteTimeUtc(claimed, DateTime.UtcNow);
bool? sent = await SendAsync(auth, claimed);
if (sent is null)
{
TryMove(claimed, file);
return;
}
try { File.Delete(claimed); } catch (IOException) { }
}
}
catch (Exception ex)
{
Trace.WriteLine($"[Rotations] upload failed: {ex.Message}");
}
finally
{
Volatile.Write(ref _running, 0);
}
}
private static bool TryMove(string from, string to)
{
try
{
File.Move(from, to, false);
return true;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
return false;
}
}
private static async Task<bool?> SendAsync((string ProjectId, string Uid, string IdToken) auth, string file)
{
byte[] text = await File.ReadAllBytesAsync(file);
int fights = text.Count(b => b == (byte)'\n');
if (fights is < 1 or > MaxFights)
return false;
using MemoryStream packed = new();
using (GZipStream gzip = new(packed, CompressionLevel.SmallestSize, leaveOpen: true))
gzip.Write(text);
string encoded = Convert.ToBase64String(packed.ToArray());
if (encoded.Length > MaxEncoded)
return false;
string app = Diagnostics.AppLog.AppVersion();
JsonObject fields = new()
{
["uid"] = new JsonObject { ["stringValue"] = auth.Uid },
["app"] = new JsonObject { ["stringValue"] = app.Length > 40 ? app[..40] : app },
["schema"] = new JsonObject { ["integerValue"] = "1" },
["n"] = new JsonObject { ["integerValue"] = fights.ToString() },
["time"] = new JsonObject { ["timestampValue"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") },
["data"] = new JsonObject { ["stringValue"] = encoded },
};
string id = Guid.NewGuid().ToString("N");
using HttpRequestMessage request = new(HttpMethod.Post,
$"https://firestore.googleapis.com/v1/projects/{auth.ProjectId}/databases/(default)/documents/{Collection}?documentId={id}")
{
Content = new StringContent(new JsonObject { ["fields"] = fields }.ToJsonString(), Encoding.UTF8, "application/json")
};
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.IdToken);
HttpResponseMessage response;
try
{
response = await Http.SendAsync(request);
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
{
Trace.WriteLine($"[Rotations] not sent now: {ex.Message}");
return null;
}
using HttpResponseMessage _ = response;
if (response.StatusCode == HttpStatusCode.Unauthorized)
{
UsageSync.TokenRefused();
return null;
}
if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict)
{
Trace.WriteLine($"[Rotations] sent {fights} fights ({encoded.Length / 1024} KB)");
return true;
}
string error = await response.Content.ReadAsStringAsync();
Trace.WriteLine($"[Rotations] refused: {(int)response.StatusCode} {(error.Length > 300 ? error[..300] : error)}");
if (UsageSync.Classify(response.StatusCode, error) != UsageSync.Outcome.Throttled)
return false;
UsageSync.Backoff.Hit();
return null;
}
}
