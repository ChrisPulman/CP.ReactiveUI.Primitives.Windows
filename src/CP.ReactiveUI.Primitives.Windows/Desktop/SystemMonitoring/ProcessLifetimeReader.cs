// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads the list of processes. It opens only the processes that the caller wants, and needs no exception for a protected one.</summary>
#if NETFRAMEWORK
internal static class ProcessLifetimeReader
#else
internal static partial class ProcessLifetimeReader
#endif
{
    /// <summary>Reads the processes that run now.</summary>
    /// <param name="processName">The name of the program without its extension, or <see langword="null"/> for all processes.</param>
    /// <returns>The processes.</returns>
    internal static IReadOnlyList<ProcessLifetimeSample> Read(string? processName)
    {
        List<ProcessLifetimeSample> samples = [];
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (processName is null || string.Equals(process.ProcessName, processName, StringComparison.OrdinalIgnoreCase))
                {
                    samples.Add(new(process.Id, process.ProcessName, ReadStartTime(process.Id)));
                }
            }
        }

        return samples;
    }

    /// <summary>Reads the start time of a process.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The start time, or <see langword="null"/> when the process ended or this process may not read it.</returns>
    internal static DateTimeOffset? ReadStartTime(int processId)
    {
        // A process that cannot be opened gives an empty handle, for which the native function fails too.
        using var process = ProcessQueryHandle.TryOpen(processId);
        return NativeMethods.GetProcessTimes(process, out var startTime, out _, out _, out _) ? new(DateTime.FromFileTimeUtc(startTime)) : null;
    }

    /// <summary>The native function, which CsWin32 does not generate for this library.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Reads the times of a process. Each time has the unit and the start of a file time.</summary>
        /// <param name="process">The process.</param>
        /// <param name="creationTime">The start time.</param>
        /// <param name="exitTime">The end time.</param>
        /// <param name="kernelTime">The processor time in Windows.</param>
        /// <param name="userTime">The processor time in the program.</param>
        /// <returns><see langword="true"/> when Windows read the times.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetProcessTimes(SafeProcessHandle process, out long creationTime, out long exitTime, out long kernelTime, out long userTime);
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetProcessTimes(SafeProcessHandle process, out long creationTime, out long exitTime, out long kernelTime, out long userTime);
#endif
    }
}
