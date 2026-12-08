using System;
using System.Diagnostics;
using Android.Content;
using Android.Media;
using CommunityToolkit.Mvvm.DependencyInjection;
using Skua.Flash.Ruffle;
namespace MoVibeSkua.Android.Services;
public sealed class AudioFocusWatcher : Java.Lang.Object, AudioManager.IOnAudioFocusChangeListener
{
private static AudioFocusWatcher? _instance;
private readonly AudioManager _audio;
private readonly Context _appContext;
private AudioFocusRequestClass? _focusRequest;
private bool _hasFocus;
private bool _callMuted;
private bool _focusMuted;
private AudioFocusWatcher(Context appContext, AudioManager audio)
{
_appContext = appContext;
_audio = audio;
RegisterModeListener();
CheckCallMode();
}
public static void Start(Context context)
{
if (_instance is not null)
return;
Context app = context.ApplicationContext ?? context;
if (app.GetSystemService(Context.AudioService) is not AudioManager am)
return;
_instance = new AudioFocusWatcher(app, am);
}
public static void OnForegroundChanged(bool foreground)
{
_instance?.HandleForeground(foreground);
}
public static void SyncToPage()
{
if (_instance is not { } w)
return;
w.CheckCallMode();
w.PostReason("call", w._callMuted);
w.PostReason("focus", w._focusMuted);
}
private void RegisterModeListener()
{
if (!OperatingSystem.IsAndroidVersionAtLeast(31))
return;
try
{
_audio.AddOnModeChangedListener(_appContext.MainExecutor!, new ModeChangedListener(this));
}
catch (Exception ex)
{
Trace.WriteLine($"[AudioFocus] AddOnModeChangedListener failed: {ex.Message}");
}
}
private void HandleForeground(bool foreground)
{
CheckCallMode();
if (foreground)
TryAcquirePoliteFocus();
else
ReleaseFocus();
}
private void TryAcquirePoliteFocus()
{
try
{
if (_callMuted)
return;
if (!_hasFocus && _audio.IsMusicActive)
return;
if (_hasFocus)
{
if (_focusMuted)
{
_focusMuted = false;
PostReason("focus", false);
}
return;
}
AudioAttributes attrs = new AudioAttributes.Builder()!
.SetUsage(AudioUsageKind.Game)!
.SetContentType(AudioContentType.Sonification)!
.Build()!;
_focusRequest ??= new AudioFocusRequestClass.Builder(AudioFocus.Gain)!
.SetAudioAttributes(attrs)!
.SetWillPauseWhenDucked(false)!
.SetAcceptsDelayedFocusGain(true)!
.SetOnAudioFocusChangeListener(this)!
.Build()!;
AudioFocusRequest res = _audio.RequestAudioFocus(_focusRequest);
_hasFocus = res == AudioFocusRequest.Granted;
if (_hasFocus && _focusMuted)
{
_focusMuted = false;
PostReason("focus", false);
}
}
catch (Exception ex)
{
Trace.WriteLine($"[AudioFocus] Request failed: {ex.Message}");
}
}
private void ReleaseFocus()
{
try
{
if (_hasFocus && _focusRequest is not null)
_audio.AbandonAudioFocusRequest(_focusRequest);
}
catch { }
_hasFocus = false;
if (_focusMuted)
{
_focusMuted = false;
PostReason("focus", false);
}
}
private void CheckCallMode()
{
try
{
Mode mode = _audio.Mode;
UpdateCallMode(mode);
}
catch { }
}
private void UpdateCallMode(Mode mode)
{
bool inCall = mode is Mode.Ringtone or Mode.InCall or Mode.InCommunication;
if (inCall == _callMuted)
return;
_callMuted = inCall;
PostReason("call", inCall);
}
public void OnAudioFocusChange(AudioFocus focusChange)
{
CheckCallMode();
switch (focusChange)
{
case AudioFocus.Gain:
_hasFocus = true;
if (_focusMuted)
{
_focusMuted = false;
PostReason("focus", false);
}
break;
case AudioFocus.Loss:
_hasFocus = false;
if (!_focusMuted)
{
_focusMuted = true;
PostReason("focus", true);
}
break;
case AudioFocus.LossTransient:
case AudioFocus.LossTransientCanDuck:
if (!_focusMuted)
{
_focusMuted = true;
PostReason("focus", true);
}
break;
}
}
private void PostReason(string reason, bool on)
{
string json = $"{{\"t\":\"audioMute\",\"reason\":\"{reason}\",\"on\":{(on ? "true" : "false")}}}";
Ioc.Default.GetService<RuffleFlashUtil>()?.PostCommand(json);
}
private sealed class ModeChangedListener : Java.Lang.Object, AudioManager.IOnModeChangedListener
{
private readonly AudioFocusWatcher _watcher;
public ModeChangedListener(AudioFocusWatcher watcher) => _watcher = watcher;
public void OnModeChanged(int mode) => _watcher.UpdateCallMode((Mode)mode);
}
}
