// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Read-only process inventory and independent sampled process telemetry.</summary>
public static class ProcessMonitoring
{
    /// <summary>Captures every running process.</summary>
    /// <returns>The process inventory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ProcessSnapshot Capture() => Capture(null, false);

    /// <summary>Captures one running process.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The process inventory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ProcessSnapshot Capture(int processId) => Capture(processId, false);

    /// <summary>Captures processes; rates are unavailable until a subsequent observation.</summary>
    /// <param name="processId">An optional process identifier to select.</param>
    /// <param name="includeExtendedIdentity">Whether to query WMI for parent and command line identity.</param>
    /// <returns>The process inventory with unavailable fields represented by null.</returns>
    public static ProcessSnapshot Capture(int? processId, bool includeExtendedIdentity)
    {
        using var sampler = new ProcessSampler(processId, includeExtendedIdentity);
        return sampler.Capture();
    }

    /// <summary>Observes every running process.</summary>
    /// <param name="interval">The positive sampling interval.</param>
    /// <returns>The sampled process inventory.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ProcessSnapshot> Observe(TimeSpan interval) => Observe(interval, null, false);

    /// <summary>Observes one running process.</summary>
    /// <param name="interval">The positive sampling interval.</param>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The sampled process inventory.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ProcessSnapshot> Observe(TimeSpan interval, int processId) => Observe(interval, processId, false);

    /// <summary>Observes processes with a separate delta baseline for each subscription.</summary>
    /// <param name="interval">The positive sampling interval.</param>
    /// <param name="processId">An optional process identifier to select.</param>
    /// <param name="includeExtendedIdentity">Whether to query WMI for parent and command line identity.</param>
    /// <returns>The sampled process inventory.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ProcessSnapshot> Observe(TimeSpan interval, int? processId, bool includeExtendedIdentity) =>
        SystemPolling.Observe(() => new ProcessSampler(processId, includeExtendedIdentity), interval);

    /// <summary>Waits for the end of a process without polling. Each subscription waits on its own.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>
    /// A stream that reports the end once, on a thread of the thread pool, and completes. A process that does not exist (error 87), or that does
    /// not allow the wait (error 5), gives an error of the type <see cref="System.ComponentModel.Win32Exception"/>.
    /// </returns>
    /// <remarks>
    /// The wait does not need the rights of an administrator for a process of the same user, also when that process is elevated. A process of
    /// another user or a service can deny it.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ProcessExit> ObserveExit(int processId) =>
        ReactiveSignal.Create<ProcessExit>(observer => ProcessExitObservation.Start(processId, observer));

    /// <summary>Observes the starts and ends of all processes, beginning with the processes that run.</summary>
    /// <param name="interval">The positive time between two comparisons of the list of processes.</param>
    /// <returns>
    /// The changes, on a thread of the thread pool. A comparison reports the ends before the starts. A process that lives shorter than the interval
    /// can be missed.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than a millisecond or too long for a timer.</exception>
    /// <remarks>
    /// Each subscription has its own list. To get each start without polling, an administrator can observe the class <c>Win32_ProcessStartTrace</c>
    /// with <see cref="WindowsManagement"/>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ProcessLifetimeChange> ObserveLifetime(TimeSpan interval) => ObserveLifetime(interval, static () => ProcessLifetimeReader.Read(null));

    /// <summary>Observes the starts and ends of the processes with a name, beginning with the processes that run.</summary>
    /// <param name="interval">The positive time between two comparisons of the list of processes.</param>
    /// <param name="processName">The name of the program without its extension, for example <c>notepad</c>. The case does not matter.</param>
    /// <returns>
    /// The changes, as for <see cref="ObserveLifetime(TimeSpan)"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="processName"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="processName"/> is empty or has only white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than a millisecond or too long for a timer.</exception>
    public static IObservable<ProcessLifetimeChange> ObserveLifetime(TimeSpan interval, string processName)
    {
        Throw.IfNullOrWhiteSpace(processName, nameof(processName));
        return ObserveLifetime(interval, () => ProcessLifetimeReader.Read(processName));
    }

    /// <summary>Observes the changes of a list of processes.</summary>
    /// <param name="interval">The positive time between two comparisons.</param>
    /// <param name="read">Reads the list.</param>
    /// <returns>The changes.</returns>
    internal static IObservable<ProcessLifetimeChange> ObserveLifetime(TimeSpan interval, Func<IReadOnlyList<ProcessLifetimeSample>> read)
    {
        var lists = SystemPolling.Observe(() => new ProcessLifetimeSampler(read), interval);
        return ReactiveSignal.Create<ProcessLifetimeChange>(observer => new ProcessLifetimeSubscription(observer).Start(lists));
    }
}
