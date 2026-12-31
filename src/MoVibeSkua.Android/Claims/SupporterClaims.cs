using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
namespace MoVibeSkua.Android.Claims;
public enum PaidThrough
{
BuyMeACoffee,
InstaPay,
}
public sealed record SupporterClaim(
string Discord,
PaidThrough Method,
decimal? Amount,
string Reference,
string Note,
byte[]? Image,
string? FileName);
public static class SupporterClaims
{
public const string Collection = "mvs_claims";
public static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(60);
public const int MaxDiscord = 64;
public const int MaxReference = 60;
public const int MaxNote = 300;
public const int MaxFileName = 120;
private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };
private static DateTime _lastSent = DateTime.MinValue;
public enum Outcome
{
Sent,
TryAgain,
NotConfigured,
Refused,
}
public static TimeSpan Wait
{
get
{
TimeSpan left = _lastSent + Cooldown - DateTime.UtcNow;
return left > TimeSpan.Zero ? left : TimeSpan.Zero;
}
}
public static async Task<Outcome> SendAsync(SupporterClaim claim, string documentId)
{
if (!Usage.UsageSync.Configured)
return Outcome.NotConfigured;
(string ProjectId, string Uid, string IdToken)? auth = await Usage.UsageSync.SignedInAsync().ConfigureAwait(false);
if (auth is not { } signedIn)
return Outcome.TryAgain;
JsonObject fields = Fields(claim, signedIn.Uid);
using HttpRequestMessage request = new(HttpMethod.Post,
$"https://firestore.googleapis.com/v1/projects/{signedIn.ProjectId}/databases/(default)/documents/{Collection}?documentId={documentId}")
{
Content = new StringContent(new JsonObject { ["fields"] = fields }.ToJsonString(), Encoding.UTF8, "application/json")
};
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", signedIn.IdToken);
HttpResponseMessage response;
try
{
response = await Http.SendAsync(request).ConfigureAwait(false);
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
{
Trace.WriteLine($"[Claim] not sent: {ex.GetType().Name}");
return Outcome.TryAgain;
}
using HttpResponseMessage _ = response;
if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict)
{
_lastSent = DateTime.UtcNow;
Trace.WriteLine("[Claim] sent");
return Outcome.Sent;
}
if (response.StatusCode == HttpStatusCode.Unauthorized)
{
Usage.UsageSync.TokenRefused();
return Outcome.TryAgain;
}
string error = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
Trace.WriteLine($"[Claim] refused: {(int)response.StatusCode} {(error.Length > 200 ? error[..200] : error)}");
return Usage.UsageSync.Classify(response.StatusCode, error) == Usage.UsageSync.Outcome.Throttled
? Outcome.TryAgain
: Outcome.Refused;
}
internal static JsonObject Fields(SupporterClaim claim, string installId)
{
JsonObject fields = new()
{
["discord"] = S(Cut(claim.Discord.Trim(), MaxDiscord)),
["method"] = S(claim.Method == PaidThrough.InstaPay ? "instapay" : "bmc"),
["amount"] = claim.Amount is { } amount
? new JsonObject { ["doubleValue"] = (double)amount }
: new JsonObject { ["nullValue"] = null },
["reference"] = S(Cut(claim.Reference.Trim(), MaxReference)),
["appVersion"] = S(Cut(Diagnostics.AppLog.AppVersion(), 40)),
["createdAt"] = new JsonObject { ["timestampValue"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture) },
["installId"] = S(installId),
};
string note = claim.Note.Trim();
if (note.Length > 0)
fields["note"] = S(Cut(note, MaxNote));
if (claim.Image is { Length: > 0 } image)
{
fields["image"] = S(Convert.ToBase64String(image));
fields["imageType"] = S("image/jpeg");
}
if (!string.IsNullOrWhiteSpace(claim.FileName))
fields["fileName"] = S(Cut(claim.FileName.Trim(), MaxFileName));
return fields;
}
private static JsonObject S(string value) => new() { ["stringValue"] = value };
private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;
}
