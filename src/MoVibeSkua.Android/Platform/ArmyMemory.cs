using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Core.Interfaces;
using MoVibeSkua.Android.Views;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
public static class ArmyMemory
{
private static readonly TimeSpan LowMemDelay = TimeSpan.FromSeconds(4);
private static readonly TimeSpan TrimDelay = TimeSpan.FromSeconds(10);
private static int _generation;
private static int _trimmedGeneration = -1;
private static double RamGB => DeviceProfile.Current.RamGB;
public static int MaxKeptPages
{
get
{
double ram = RamGB;
if (Army.IsFirst)
return ram > 0 && ram < 6 ? 6 : 12;
return ram switch { <= 0 => 5, < 8 => 3, < 12 => 5, _ => 8 };
}
}
public static bool PrepareBotPages => Army.IsFirst || RamGB >= 12;
public static void OnBackground()
{
Volatile.Write(ref _hidden, 1);
int generation = Interlocked.Increment(ref _generation);
if (ArmyGlobal.FreeHiddenGraphics && (!Army.IsFirst || OtherClientsRunning()))
_ = LowMemLaterAsync(generation);
if (!Army.IsFirst)
{
_ = TrimLaterAsync(generation);
if (ArmyShell.DetachEnabled)
_ = DetachLaterAsync(generation);
}
}
private static bool OtherClientsRunning()
{
try
{
return Army.RunningClients(global::Android.App.Application.Context).Keys.Any(slot => slot != 1);
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] client list failed: {ex.Message}");
return false;
}
}
public static void OnForeground()
{
Volatile.Write(ref _hidden, 0);
Interlocked.Increment(ref _generation);
Interlocked.Exchange(ref _lowMemSent, 0);
PostLowMem(false);
if (ArmyShell.Detached)
{
if (Dispatcher.UIThread.CheckAccess())
ArmyShell.Attach();
else
Dispatcher.UIThread.Post(() => ArmyShell.Attach());
}
if (Volatile.Read(ref _petsHidden) == 1)
_ = Task.Run(ShowOtherPets);
if (Skua.Flash.Ruffle.RuffleHost.SkipGearDownloads)
{
Skua.Flash.Ruffle.RuffleHost.SkipGearDownloads = false;
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} gear downloads on (skipped {Skua.Flash.Ruffle.RuffleHost.GearSkipped} so far)");
}
}
private static bool SkipGearWhenHidden => RamGB < 16;
private static async Task DetachLaterAsync(int generation)
{
try
{
await Task.Delay(ArmyShell.DetachDelay).ConfigureAwait(false);
if (generation != Volatile.Read(ref _generation))
return;
long before = GC.GetTotalMemory(false);
bool detached = await Dispatcher.UIThread.InvokeAsync(() =>
generation == Volatile.Read(ref _generation) && ArmyShell.Detach(), DispatcherPriority.Background);
if (!detached)
return;
await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
if (generation != Volatile.Read(ref _generation))
{
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} shell detached (back on screen before collection)");
return;
}
await Dispatcher.UIThread.InvokeAsync(SkiaSharp.SKGraphics.PurgeAllCaches, DispatcherPriority.Background);
GC.Collect(2, GCCollectionMode.Forced, blocking: true);
GC.WaitForPendingFinalizers();
GC.Collect(2, GCCollectionMode.Forced, blocking: true);
Java.Lang.JavaSystem.Gc();
long after = GC.GetTotalMemory(false);
var pss = Measure();
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} shell detached: managed {before / 1048576} → {after / 1048576} MB (PSS {pss.Pss} MB, Graphics {pss.Graphics} MB)");
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] detach failed: {ex.Message}");
}
}
private static readonly object _petsLock = new();
private static int _petsHidden;
private static bool HidePetsWhenHidden => RamGB < 16;
private static void HideOtherPets(int generation)
{
lock (_petsLock)
{
try
{
IFlashUtil? flash = Ioc.Default.GetService<IFlashUtil>();
if (flash is null || !flash.IsWorldLoaded || generation != Volatile.Read(ref _generation))
return;
if (flash.GetGameObject<bool>("world.hideOtherPets"))
return;
if (Volatile.Read(ref _petsHidden) == 1)
return;
flash.SetGameObject("world.hideOtherPets", true);
flash.CallGameFunction("world.hideAllPets", false);
Volatile.Write(ref _petsHidden, 1);
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} other players' pets hidden");
if (generation != Volatile.Read(ref _generation))
{
flash.SetGameObject("world.hideOtherPets", false);
flash.CallGameFunction("world.showAllPets", false);
Volatile.Write(ref _petsHidden, 0);
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} other players' pets shown (foreground race)");
}
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] hide pets failed: {ex.Message}");
}
}
}
private static void ShowOtherPets()
{
lock (_petsLock)
{
try
{
if (Volatile.Read(ref _petsHidden) == 0)
return;
IFlashUtil? flash = Ioc.Default.GetService<IFlashUtil>();
if (flash is null || !flash.IsWorldLoaded)
{
Volatile.Write(ref _petsHidden, 0);
return;
}
flash.SetGameObject("world.hideOtherPets", false);
flash.CallGameFunction("world.showAllPets", false);
Volatile.Write(ref _petsHidden, 0);
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} other players' pets shown");
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] show pets failed: {ex.Message}");
}
}
}
private static int _lowMemSent;
private static int _hidden;
public static void OnPageConnected()
{
try
{
if (Volatile.Read(ref _hidden) != 1 || Volatile.Read(ref _lowMemSent) != 1)
return;
if (PostLowMem(true))
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} lowmem re-sent after the game page reconnected");
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] lowmem re-send failed: {ex.Message}");
}
}
public static long? GpuResourceBytes => Army.IsFirst ? null : (RamGB < 16 ? 4L * 1024 * 1024 : 8L * 1024 * 1024);
private static bool PostLowMem(bool on) =>
CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()
?.PostCommand(on ? "{\"t\":\"lowmem\",\"v\":true}" : "{\"t\":\"lowmem\",\"v\":false}") == true;
private static bool PageConnected =>
CommunityToolkit.Mvvm.DependencyInjection.Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.Host.Control.IsConnected == true;
private const int LowMemTries = 24;
private static readonly TimeSpan LowMemRetry = TimeSpan.FromSeconds(5);
private static (long Graphics, long Pss) Measure()
{
try
{
var info = new global::Android.OS.Debug.MemoryInfo();
global::Android.OS.Debug.GetMemoryInfo(info);
static long Mb(string? kb) => long.TryParse(kb, out long v) ? v / 1024 : -1;
return (Mb(info.GetMemoryStat("summary.graphics")), Mb(info.GetMemoryStat("summary.total-pss")));
}
catch (Exception)
{
return (-1, -1);
}
}
private static async Task LowMemLaterAsync(int generation)
{
try
{
await Task.Delay(LowMemDelay).ConfigureAwait(false);
if (generation != Volatile.Read(ref _generation))
return;
if (SkipGearWhenHidden)
{
Skua.Flash.Ruffle.RuffleHost.SkipGearDownloads = true;
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} gear downloads off while hidden");
}
for (int attempt = 1; attempt <= LowMemTries; attempt++)
{
if (generation != Volatile.Read(ref _generation))
return;
if (HidePetsWhenHidden)
HideOtherPets(generation);
if (await LowMemAsync(generation).ConfigureAwait(false))
return;
if (attempt == 1)
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} game page not connected yet; lowmem retried every {LowMemRetry.TotalSeconds:0} s");
await Task.Delay(LowMemRetry).ConfigureAwait(false);
}
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} lowmem not sent: game page never connected while hidden");
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] lowmem failed: {ex.Message}");
}
}
private static async Task<bool> LowMemAsync(int generation)
{
if (generation != Volatile.Read(ref _generation))
return true;
if (Volatile.Read(ref _lowMemSent) != 0)
return true;
if (!PageConnected)
return false;
var before = Measure();
if (generation != Volatile.Read(ref _generation))
return true;
if (Interlocked.Exchange(ref _lowMemSent, 1) != 0)
return true;
if (generation != Volatile.Read(ref _generation))
{
Interlocked.Exchange(ref _lowMemSent, 0);
return true;
}
if (!PostLowMem(true))
{
Interlocked.Exchange(ref _lowMemSent, 0);
return false;
}
if (generation != Volatile.Read(ref _generation))
{
Interlocked.Exchange(ref _lowMemSent, 0);
PostLowMem(false);
return true;
}
await Task.Delay(TimeSpan.FromSeconds(6)).ConfigureAwait(false);
if (generation != Volatile.Read(ref _generation))
return true;
var after = Measure();
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} lowmem: Graphics {before.Graphics}→{after.Graphics} MB, PSS {before.Pss}→{after.Pss} MB");
return true;
}
private static async Task TrimLaterAsync(int generation)
{
try
{
await Task.Delay(TrimDelay).ConfigureAwait(false);
if (generation != Volatile.Read(ref _generation) || generation == _trimmedGeneration)
return;
_trimmedGeneration = generation;
long before = GC.GetTotalMemory(false);
await Dispatcher.UIThread.InvokeAsync(() =>
{
if (generation != Volatile.Read(ref _generation))
return;
MobileShellView.Instance?.PurgeTransientViews();
SkiaSharp.SKGraphics.PurgeAllCaches();
}, DispatcherPriority.Background);
if (generation != Volatile.Read(ref _generation))
return;
Ioc.Default.GetService<Skua.Flash.Ruffle.RuffleFlashUtil>()?.TrimCaches();
GC.Collect(2, GCCollectionMode.Forced, blocking: true);
GC.WaitForPendingFinalizers();
Java.Lang.JavaSystem.Gc();
long after = GC.GetTotalMemory(false);
Trace.WriteLine($"[ArmyMemory] client {Army.Slot} trimmed in background: managed {before / 1048576} → {after / 1048576} MB");
}
catch (Exception ex)
{
Trace.WriteLine($"[ArmyMemory] trim failed: {ex.Message}");
}
}
}
