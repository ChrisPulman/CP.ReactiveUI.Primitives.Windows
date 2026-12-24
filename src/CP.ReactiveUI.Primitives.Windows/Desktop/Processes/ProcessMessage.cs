// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>One message of a running <see cref="ProcessCommand"/>.</summary>
/// <param name="Kind">What the message contains.</param>
/// <param name="ProcessId">The process identifier.</param>
/// <param name="Line">The line without its end, for <see cref="ProcessMessageKind.Output"/> and <see cref="ProcessMessageKind.Error"/>.</param>
/// <param name="ExitCode">The exit code, for <see cref="ProcessMessageKind.Exited"/>.</param>
[DebuggerDisplay("{Kind}: {Line}{ExitCode}")]
public readonly record struct ProcessMessage(ProcessMessageKind Kind, int ProcessId, string? Line, int? ExitCode);
