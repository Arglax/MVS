using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Android.Gms.Tasks;
using Android.Graphics;
using Xamarin.Google.MLKit.Vision.Common;
using Xamarin.Google.MLKit.Vision.Text;
using Xamarin.Google.MLKit.Vision.Text.Latin;
namespace MoVibeSkua.Android.Claims;
public static class ScreenshotReader
{
public const int MaxInputBytes = 25 * 1024 * 1024;
public const int UploadLongSide = 1280;
public const int UploadMaxBytes = 600 * 1024;
private const int OcrLongSide = 2400;
public static Bitmap? Decode(byte[] data)
{
BitmapFactory.Options bounds = new() { InJustDecodeBounds = true };
BitmapFactory.DecodeByteArray(data, 0, data.Length, bounds);
if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0)
return null;
int sample = 1;
while (Math.Max(bounds.OutWidth, bounds.OutHeight) / (sample * 2) >= OcrLongSide)
sample *= 2;
BitmapFactory.Options options = new() { InSampleSize = sample, InPreferredConfig = Bitmap.Config.Argb8888 };
return BitmapFactory.DecodeByteArray(data, 0, data.Length, options);
}
public static async Task<string?> ReadTextAsync(Bitmap bitmap)
{
try
{
using ITextRecognizer recognizer = TextRecognition.GetClient(TextRecognizerOptions.DefaultOptions);
InputImage image = InputImage.FromBitmap(bitmap, 0);
Java.Lang.Object? result = await Await(recognizer.Process(image)).ConfigureAwait(false);
if (result is not Text text)
return null;
StringBuilder all = new();
foreach (Text.TextBlock block in text.TextBlocks)
all.Append(block.Text).Append('\n');
return all.ToString();
}
catch (Exception ex)
{
Trace.WriteLine($"[Claim] text reader unavailable: {ex.GetType().Name}: {ex.Message}");
return null;
}
}
public static byte[]? UploadCopy(Bitmap source)
{
int width = source.Width, height = source.Height;
double scale = Math.Min(1.0, (double)UploadLongSide / Math.Max(width, height));
for (int round = 0; round < 6; round++)
{
int w = Math.Max(1, (int)Math.Round(width * scale));
int h = Math.Max(1, (int)Math.Round(height * scale));
Bitmap scaled = w == width && h == height ? source : Bitmap.CreateScaledBitmap(source, w, h, true);
try
{
foreach (int quality in new[] { 85, 75, 65, 55, 45 })
{
using MemoryStream output = new();
scaled.Compress(Bitmap.CompressFormat.Jpeg!, quality, output);
if (output.Length <= UploadMaxBytes)
return output.ToArray();
}
}
finally
{
if (!ReferenceEquals(scaled, source))
scaled.Recycle();
}
scale *= 0.8;
}
return null;
}
private static Task<Java.Lang.Object?> Await(global::Android.Gms.Tasks.Task task)
{
TaskListener listener = new();
task.AddOnSuccessListener(listener);
task.AddOnFailureListener(listener);
return listener.Result;
}
private sealed class TaskListener : Java.Lang.Object, IOnSuccessListener, IOnFailureListener
{
private readonly TaskCompletionSource<Java.Lang.Object?> _done = new(TaskCreationOptions.RunContinuationsAsynchronously);
public Task<Java.Lang.Object?> Result => _done.Task;
public void OnSuccess(Java.Lang.Object? result) => _done.TrySetResult(result);
public void OnFailure(Java.Lang.Exception e) => _done.TrySetException(new InvalidOperationException(e.Message ?? "text reader failed"));
}
}
