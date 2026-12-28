using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using SiraUtil.Logging;
using Zenject;

namespace CutReady.Features.FirstCut;

/// <summary>
/// Schedules small batches in the menu. Leaving the menu disposes unfinished work.
/// </summary>
internal sealed class MenuWarmup(CutReadyConfig config, SiraLog log) : ITickable, IDisposable
{
    private const int MaxStepsPerTick = 3;
    private static readonly long _tickBudget = Stopwatch.Frequency / 1000;

    private readonly IEnumerator<Action> _accessors = BeatLeaderAccessors.Resolve().GetEnumerator();
    private readonly IEnumerator<MethodInfo> _methods = FirstCutTargets.Resolve(log).GetEnumerator();
    private int _failed;
    private long _longestSliceTicks;
    private int _prepared;
    private long _totalTicks;

    internal static bool Complete { get; private set; }

    public void Tick()
    {
        if (Complete || !config.FirstCutWarmup)
            return;

        var start = Stopwatch.GetTimestamp();

        for (var i = 0; i < MaxStepsPerTick; i++)
        {
            try
            {
                if (!PrepareNext())
                {
                    Complete = true;
                    break;
                }

                _prepared++;
            }
            catch (Exception exception)
            {
                _failed++;
                log.Debug($"Skipped a warmup target. {exception.Message}");
            }

            // A single Mono compilation can exceed the 1 ms slice.
            if (Stopwatch.GetTimestamp() - start >= _tickBudget) break;
        }

        var elapsed = Stopwatch.GetTimestamp() - start;
        _totalTicks += elapsed;
        _longestSliceTicks = Math.Max(_longestSliceTicks, elapsed);

        if (!Complete) return;

        var ticksPerMs = Stopwatch.Frequency / 1000d;
        log.Info($"First-cut warmup prepared {_prepared} targets with {_failed} failures. "
                 + $"Menu work took {_totalTicks / ticksPerMs:F1} ms total, "
                 + $"{_longestSliceTicks / ticksPerMs:F1} ms in the longest slice.");
    }

    public void Dispose()
    {
        _accessors.Dispose();
        _methods.Dispose();
    }

    private bool PrepareNext()
    {
        while (_accessors.MoveNext())
        {
            if (_accessors.Current is not { } prepare) continue;

            prepare();
            return true;
        }

        while (_methods.MoveNext())
        {
            if (_methods.Current is not { } method) continue;

            // Request a Mono entry point without executing the method or capturing it in a delegate.
            method.MethodHandle.GetFunctionPointer();
            return true;
        }

        return false;
    }
}
