using System;
using System.Threading.Tasks;
using Android.OS;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Flash.Ruffle;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Platform;
public static class MvsLook
{
public const string Recommended = "recommended";
public const string Stock = "stock";
public static void Apply(string preset)
{
RuffleFlashUtil? flash = Ioc.Default.GetService<RuffleFlashUtil>();
if (flash is null)
{
Trace.WriteLine("[MvsLook] no game page to apply " + preset);
Toast(CouldNotApply);
return;
}
_ = Task.Run(() =>
{
string? answer = null;
try
{
answer = flash.Call("mvsUiPreset", preset);
}
catch (Exception ex)
{
Trace.WriteLine($"[MvsLook] mvsUiPreset({preset}): {ex.Message}");
}
switch (answer)
{
case "applied":
Toast(preset == Recommended ? "Recommended settings are on." : "Stock game UI is on.");
break;
case "pending":
Toast("Saved. It applies when the game loads.");
break;
default:
Trace.WriteLine($"[MvsLook] mvsUiPreset({preset}) answered \"{answer ?? "nothing"}\"");
Toast(CouldNotApply);
break;
}
});
}
private const string CouldNotApply = "Could not apply. Reopen the game and try again.";
private static void Toast(string message)
{
new Handler(Looper.MainLooper!).Post(() =>
global::Android.Widget.Toast.MakeText(global::Android.App.Application.Context, message, global::Android.Widget.ToastLength.Short)?.Show());
}
}
