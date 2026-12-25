// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Resources that all processes of a <see cref="ProcessJob"/> used, including the ones that ended.</summary>
/// <param name="UserTime">The processor time in user mode.</param>
/// <param name="KernelTime">The processor time in kernel mode.</param>
/// <param name="TotalProcesses">The number of processes that ever were in the job.</param>
/// <param name="ActiveProcesses">The number of processes that run.</param>
/// <param name="TerminatedProcesses">The number of processes that Windows ended because of a limit.</param>
/// <param name="ReadBytes">The bytes read from files, networks and devices.</param>
/// <param name="WriteBytes">The bytes written to files, networks and devices.</param>
/// <param name="PeakProcessMemoryBytes">The largest committed memory of one process.</param>
/// <param name="PeakJobMemoryBytes">The largest committed memory of all processes together.</param>
[DebuggerDisplay("ActiveProcesses = {ActiveProcesses}, TotalProcesses = {TotalProcesses}")]
public readonly record struct ProcessJobStatistics(
    TimeSpan UserTime,
    TimeSpan KernelTime,
    int TotalProcesses,
    int ActiveProcesses,
    int TerminatedProcesses,
    ulong ReadBytes,
    ulong WriteBytes,
    ulong PeakProcessMemoryBytes,
    ulong PeakJobMemoryBytes);
