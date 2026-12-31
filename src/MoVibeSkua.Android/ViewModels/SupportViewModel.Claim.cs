using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoVibeSkua.Android.Claims;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class SupportViewModel
{
public const string CouldNotRead = "Could not read the screenshot, please type the reference number.";
public const string ClaimSentText = "Claim sent. Arglax will reach you on Discord.";
public IReadOnlyList<string> PaidThroughOptions { get; } = new[] { "Buy me a coffee", "InstaPay / MariBank" };
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSendClaim))]
[NotifyCanExecuteChangedFor(nameof(SendClaimCommand))]
private string _claimDiscord = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSendClaim))]
[NotifyCanExecuteChangedFor(nameof(SendClaimCommand))]
private int _paidThroughIndex = -1;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSendClaim), nameof(AmountProblem), nameof(HasAmountProblem))]
[NotifyCanExecuteChangedFor(nameof(SendClaimCommand))]
private string _claimAmount = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSendClaim))]
[NotifyCanExecuteChangedFor(nameof(SendClaimCommand))]
private string _claimReference = string.Empty;
[ObservableProperty]
private string _claimNote = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSendClaim))]
[NotifyCanExecuteChangedFor(nameof(SendClaimCommand))]
private bool _hasAttachment;
[ObservableProperty]
private string _attachmentText = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(HasAttachmentStatus))]
private string _attachmentStatus = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSendClaim), nameof(SendClaimText))]
[NotifyCanExecuteChangedFor(nameof(SendClaimCommand), nameof(AttachScreenshotCommand))]
private bool _claimBusy;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(HasClaimStatus), nameof(ClaimStatusNeutral))]
private string _claimStatus = string.Empty;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(SendClaimText), nameof(ClaimStatusNeutral))]
private bool _claimFailed;
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(ClaimStatusNeutral))]
private bool _claimSucceeded;
public bool HasAttachmentStatus => AttachmentStatus.Length > 0;
public bool HasClaimStatus => ClaimStatus.Length > 0;
public bool ClaimStatusNeutral => HasClaimStatus && !ClaimFailed && !ClaimSucceeded;
public string SendClaimText => ClaimBusy ? "Sending..." : ClaimFailed ? "Try again" : "Send claim";
public string AmountProblem => ClaimAmount.Trim().Length > 0 && ParseAmount(ClaimAmount) is null
? "Type the amount as a number, like 150 or 2.50."
: string.Empty;
public bool HasAmountProblem => AmountProblem.Length > 0;
public bool CanSendClaim =>
!ClaimBusy
&& ClaimDiscord.Trim().Length >= 2
&& PaidThroughIndex >= 0
&& (ClaimReference.Trim().Length > 0 || HasAttachment)
&& !HasAmountProblem;
private byte[]? _attachmentJpeg;
private string? _attachmentPdfName;
private string _claimId = NewClaimId();
private static string NewClaimId() => "c" + Guid.NewGuid().ToString("N");
[RelayCommand(CanExecute = nameof(CanAttach))]
private async Task AttachScreenshot(IStorageProvider? storage)
{
if (storage is null || !storage.CanOpen)
{
AttachmentStatus = "This phone cannot open a file picker here. Type the reference number instead.";
return;
}
IReadOnlyList<IStorageFile> picked = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
{
AllowMultiple = false,
Title = "Choose your payment screenshot",
FileTypeFilter = new[]
{
new FilePickerFileType("Image or PDF")
{
MimeTypes = new[] { "image/*", "application/pdf" },
Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp", "*.pdf" },
},
},
});
if (picked.Count == 0)
return;
Usage.UsageTracker.Feature("supportClaimAttach");
await ReadAttachmentAsync(picked[0]);
}
private bool CanAttach() => !ClaimBusy;
private async Task ReadAttachmentAsync(IStorageFile file)
{
ClearAttachment();
string name = Path.GetFileName((file.Name ?? string.Empty).Replace((char)92, '/'));
if (name.Length == 0)
name = "screenshot";
AttachmentStatus = "Reading the screenshot...";
byte[] data;
try
{
await using Stream input = await file.OpenReadAsync();
using MemoryStream copy = new();
byte[] buffer = new byte[81920];
int read;
while ((read = await input.ReadAsync(buffer)) > 0)
{
copy.Write(buffer, 0, read);
if (copy.Length > ScreenshotReader.MaxInputBytes)
{
AttachmentStatus = "That file is too big (over 25 MB). Pick a screenshot instead.";
return;
}
}
data = copy.ToArray();
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or Java.Lang.Exception)
{
System.Diagnostics.Trace.WriteLine($"[Claim] could not open the picked file: {ex.GetType().Name}");
AttachmentStatus = "Could not open that file. Try another one, or type the reference number.";
return;
}
if (IsPdf(name, data))
{
_attachmentPdfName = name;
HasAttachment = true;
AttachmentText = "Attached: " + name;
AttachmentStatus = "PDFs are not uploaded, only their file name is sent. Please type the reference number.";
return;
}
(byte[]? jpeg, string? text, bool isImage) = await Task.Run(async () =>
{
using global::Android.Graphics.Bitmap? bitmap = ScreenshotReader.Decode(data);
if (bitmap is null)
return ((byte[]?)null, (string?)null, false);
string? found = await ScreenshotReader.ReadTextAsync(bitmap);
byte[]? upload = ScreenshotReader.UploadCopy(bitmap);
bitmap.Recycle();
return (upload, found, true);
});
if (!isImage)
{
AttachmentStatus = "That file is not a picture or a PDF. Pick your payment screenshot.";
return;
}
if (jpeg is null)
{
AttachmentStatus = "That picture is too big to send. Crop it, or type the reference number.";
return;
}
_attachmentJpeg = jpeg;
HasAttachment = true;
AttachmentText = $"Attached: {name} ({Math.Max(1, jpeg.Length / 1024)} KB)";
ParsedPayment parsed = ReferenceParser.Parse(text);
if (text is null || parsed.Reference is null)
{
AttachmentStatus = CouldNotRead;
return;
}
ClaimReference = parsed.Reference;
string message = "Found the reference number on your screenshot";
if (parsed.Amount is { } amount && ClaimAmount.Trim().Length == 0)
{
ClaimAmount = amount.ToString("0.##", CultureInfo.InvariantCulture);
message += " and the amount";
}
AttachmentStatus = message + ". Check that it is right; you can change it.";
}
[RelayCommand]
private void RemoveAttachment()
{
ClearAttachment();
AttachmentStatus = string.Empty;
}
private void ClearAttachment()
{
_attachmentJpeg = null;
_attachmentPdfName = null;
HasAttachment = false;
AttachmentText = string.Empty;
}
private static bool IsPdf(string name, byte[] data) =>
name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
|| (data.Length >= 4 && data[0] == (byte)'%' && data[1] == (byte)'P' && data[2] == (byte)'D' && data[3] == (byte)'F');
private static decimal? ParseAmount(string raw)
{
string cleaned = new(raw.Where(c => char.IsAsciiDigit(c) || c == '.').ToArray());
if (cleaned.Length == 0 || raw.Any(c => char.IsLetter(c) && c != 'P' && c != 'p' && c != 'H' && c != 'h'))
return null;
return decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value)
&& value > 0 && value <= 1_000_000
? value
: null;
}
[RelayCommand(CanExecute = nameof(CanSendClaim))]
private async Task SendClaim()
{
TimeSpan wait = SupporterClaims.Wait;
if (wait > TimeSpan.Zero)
{
ClaimFailed = false;
ClaimSucceeded = false;
ClaimStatus = $"You just sent a claim. Please wait {Math.Ceiling(wait.TotalSeconds):0} seconds before sending another.";
return;
}
SupporterClaim claim = new(
ClaimDiscord.Trim(),
PaidThroughIndex == 1 ? PaidThrough.InstaPay : PaidThrough.BuyMeACoffee,
ParseAmount(ClaimAmount),
ClaimReference.Trim(),
ClaimNote.Trim(),
_attachmentJpeg,
_attachmentPdfName);
Usage.UsageTracker.Feature("supportClaimSend");
ClaimBusy = true;
ClaimFailed = false;
ClaimSucceeded = false;
ClaimStatus = "Sending your claim...";
SupporterClaims.Outcome outcome = await Task.Run(() => SupporterClaims.SendAsync(claim, _claimId));
ClaimBusy = false;
switch (outcome)
{
case SupporterClaims.Outcome.Sent:
Usage.UsageTracker.Feature("supportClaimSent");
ClaimFailed = false;
ClaimSucceeded = true;
ClaimStatus = ClaimSentText;
_claimId = NewClaimId();
ClaimAmount = string.Empty;
ClaimReference = string.Empty;
ClaimNote = string.Empty;
ClearAttachment();
AttachmentStatus = string.Empty;
break;
case SupporterClaims.Outcome.NotConfigured:
ClaimFailed = true;
ClaimStatus = "This copy of MVS cannot send claims. Message Arglax on the MVS Discord instead.";
break;
case SupporterClaims.Outcome.Refused:
ClaimFailed = true;
ClaimStatus = "The claim was not accepted. Check what you typed and try again, or message Arglax on the MVS Discord.";
break;
default:
ClaimFailed = true;
ClaimStatus = "Could not send the claim. Check your internet connection, then tap Try again.";
break;
}
}
[RelayCommand]
private void ShowInstaPayQr()
{
Usage.UsageTracker.Feature("supportInstaPayQr");
InstaPayQrRequested?.Invoke();
}
public event Action? InstaPayQrRequested;
}
