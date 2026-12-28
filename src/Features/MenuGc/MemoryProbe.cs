using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CutReady.Features.MenuGc;

internal static class MemoryProbe
{
    private static bool _unsupported;
    private static double _nextSample;
    private static int? _lastMiB;

    // MEMORYSTATUSEX has two DWORDs followed by seven DWORDLONGs on both Win32 and Win64.
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    /// <summary>Call on the main thread while showing Auto or browsing songs.</summary>
    public static int AutoMiB()
    {
        var now = Time.realtimeSinceStartupAsDouble;
        if (_lastMiB is int cached && now < _nextSample) return cached;

        var budget = Sample();
        _lastMiB = budget;
        _nextSample = now + 1;
        return budget;
    }

    private static int Sample()
    {
        if (!_unsupported)
            try
            {
                var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
                if (GlobalMemoryStatusEx(ref status))
                    return MemoryAllowance.AutoMiB((int)(status.TotalPhysical >> 20),
                        (int)(status.AvailablePhysical >> 20), _lastMiB);
            }
            catch (Exception ex) when (ex is DllNotFoundException
                                             or EntryPointNotFoundException
                                             or BadImageFormatException)
            {
                _unsupported = true;
            }

        return MemoryAllowance.AutoMiB(SystemInfo.systemMemorySize, null, _lastMiB);
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
