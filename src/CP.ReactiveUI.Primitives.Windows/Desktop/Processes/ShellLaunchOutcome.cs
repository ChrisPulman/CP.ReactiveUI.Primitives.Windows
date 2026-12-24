// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The unchanged answer of Windows to a launch.</summary>
/// <param name="IsStarted">Whether Windows opened the target.</param>
/// <param name="ErrorCode">The last Windows error, which has a meaning only when the target was not opened.</param>
/// <param name="ProcessId">The process identifier, or zero when Windows returned no process.</param>
internal readonly record struct ShellLaunchOutcome(bool IsStarted, int ErrorCode, uint ProcessId);
