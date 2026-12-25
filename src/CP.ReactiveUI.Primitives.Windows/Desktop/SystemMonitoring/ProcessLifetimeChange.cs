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

/// <summary>Describes one change in the list of processes.</summary>
/// <param name="Kind">The kind of the change.</param>
/// <param name="ProcessId">The process identifier. Windows uses it again for another process after the end.</param>
/// <param name="ProcessName">The name of the program without its extension.</param>
/// <param name="StartTimeUtc">The start time, or <see langword="null"/> when this process may not read it.</param>
[DebuggerDisplay("{Kind}: {ProcessName} ({ProcessId})")]
public readonly record struct ProcessLifetimeChange(ProcessLifetimeKind Kind, int ProcessId, string ProcessName, DateTimeOffset? StartTimeUtc);
