// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>One event of a <see cref="ProcessJob"/>.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="ProcessId">The process that caused it, or <see langword="null"/> when no single process did.</param>
[DebuggerDisplay("{Kind}, ProcessId = {ProcessId}")]
public readonly record struct ProcessJobEvent(ProcessJobEventKind Kind, int? ProcessId);
