namespace CutReady.Features.ObjectPools;

/// <summary>
/// Counts reusable slots for objects ordered by start time. A min-heap of end times
/// handles long walls that outlast several shorter walls without storing the whole map.
/// </summary>
internal sealed class PeakWindow(int capacity)
{
    private readonly float[] _ends = new float[capacity];

    public int Peak { get; private set; }

    public void Add(float start, float end)
    {
        if (Peak == _ends.Length) return;

        // A despawn and a spawn can share a frame. Only reuse slots freed strictly earlier.
        if (Peak > 0 && _ends[0] < start)
            ReuseEarliestSlot(end);
        else
            AddSlot(end);
    }

    private void AddSlot(float end)
    {
        var index = Peak++;

        while (index > 0)
        {
            var parent = (index - 1) / 2;

            if (_ends[parent] <= end) break;

            _ends[index] = _ends[parent];
            index = parent;
        }

        _ends[index] = end;
    }

    private void ReuseEarliestSlot(float end)
    {
        var index = 0;

        while (2 * index + 1 < Peak)
        {
            var child = 2 * index + 1;

            if (child + 1 < Peak && _ends[child + 1] < _ends[child]) child++;
            if (_ends[child] >= end) break;

            _ends[index] = _ends[child];
            index = child;
        }

        _ends[index] = end;
    }
}
