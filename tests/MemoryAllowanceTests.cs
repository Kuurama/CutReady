using System;
using CutReady.Features.MenuGc;

namespace CutReady.Tests;

internal static class MemoryAllowanceTests
{
    private const int Desktop = 32 * 1024;

    public static void Run()
    {
        Expect(8192, 4096, 96);
        Expect(16384, 8192, 192);
        Expect(Desktop, 8192, 320);
        Expect(7600, 2048, 96);
        Expect(14800, 4096, 192);
        Expect(4096, 3072, 0);
        Expect(0, 0, 0);
        Expect(Desktop, -1, 0);
        Expect(Desktop, Desktop + 1, 0);
        Expect(Desktop, null, 64);
        Expect(4096, null, 0);
        Expect(Desktop, null, 0, 0);
        Expect(Desktop, null, 64, 192);
        foreach (var choice in MemoryAllowance.Choices)
            if (MemoryAllowance.Preset(choice) != choice)
                throw new InvalidOperationException("Invalid preset.");
        foreach (var invalid in new[] { -1, 1, 65, 1024, int.MaxValue })
            if (MemoryAllowance.Preset(invalid) != 0)
                throw new InvalidOperationException("Expected Auto fallback.");

        int[] tiers = [0, 64, 96, 128, 192, 256, 320];
        for (var i = 1; i < tiers.Length; i++)
        {
            var budget = tiers[i];
            var lower = tiers[i - 1];
            var threshold = 16 * budget;
            Expect(Desktop, threshold, budget);
            Expect(Desktop, threshold - 1, lower, budget);
            Expect(Desktop, threshold, budget, budget);
            Expect(Desktop, threshold + 255, lower, lower);
            Expect(Desktop, threshold + 256, budget, lower);
        }

        Console.WriteLine("PASS: automatic memory budgets, low memory, recovery and fallback.");
    }

    private static void Expect(int total, int? available, int expected, int? previous = null)
    {
        var actual = MemoryAllowance.AutoMiB(total, available, previous);
        if (actual != expected)
            throw new InvalidOperationException(
                $"With {available}/{total} MiB available and previous {previous}, expected {expected}, got {actual}.");
    }
}
