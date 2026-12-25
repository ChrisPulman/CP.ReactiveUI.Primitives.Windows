// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>One process in the list of processes.</summary>
/// <param name="ProcessId">The process identifier.</param>
/// <param name="ProcessName">The name of the program without its extension.</param>
/// <param name="StartTimeUtc">The start time, or <see langword="null"/> when it cannot be read.</param>
internal readonly record struct ProcessLifetimeSample(int ProcessId, string ProcessName, DateTimeOffset? StartTimeUtc)
{
    /// <summary>
    /// Compares two processes with the same identifier. An unknown start time equals each other one, because it cannot be read either when the
    /// process ends while the list is made.
    /// </summary>
    /// <param name="other">The other process.</param>
    /// <returns>Whether both are the same process.</returns>
    internal bool IsSameProcess(ProcessLifetimeSample other) =>
        ProcessName == other.ProcessName && (StartTimeUtc is not { } start || other.StartTimeUtc is not { } otherStart || start == otherStart);

    /// <summary>Describes a change of this process.</summary>
    /// <param name="kind">The kind of the change.</param>
    /// <returns>The change.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ProcessLifetimeChange ToChange(ProcessLifetimeKind kind) => new(kind, ProcessId, ProcessName, StartTimeUtc);
}
