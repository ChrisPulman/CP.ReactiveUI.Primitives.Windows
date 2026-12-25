// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads the space of a volume from Windows.</summary>
internal static class StorageSpaceReader
{
    /// <summary>Reads the space of the volume that contains a folder.</summary>
    /// <param name="directory">The full path of the folder.</param>
    /// <returns>The space.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the folder.</exception>
    internal static unsafe StorageSpace Read(string directory)
    {
        ulong available;
        ulong total;
        ulong free;

        fixed (char* path = AddSeparator(directory).AsSpan())
        {
            if (!PInvoke.GetDiskFreeSpaceEx(path, &available, &total, &free))
            {
                throw new NativeWin32Exception(Marshal.GetLastWin32Error());
            }
        }

        return Create(directory, available, total, free);
    }

    /// <summary>Ends a path with one separator. Windows needs it for the root of a network folder and accepts it for all others.</summary>
    /// <param name="directory">The path of a folder.</param>
    /// <returns>The path for Windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string AddSeparator(string directory) => $"{directory.TrimEnd('\\')}\\";

    /// <summary>Creates the report. A number that is too large for a signed one is limited, which is far beyond every volume.</summary>
    /// <param name="directory">The folder.</param>
    /// <param name="available">The bytes that the user can use.</param>
    /// <param name="total">The size of the volume.</param>
    /// <param name="free">The free bytes of the volume.</param>
    /// <returns>The report.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static StorageSpace Create(string directory, ulong available, ulong total, ulong free) =>
        new() { Directory = directory, AvailableBytes = Limit(available), TotalBytes = Limit(total), FreeBytes = Limit(free) };

    /// <summary>Limits a number to the largest signed one.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The signed number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long Limit(ulong value) => (long)Math.Min(value, long.MaxValue);
}
