// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Selects the providers sampled by a system monitor.</summary>
[Flags]
public enum MonitoringSections
{
    /// <summary>No providers.</summary>
    None = 0,

    /// <summary>Processor utilization and frequency.</summary>
    Cpu = 1 << 0,

    /// <summary>Memory and system object counts.</summary>
    Memory = 1 << 1,

    /// <summary>Process statistics.</summary>
    Processes = 1 << 2,

    /// <summary>Network interfaces and transfer rates.</summary>
    Network = 1 << 3,

    /// <summary>Volume capacity and physical disk performance.</summary>
    Storage = 1 << 4,

    /// <summary>GPU adapters, engines, and memory.</summary>
    Graphics = 1 << 5,

    /// <summary>Battery and power plan state.</summary>
    Power = 1 << 6,

    /// <summary>Hardware and operating-system inventory.</summary>
    Hardware = 1 << 7,

    /// <summary>Firmware thermal zones.</summary>
    Thermals = 1 << 8,

    /// <summary>Windows service inventory.</summary>
    Services = 1 << 9,

    /// <summary>All built-in providers.</summary>
    All = Cpu | Memory | Processes | Network | Storage | Graphics | Power | Hardware | Thermals | Services,
}
