using System;
using CutReady.Features.ObjectPools;

namespace CutReady.Tests;

internal static class PeakWindowTests
{
    private static int _sequences;
    private static int _checks;

    public static void Run()
    {
        Check("empty", 32);
        Check("single slot", 1, (0, 0), (0, 3), (2, 4), (6, 8));
        Check("touching", 8, (-3, -1), (-1, 0), (0, 0), (0, 2), (2, 2));
        Check("one float apart", 4, (0, 1), (MathF.BitIncrement(1), 2), (3, 5));
        Check("late burst", 8, (0, 1), (3, 4), (20, 20), (20, 20), (20, 20));
        Check("nested expiries", 32, (0, 100), (1, 3), (2, 2), (4, 8), (5, 6), (7, 9), (8, 8));
        Check("mixed expiries", 32, (-2, 7), (-1, 2), (1, 10), (4, 5), (8, 9), (8, 14), (9, 21), (30, 30));
        CheckBurst();
        CheckRandomIntervals();

        Console.WriteLine($"PASS: {_sequences} sequences, {_checks} peak checks.");
    }

    private static void CheckBurst()
    {
        var burst = new (float Start, float End)[801];
        for (var i = 0; i < 800; i++) burst[i] = (1, 801 - i);
        burst[^1] = (900, 901);

        int[] capacities = [0, 1, 25, 35, 600, 799, 800, 801, 1200];
        foreach (var capacity in capacities)
            Check("saturation", capacity, burst);
    }

    private static void CheckRandomIntervals()
    {
        const int seed = 1470;
        var random = new Random(seed);

        for (var trial = 0; trial < 400; trial++)
        {
            var spans = new (float Start, float End)[random.Next(16, 160)];
            var time = -10f;
            for (var i = 0; i < spans.Length; i++)
            {
                time += random.Next(5) * 0.125f;
                var duration = random.Next(i % 7 == 0 ? 160 : 20) * 0.125f;
                spans[i] = (time, time + duration);
            }

            int[] capacities = [1, 3, 8, 25, 128, spans.Length];
            foreach (var capacity in capacities)
                Check($"seed {seed} trial {trial}", capacity, spans);
        }
    }

    private static void Check(string name, int capacity, params (float Start, float End)[] spans)
    {
        var window = new PeakWindow(capacity);
        var expected = 0;
        AssertPeak(-1);

        for (var i = 0; i < spans.Length; i++)
        {
            var (start, end) = spans[i];
            window.Add(start, end);

            // The peak can only increase at a start. Count every interval still live at that instant.
            var live = 0;
            for (var j = 0; j <= i; j++)
                if (spans[j].Start <= start && spans[j].End >= start)
                    live++;

            expected = Math.Min(capacity, Math.Max(expected, live));
            AssertPeak(i);
        }

        _sequences++;

        void AssertPeak(int index)
        {
            _checks++;
            if (window.Peak == expected) return;

            throw new InvalidOperationException(
                $"{name}, capacity {capacity}, interval {index}: expected {expected}, got {window.Peak}");
        }
    }
}
