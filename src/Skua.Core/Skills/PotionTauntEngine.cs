using System;
using System.Collections.Generic;
using System.Linq;
namespace Skua.Core.Skills;
public enum UltraTauntPreset
{
Off,
FocusLoop,
ChampionDrakath,
UltraWarden,
UltraAvatarTyndarius,
UltraNulgath,
UltraEzrajal,
CustomHp
}
public sealed record PotionTauntConfig(
UltraTauntPreset Preset,
IReadOnlyList<int> CustomHpThresholds,
bool AutoUseCombatPotion,
int PotionIntervalMs = 1000);
public sealed record CombatSnapshot(
bool PlayerAlive,
bool HasTarget,
string TargetName,
int TargetHp,
int TargetMaxHp,
bool TargetHasFocus,
float TargetFocusSecondsRemaining,
bool Slot5Ready,
long NowMs);
public sealed record EngineDecision(
bool CastSlot5,
bool PauseClassSkills,
string StatusLine,
string? LogEvent);
public sealed class PotionTauntEngine
{
private static readonly int[] DrakathBands = [90, 80, 70, 60, 50, 40, 30, 20, 10];
private static readonly int[] WardenBands = [95, 90, 85, 80, 75, 70, 65, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 5];
private const double ThresholdWiggle = 1.5;
private const long ThresholdRetryWindowMs = 3500;
private const long ThresholdCooldownMs = 1200;
private const float FocusRefreshSeconds = 1.0f;
private const long FocusRecentCastMs = 5000;
private const long MaxFocusWaitPauseMs = 3000;
private string _lastTargetName = string.Empty;
private double _prevPct = double.NaN;
private int _lastFiredBand = int.MaxValue;
private readonly HashSet<int> _seenBands = new();
private long _lastTriggerAtMs;
private long _retryUntilMs;
private int _activeRetryBand;
private long _lastPotionCastMs;
private long _lastFocusCastMs;
private long _focusWaitStartMs;
private UltraTauntPreset? _bandsPreset;
private IReadOnlyList<int> _presetBands = Array.Empty<int>();
public static string? PresetBossName(UltraTauntPreset preset) => preset switch
{
UltraTauntPreset.ChampionDrakath => "Champion Drakath",
UltraTauntPreset.UltraWarden => "Ultra Warden",
UltraTauntPreset.UltraAvatarTyndarius => "Ultra Avatar Tyndarius",
UltraTauntPreset.UltraNulgath => "Nulgath the Archfiend",
UltraTauntPreset.UltraEzrajal => "Ultra Ezrajal",
_ => null
};
public static IReadOnlyList<int> PresetBands(UltraTauntPreset preset)
{
if (UltraPubData.TryGetBoss(PresetBossName(preset), out UltraBossInfo? boss) && boss!.HpBands.Count > 0)
return boss.HpBands;
return preset switch
{
UltraTauntPreset.ChampionDrakath => DrakathBands,
UltraTauntPreset.UltraWarden => WardenBands,
_ => Array.Empty<int>()
};
}
public static bool PresetHasCounterAttack(UltraTauntPreset preset)
{
if (UltraPubData.TryGetBoss(PresetBossName(preset), out UltraBossInfo? boss))
return boss!.HasCounterAttack;
return preset == UltraTauntPreset.UltraEzrajal;
}
public static IReadOnlyList<int> ParseHpThresholds(string? text)
{
if (string.IsNullOrWhiteSpace(text))
return Array.Empty<int>();
SortedSet<int> values = new();
foreach (string part in text.Split([',', ' ', ';', '|'], StringSplitOptions.RemoveEmptyEntries))
{
string cleaned = part.Trim().TrimEnd('%');
if (int.TryParse(cleaned, out int pct) && pct is >= 1 and <= 99)
values.Add(pct);
}
return values.OrderByDescending(v => v).ToArray();
}
public void Reset()
{
_lastTargetName = string.Empty;
_prevPct = double.NaN;
_lastFiredBand = int.MaxValue;
_seenBands.Clear();
_lastTriggerAtMs = 0;
_retryUntilMs = 0;
_activeRetryBand = 0;
_lastPotionCastMs = 0;
_lastFocusCastMs = 0;
_focusWaitStartMs = 0;
}
public EngineDecision Step(PotionTauntConfig config, CombatSnapshot s)
{
if (!s.PlayerAlive)
return new(false, false, "Waiting for respawn...", null);
if (!s.HasTarget || s.TargetHp <= 0 || s.TargetMaxHp <= 0)
{
if (!double.IsNaN(_prevPct) || _seenBands.Count > 0 || _lastFiredBand != int.MaxValue || _retryUntilMs > 0)
ResetTargetTracking();
return new(false, false, "Waiting for live target...", null);
}
if (!string.Equals(_lastTargetName, s.TargetName, StringComparison.OrdinalIgnoreCase))
{
ResetTargetTracking();
_lastTargetName = s.TargetName;
}
double nowPct = s.TargetHp * 100.0 / s.TargetMaxHp;
if (_prevPct < 90.0 && nowPct > 96.0)
ResetTargetTracking();
EngineDecision decision = config.Preset switch
{
UltraTauntPreset.Off => StepPotionOnly(config, s, nowPct),
UltraTauntPreset.FocusLoop => StepFocusLoop(s, nowPct),
UltraTauntPreset.ChampionDrakath or UltraTauntPreset.UltraWarden or UltraTauntPreset.UltraAvatarTyndarius
or UltraTauntPreset.UltraNulgath or UltraTauntPreset.UltraEzrajal
=> StepBossPreset(config.Preset, s, nowPct),
UltraTauntPreset.CustomHp
=> StepThresholds(config.CustomHpThresholds, s, nowPct, monotonicOnly: false),
_ => new(false, false, "Idle", null)
};
_prevPct = nowPct;
return decision;
}
private EngineDecision StepBossPreset(UltraTauntPreset preset, CombatSnapshot s, double nowPct)
{
IReadOnlyList<int> bands = BandsFor(preset);
return bands.Count > 0
? StepThresholds(bands, s, nowPct, monotonicOnly: preset == UltraTauntPreset.ChampionDrakath)
: StepFocusLoop(s, nowPct);
}
private IReadOnlyList<int> BandsFor(UltraTauntPreset preset)
{
if (_bandsPreset != preset)
{
_presetBands = PresetBands(preset);
_bandsPreset = preset;
}
return _presetBands;
}
public bool NeedsFocusState(PotionTauntConfig config, CombatSnapshot s)
{
if (!s.PlayerAlive || !s.HasTarget || s.TargetHp <= 0 || s.TargetMaxHp <= 0)
return false;
switch (config.Preset)
{
case UltraTauntPreset.FocusLoop:
return true;
case UltraTauntPreset.ChampionDrakath or UltraTauntPreset.UltraWarden or UltraTauntPreset.UltraAvatarTyndarius
or UltraTauntPreset.UltraNulgath or UltraTauntPreset.UltraEzrajal:
IReadOnlyList<int> bands = BandsFor(config.Preset);
return bands.Count == 0
|| ThresholdsNeedFocus(bands, s, monotonicOnly: config.Preset == UltraTauntPreset.ChampionDrakath);
case UltraTauntPreset.CustomHp:
return ThresholdsNeedFocus(config.CustomHpThresholds, s, monotonicOnly: false);
default:
return false;
}
}
public bool NeedsSlot5State(PotionTauntConfig config, CombatSnapshot s)
{
if (NeedsFocusState(config, s))
return true;
if (!s.PlayerAlive || !s.HasTarget || s.TargetHp <= 0 || s.TargetMaxHp <= 0)
return false;
return config.Preset == UltraTauntPreset.Off && config.AutoUseCombatPotion
&& s.NowMs - _lastPotionCastMs >= Math.Max(300, config.PotionIntervalMs);
}
private bool ThresholdsNeedFocus(IReadOnlyList<int> thresholds, CombatSnapshot s, bool monotonicOnly)
{
if (thresholds.Count == 0)
return false;
if (!string.Equals(_lastTargetName, s.TargetName, StringComparison.OrdinalIgnoreCase))
return false;
double nowPct = s.TargetHp * 100.0 / s.TargetMaxHp;
if (_prevPct < 90.0 && nowPct > 96.0)
return false;
if (_retryUntilMs > 0)
return true;
bool cooledDown = _lastTriggerAtMs == 0 || (s.NowMs - _lastTriggerAtMs) >= ThresholdCooldownMs;
if (!cooledDown)
return false;
foreach (int band in thresholds)
{
if (monotonicOnly && band >= _lastFiredBand)
continue;
if (!monotonicOnly && _seenBands.Contains(band))
continue;
double hi = band + ThresholdWiggle;
double lo = band - ThresholdWiggle;
bool crossedZone = _prevPct > hi && nowPct >= lo && nowPct <= hi;
bool droppedPast = _prevPct > band && nowPct <= band;
if (crossedZone || droppedPast)
return true;
}
return false;
}
private void ResetTargetTracking()
{
_prevPct = double.NaN;
_lastFiredBand = int.MaxValue;
_seenBands.Clear();
_lastTriggerAtMs = 0;
_retryUntilMs = 0;
_activeRetryBand = 0;
_lastFocusCastMs = 0;
_focusWaitStartMs = 0;
}
private EngineDecision StepPotionOnly(PotionTauntConfig config, CombatSnapshot s, double nowPct)
{
if (!config.AutoUseCombatPotion)
return new(false, false, $"{s.TargetName} ({nowPct:0.0}%)", null);
if (!s.Slot5Ready || s.NowMs - _lastPotionCastMs < Math.Max(300, config.PotionIntervalMs))
return new(false, false, $"Auto Potion armed · {s.TargetName} ({nowPct:0.0}%)", null);
_lastPotionCastMs = s.NowMs;
return new(true, false, $"Using combat potion on {s.TargetName} ({nowPct:0.0}%)", $"[UltraAssist] Used slot 5 potion on {s.TargetName}");
}
private EngineDecision StepFocusLoop(CombatSnapshot s, double nowPct)
{
bool needsTaunt = !s.TargetHasFocus || s.TargetFocusSecondsRemaining < FocusRefreshSeconds;
if (!needsTaunt)
{
_focusWaitStartMs = 0;
return new(false, false, $"Focus active ({s.TargetFocusSecondsRemaining:0.0}s) · {s.TargetName} ({nowPct:0.0}%)", null);
}
if (!s.Slot5Ready)
{
if (_focusWaitStartMs == 0)
_focusWaitStartMs = s.NowMs;
bool castRecently = _lastFocusCastMs != 0 && s.NowMs - _lastFocusCastMs < FocusRecentCastMs;
bool pause = !castRecently && s.NowMs - _focusWaitStartMs < MaxFocusWaitPauseMs;
return new(false, pause, $"Waiting for Enrage CD · {s.TargetName} ({nowPct:0.0}%)", null);
}
_focusWaitStartMs = 0;
_lastFocusCastMs = s.NowMs;
return new(true, true, $"Taunting {s.TargetName} ({nowPct:0.0}%)", $"[UltraAssist] Taunt (Focus loop) on {s.TargetName} at {nowPct:0.0}%");
}
private const int DrakathLeadHpHigh = 200_000;
private const int DrakathLeadHpLow = 100_000;
private const int DrakathLowHpFrom = 8_000_000;
internal static int DrakathLeadHp(int bossHp) => bossHp <= DrakathLowHpFrom ? DrakathLeadHpLow : DrakathLeadHpHigh;
private static double LeadPct(bool drakath, CombatSnapshot s)
{
if (!drakath || s.TargetMaxHp <= 0)
return ThresholdWiggle;
return Math.Min(ThresholdWiggle, DrakathLeadHp(s.TargetHp) * 100.0 / s.TargetMaxHp);
}
private EngineDecision StepThresholds(IReadOnlyList<int> thresholds, CombatSnapshot s, double nowPct, bool monotonicOnly)
{
if (thresholds.Count == 0)
return new(false, false, $"No HP thresholds set · {s.TargetName} ({nowPct:0.0}%)", null);
if (_retryUntilMs > 0)
{
if (s.TargetHasFocus)
{
_retryUntilMs = 0;
return new(false, false, $"Taunted at {_activeRetryBand}% · {s.TargetName} ({nowPct:0.0}%)", null);
}
if (s.NowMs < _retryUntilMs)
{
if (!s.Slot5Ready)
return new(false, true, $"Retrying {_activeRetryBand}% taunt (CD)...", null);
return new(true, true, $"Taunting {_activeRetryBand}% · {s.TargetName} ({nowPct:0.0}%)", null);
}
_retryUntilMs = 0;
}
bool cooledDown = _lastTriggerAtMs == 0 || (s.NowMs - _lastTriggerAtMs) >= ThresholdCooldownMs;
if (cooledDown)
{
foreach (int band in thresholds)
{
if (monotonicOnly && band >= _lastFiredBand)
continue;
if (!monotonicOnly && _seenBands.Contains(band))
continue;
double hi = band + LeadPct(monotonicOnly, s);
double lo = band - ThresholdWiggle;
bool crossedZone = _prevPct > hi && nowPct >= lo && nowPct <= hi;
bool droppedPast = _prevPct > band && nowPct <= band;
if (!crossedZone && !droppedPast)
continue;
_lastFiredBand = Math.Min(_lastFiredBand, band);
_seenBands.Add(band);
_lastTriggerAtMs = s.NowMs;
_activeRetryBand = band;
_retryUntilMs = s.TargetHasFocus ? 0 : s.NowMs + ThresholdRetryWindowMs;
if (!s.TargetHasFocus)
{
return new(s.Slot5Ready, true,
$"Triggering {band}% taunt on {s.TargetName} ({nowPct:0.0}%)",
$"[UltraAssist] {band}% HP taunt on {s.TargetName} ({nowPct:0.0}%)");
}
break;
}
}
int next = thresholds.FirstOrDefault(b => (monotonicOnly ? b < _lastFiredBand : !_seenBands.Contains(b)) && b < nowPct + ThresholdWiggle);
string nextLabel = next > 0
? (monotonicOnly ? $"next {next}% (lead {DrakathLeadHp(s.TargetHp) / 1000}k HP)" : $"next {next}%")
: "all bands done";
return new(false, false, $"{s.TargetName} ({nowPct:0.0}%) · {nextLabel}", null);
}
}
