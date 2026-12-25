// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes the end of a process.</summary>
/// <param name="ProcessId">The process identifier.</param>
/// <param name="ExitCode">The exit code. A program that ended with an exception of Windows has a negative one.</param>
[DebuggerDisplay("{ProcessId}: {ExitCode}")]
public readonly record struct ProcessExit(int ProcessId, int ExitCode);
