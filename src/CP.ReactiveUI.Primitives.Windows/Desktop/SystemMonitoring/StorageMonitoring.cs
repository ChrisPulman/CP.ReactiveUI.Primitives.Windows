// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Captures logical drive capacity, physical disk activity, and the free space of one folder.</summary>
public static class StorageMonitoring
{
    /// <summary>The part of the minimum that must be available in addition before the space is enough again.</summary>
    private const int RecoveryDivisor = 10;

    /// <summary>Captures storage state; PDH rate counters may require a second sample.</summary>
    /// <returns>Drive capacities and available physical disk counters.</returns>
    public static StorageSnapshot Capture()
    {
        using var sampler = new StorageSampler();
        return sampler.Capture();
    }

    /// <summary>Observes storage snapshots immediately and at the requested interval.</summary>
    /// <param name="interval">A positive sampling interval.</param>
    /// <returns>A stream owning one native performance counter query per subscription.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<StorageSnapshot> Observe(TimeSpan interval) => SystemPolling.Observe(static () => new StorageSampler(), interval);

    /// <summary>Reads the space of the volume that contains a folder. Network folders and folders with their own volume work too.</summary>
    /// <param name="directory">An existing folder that the current user can read.</param>
    /// <returns>The space.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or consists only of white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the folder, for example because it does not exist.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static StorageSpace CaptureSpace(string directory) => StorageSpaceReader.Read(GetFullPath(directory));

    /// <summary>Observes the space of the volume that contains a folder.</summary>
    /// <param name="directory">An existing folder that the current user can read.</param>
    /// <param name="interval">The time between two reads.</param>
    /// <returns>
    /// A stream that delivers the current space at once and after an interval in which it changed, on thread pool threads. It ends with a
    /// <see cref="NativeWin32Exception"/> when Windows cannot read the folder.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or consists only of white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    public static IObservable<StorageSpace> ObserveSpace(string directory, TimeSpan interval)
    {
        var path = GetFullPath(directory);
        return ObserveSpace(() => StorageSpaceReader.Read(path), interval);
    }

    /// <summary>Observes whether the volume that contains a folder is almost full.</summary>
    /// <param name="directory">An existing folder that the current user can read.</param>
    /// <param name="minimumBytes">The number of bytes that must be available.</param>
    /// <param name="interval">The time between two reads.</param>
    /// <returns>
    /// A stream that delivers the current state at once and then each change, on thread pool threads. It is <see langword="true"/> when less than
    /// <paramref name="minimumBytes"/> are available, and <see langword="false"/> again when 10 percent more than that are available, so that a
    /// number near the limit does not cause many changes. It ends with a <see cref="NativeWin32Exception"/> when Windows cannot read the folder.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or consists only of white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="minimumBytes"/> is less than 1, or <paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.
    /// </exception>
    public static IObservable<bool> ObserveLowSpace(string directory, long minimumBytes, TimeSpan interval)
    {
        var path = GetFullPath(directory);
        return minimumBytes >= 1
            ? ObserveLowSpace(() => StorageSpaceReader.Read(path), minimumBytes, interval)
            : throw new ArgumentOutOfRangeException(nameof(minimumBytes), minimumBytes, "At least one byte must be available.");
    }

    /// <summary>Observes the space from a replaceable source.</summary>
    /// <param name="read">Reads the space.</param>
    /// <param name="interval">The time between two reads.</param>
    /// <returns>The changed space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<StorageSpace> ObserveSpace(Func<StorageSpace> read, TimeSpan interval) =>
        SystemPolling.Observe(() => new DelegateSampler<StorageSpace>(read), interval).DistinctUntilChanged();

    /// <summary>Observes the warning from a replaceable source.</summary>
    /// <param name="read">Reads the space.</param>
    /// <param name="minimumBytes">The number of bytes that must be available.</param>
    /// <param name="interval">The time between two reads.</param>
    /// <returns>The changed state.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<bool> ObserveLowSpace(Func<StorageSpace> read, long minimumBytes, TimeSpan interval) =>
        SystemPolling.Observe(
            () =>
            {
                // Each subscription remembers its own state.
                var isLow = false;
                return new DelegateSampler<bool>(() => isLow = IsLow(isLow, read().AvailableBytes, minimumBytes));
            },
            interval).DistinctUntilChanged();

    /// <summary>Decides whether the space is low. The subtraction cannot overflow, unlike an addition to a large minimum.</summary>
    /// <param name="wasLow">The previous decision.</param>
    /// <param name="availableBytes">The available bytes.</param>
    /// <param name="minimumBytes">The number of bytes that must be available.</param>
    /// <returns><see langword="true"/> when the space is low.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsLow(bool wasLow, long availableBytes, long minimumBytes) =>
        availableBytes - (wasLow ? minimumBytes / RecoveryDivisor : 0) < minimumBytes;

    /// <summary>Checks a folder and makes its path complete.</summary>
    /// <param name="directory">The folder.</param>
    /// <returns>The full path.</returns>
    private static string GetFullPath(string directory)
    {
        Throw.IfNullOrWhiteSpace(directory, nameof(directory));
        return Path.GetFullPath(directory);
    }
}
