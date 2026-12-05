using System;
namespace MoVibeSkua.Android.Diagnostics;
public static class CrashReasons
{
private const string WhyReport =
"Sent: what went wrong and where, your phone model and country, and MVS's recent activity. Nothing personal. " +
"It helps fix the problem in an update. Turn this off on the Support page.";
public static string Explain(string kind, string error, string script)
{
error ??= string.Empty;
string ran = string.IsNullOrWhiteSpace(script) ? string.Empty : $" “{script}” was running, but it did not cause this.";
string what;
if (kind == "engine")
{
what = "What happened: the game stopped working and was restarted. " +
"It is not your account and not a script's mistake." + ran + " " +
"If it keeps happening, try a private room, Bot only mode, or fewer army clients.";
}
else if (Has(error, "closed by Android for memory"))
{
what = "What happened: the phone ran out of memory and Android closed MVS. It is not a script's mistake. " +
"Closing other apps, fewer army clients, Bot only mode or lower graphics leave more room.";
}
else if (Has(error, "not responding"))
{
what = "What happened: MVS stopped answering touches and Android closed it. That is a fault in the app, not in a script.";
}
else if (Has(error, "native crash"))
{
what = "What happened: part of Android that MVS depends on crashed. " +
"Updating Android System WebView in the Play Store often fixes it.";
}
else if (Has(error, "kept running after a screen-reader error"))
{
what = "What happened: an accessibility app tripped over a button. Nothing was lost.";
}
else if (Has(error, "kept running after an error"))
{
what = "What happened: something on screen failed inside the app, and MVS kept running instead of closing. " +
"It is a fault in the app, not in a script." + ran + " If something looks stuck, reopen the page or restart MVS.";
}
else if (Has(error, "Script could not start") || Has(error, "Script stopped"))
{
what = "What happened: the script ran into something MVS could not do. The script itself is fine; the fault is on MVS's side.";
}
else if (kind == "crash")
{
what = "What happened: a fault in the app itself closed MVS. It is not a script's mistake." + ran;
}
else
{
what = "What happened: something failed inside the app in the background. MVS kept running; it is not a script's mistake.";
}
string detail = Short(error);
return detail.Length > 0 ? $"{what}\n\nError: {detail}\n\n{WhyReport}" : $"{what}\n\n{WhyReport}";
}
private static bool Has(string text, string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);
private static string Short(string error)
{
string line = error.Split('\n')[0].Trim();
return line.Length > 160 ? line[..160] + "…" : line;
}
}
