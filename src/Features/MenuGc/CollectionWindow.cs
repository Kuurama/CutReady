using System;

namespace CutReady.Features.MenuGc;

internal enum CollectionDecision
{
    Defer,
    Resume,
    LimitReached
}

/// <summary>
/// More selections extend the idle deadline, never the time or memory budget.
/// Time resets after a pause. Heap growth carries over until the next collection.
/// </summary>
internal sealed class CollectionWindow
{
    private const double IdleSeconds = 0.6;
    private const double MaxSeconds = 20;
    private const long MiB = 1024 * 1024;
    private int _collectionCount = -1;

    private double _deadline;
    private double _idleAfter;
    private long _maxGrowth;
    private long _startBytes;
    private bool _waitingForIdle;

    public bool TryStart(double now, long bytes, int collectionCount, int growthMiB)
    {
        if (growthMiB <= 0) return false;

        if (_waitingForIdle && now < _idleAfter)
        {
            RecordActivity(now);
            return false;
        }

        if (_collectionCount != collectionCount)
        {
            _collectionCount = collectionCount;
            _startBytes = bytes;
        }

        _maxGrowth = growthMiB * MiB;
        if (bytes - _startBytes >= _maxGrowth) return false;

        _waitingForIdle = false;
        _deadline = now + MaxSeconds;
        RecordActivity(now);
        return true;
    }

    public void RecordActivity(double now) => _idleAfter = now + IdleSeconds;

    public CollectionDecision Evaluate(double now, long bytes, int growthMiB)
    {
        // Falling available RAM can shorten this window. A recovery cannot extend it.
        _maxGrowth = Math.Min(_maxGrowth, growthMiB * MiB);
        if (_maxGrowth <= 0 || bytes - _startBytes >= _maxGrowth || now >= _deadline)
        {
            _waitingForIdle = true;
            RecordActivity(now);
            return CollectionDecision.LimitReached;
        }

        return now < _idleAfter ? CollectionDecision.Defer : CollectionDecision.Resume;
    }
}
