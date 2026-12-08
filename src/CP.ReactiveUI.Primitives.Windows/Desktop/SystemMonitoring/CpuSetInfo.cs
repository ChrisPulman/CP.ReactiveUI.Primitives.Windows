// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>A read-only Windows CPU set and its group-relative topology.</summary>
[System.Diagnostics.DebuggerDisplay("CPU set {Id}: Group {GroupNumber}, Core {CoreIndex}")]
public sealed class CpuSetInfo
{
    /// <summary>Gets the system CPU set identifier.</summary>
    public uint Id { get; internal init; }

    /// <summary>Gets the processor group number.</summary>
    public ushort GroupNumber { get; internal init; }

    /// <summary>Gets the group-relative logical processor index.</summary>
    public byte LogicalProcessorIndex { get; internal init; }

    /// <summary>Gets the group-relative core index shared by sibling hardware threads.</summary>
    public byte CoreIndex { get; internal init; }

    /// <summary>Gets the group-relative shared cache index.</summary>
    public byte LastLevelCacheIndex { get; internal init; }

    /// <summary>Gets the group-relative NUMA node index.</summary>
    public byte NumaNodeIndex { get; internal init; }

    /// <summary>Gets the native efficiency class; higher values indicate faster, less power-efficient processors.</summary>
    public byte EfficiencyClass { get; internal init; }

    /// <summary>Gets whether Windows currently parks the CPU set.</summary>
    public bool IsParked { get; internal init; }
}
