using System;
using System.Collections.ObjectModel;

namespace CutReady.Features.MenuGc;

internal static class MemoryAllowance
{
    private static readonly int[] _presets = [0, 64, 96, 128, 192, 256, 320];

    public static ReadOnlyCollection<int> Choices { get; } = Array.AsReadOnly(_presets);

    // Mono boxes each integer compared by the array-backed Choices.Contains.
    public static int Preset(int value) => Array.IndexOf(_presets, value) >= 0 ? value : 0;

    /// <summary>
    /// Zero leaves automatic collection enabled. Each tier needs 16 times its size in available RAM
    /// and 72 times its size in total RAM, allowing for hardware reservations on 8 and 16 GiB systems.
    /// </summary>
    public static int AutoMiB(int totalMiB, int? availableMiB, int? previousMiB = null)
    {
        if (availableMiB is not { } available)
            return totalMiB >= 7 * 1024 && previousMiB != 0 ? 64 : 0;

        if (available > totalMiB) return 0;

        for (var index = _presets.Length - 1; index > 0; index--)
        {
            var budget = _presets[index];
            // Drop immediately under pressure. Require another 256 MiB free before moving back up.
            var margin = previousMiB is { } prior && prior < budget ? 256 : 0;
            if (totalMiB >= budget * 72 && available >= budget * 16 + margin)
                return budget;
        }

        return 0;
    }
}
