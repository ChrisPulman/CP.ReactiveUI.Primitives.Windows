// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The native structure SERVICE_STATUS_PROCESS (36 bytes).</summary>
/// <param name="ServiceType">The service type.</param>
/// <param name="CurrentState">The state.</param>
/// <param name="ControlsAccepted">The control codes that the service accepts.</param>
/// <param name="Win32ExitCode">The Windows error of the service.</param>
/// <param name="ServiceSpecificExitCode">The error that the service defines.</param>
/// <param name="CheckPoint">The progress of a pending operation.</param>
/// <param name="WaitHint">The estimated time of a pending operation in milliseconds.</param>
/// <param name="ProcessId">The process of the service.</param>
/// <param name="ServiceFlags">Whether the service runs in a system process.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct ServiceStatusProcess(
    uint ServiceType,
    uint CurrentState,
    uint ControlsAccepted,
    uint Win32ExitCode,
    uint ServiceSpecificExitCode,
    uint CheckPoint,
    uint WaitHint,
    uint ProcessId,
    uint ServiceFlags);
