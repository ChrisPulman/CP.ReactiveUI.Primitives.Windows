// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The status of a Windows service at one moment.</summary>
/// <param name="ServiceName">The service key name.</param>
/// <param name="State">The state.</param>
/// <param name="ProcessId">The process that hosts the service, or null while it has none.</param>
/// <param name="CanStop">Whether the service accepts a stop request now.</param>
/// <param name="CanPauseAndContinue">Whether the service accepts pause and continue requests now.</param>
/// <param name="ExitCode">The error with which the service stopped or failed to start, or zero.</param>
/// <param name="IsServiceSpecificExitCode">Whether <paramref name="ExitCode"/> is defined by the service, and not a Windows error code.</param>
[DebuggerDisplay("{ServiceName}: {State}")]
public sealed record ServiceStatus(
    string ServiceName,
    ServiceState State,
    uint? ProcessId,
    bool CanStop,
    bool CanPauseAndContinue,
    uint ExitCode,
    bool IsServiceSpecificExitCode);
