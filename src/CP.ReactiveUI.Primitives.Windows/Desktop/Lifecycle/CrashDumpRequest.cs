// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Describes one crash dump.</summary>
/// <param name="ProcessId">The process to read.</param>
/// <param name="Path">The path of the new file.</param>
/// <param name="Flags">The native flags for the content.</param>
/// <param name="ThreadId">The native identifier of the thread with the exception.</param>
/// <param name="ExceptionAddress">The address of the native exception in this process, or zero when there is none.</param>
internal sealed record CrashDumpRequest(int ProcessId, string Path, uint Flags, uint ThreadId, long ExceptionAddress);
