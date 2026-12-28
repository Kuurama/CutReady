using System;
using CutReady.Features.MenuGc;

namespace CutReady.Tests;

internal static class CollectionWindowTests
{
    private const long MiB = 1024 * 1024;
    private const long Baseline = 500 * MiB;

    public static void Run()
    {
        var window = new CollectionWindow();
        Start(0);
        Expect(0.59, 100, CollectionDecision.Defer);
        Expect(0.6, 48, CollectionDecision.Resume);
        Expect(0.61, 47, CollectionDecision.Resume);
        Expect(0.61, -15, CollectionDecision.Resume);

        Start(10);
        window.RecordActivity(10.55);
        Expect(10.9, 60, CollectionDecision.Defer);
        Expect(11.16, 60, CollectionDecision.Resume);

        Start(20);
        window.RecordActivity(39.9);
        Expect(39.99, 319, CollectionDecision.Defer);
        Expect(40, 319, CollectionDecision.LimitReached);
        Blocked(40.2);
        Blocked(40.7);
        Start(41.4);

        Start(50);
        Expect(50.1, 320, CollectionDecision.LimitReached);
        Blocked(50.2);
        if (window.TryStart(51, Baseline + 320 * MiB, 0, 320))
            throw new InvalidOperationException("A pause reset the heap budget before collection.");

        if (!window.TryStart(52, Baseline + 320 * MiB, 1, 320))
            throw new InvalidOperationException("A new collection did not reset the memory budget.");

        if (!window.TryStart(53, Baseline + 500 * MiB, 1, 320))
            throw new InvalidOperationException("Second burst refused with room remaining.");

        Expect(53.1, 640, CollectionDecision.LimitReached);

        if (window.TryStart(60, Baseline, 2, 0))
            throw new InvalidOperationException("Low memory should leave automatic GC enabled.");
        if (!window.TryStart(61, Baseline, 2, 96))
            throw new InvalidOperationException("A smaller preset could not start a clean window.");
        Expect(61.1, 95, CollectionDecision.Defer);
        Expect(61.6, 70, CollectionDecision.Resume);
        if (window.TryStart(62, Baseline + 70 * MiB, 2, 64))
            throw new InvalidOperationException("Changing tiers reset the existing growth.");
        if (!window.TryStart(63, Baseline + 70 * MiB, 2, 128))
            throw new InvalidOperationException("Raising the tier did not allow remaining headroom.");
        Expect(63.1, 128, CollectionDecision.LimitReached);

        Start(70);
        Expect(70.1, 90, CollectionDecision.Defer, 96);
        Expect(70.2, 96, CollectionDecision.LimitReached);
        Start(71);
        Expect(71.1, -1, CollectionDecision.LimitReached, 0);

        Console.WriteLine("PASS: menu idle, memory growth, repeated activity and time limits.");

        void Start(double now)
        {
            if (!window.TryStart(now, Baseline, 0, 320))
                throw new InvalidOperationException($"Unexpected lockout at {now}s.");
        }

        void Blocked(double now)
        {
            if (window.TryStart(now, Baseline, 0, 320))
                throw new InvalidOperationException($"Rearmed too early at {now}s.");
        }

        void Expect(double now, long growthMiB, CollectionDecision expected, int allowance = 320)
        {
            var actual = window.Evaluate(now, Baseline + growthMiB * MiB, allowance);
            if (actual != expected)
                throw new InvalidOperationException(
                    $"At {now}s and +{growthMiB} MiB, expected {expected}, got {actual}.");
        }
    }
}
