// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>CPU-set topology captured independently of CPU utilization polling.</summary>
[System.Diagnostics.DebuggerDisplay("CPU topology: {CpuSets.Count} CPU sets")]
public sealed class CpuTopologySnapshot
{
    /// <summary>Gets the UTC capture time.</summary>
    public DateTimeOffset Timestamp { get; internal init; }

    /// <summary>Gets the read-only CPU sets across all processor groups.</summary>
    public IReadOnlyList<CpuSetInfo> CpuSets { get; internal init; } = Array.Empty<CpuSetInfo>();
}
