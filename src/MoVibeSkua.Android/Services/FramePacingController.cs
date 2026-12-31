using System;
using Trace = System.Diagnostics.Trace;
namespace MoVibeSkua.Android.Services;
public sealed class FramePacingController
{
public static FramePacingController Instance { get; } = new();
public const int SlowFrameThrottleThreshold = 5;
public const double RecoveryStabilizationSeconds = 6.0;
private readonly double[] _recentFps = new double[8];
private int _recentIndex;
private int _recentCount;
private DateTime _lastSlowFrameTime = DateTime.MinValue;
private bool _running;
public DateTime LastSlowFrameTime => _lastSlowFrameTime;
public bool IsRecoveryStabilized(double requiredSeconds = RecoveryStabilizationSeconds)
{
return (DateTime.UtcNow - _lastSlowFrameTime).TotalSeconds >= requiredSeconds;
}
public void Start()
{
if (_running || PerformanceGuard.PacingDisabled || PerformanceGuard.EffectiveTargetFps <= 0)
return;
_running = true;
ApplyWindowRefreshRate();
}
public void Stop()
{
_running = false;
}
public void ApplyWindowRefreshRate()
{
PerformanceMode.RefreshActive(MainActivity.Current);
}
public void RecordMeasuredFps(double fps)
{
if (fps <= 0 || double.IsNaN(fps) || double.IsInfinity(fps))
return;
_recentFps[_recentIndex % _recentFps.Length] = fps;
_recentIndex++;
if (_recentCount < _recentFps.Length)
_recentCount++;
int target = PerformanceGuard.EffectiveTargetFps;
if (target > 30 && fps < target * 0.75)
_lastSlowFrameTime = DateTime.UtcNow;
}
public double GetAverageFrameTimeMs()
{
double avgFps = GetCurrentEstimatedFps();
return avgFps > 0 ? (1000.0 / avgFps) : 0;
}
public double GetCurrentEstimatedFps()
{
if (_recentCount == 0)
return 0;
double sum = 0;
for (int i = 0; i < _recentCount; i++)
sum += _recentFps[i];
return sum / _recentCount;
}
}
