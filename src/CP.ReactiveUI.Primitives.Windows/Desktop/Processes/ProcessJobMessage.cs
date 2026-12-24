// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>One message of the completion port of a job.</summary>
/// <param name="Key">The key that says who sent the message.</param>
/// <param name="Number">The number of the message.</param>
/// <param name="ProcessId">The process that caused the message, or zero.</param>
internal readonly record struct ProcessJobMessage(ulong Key, uint Number, int ProcessId);
