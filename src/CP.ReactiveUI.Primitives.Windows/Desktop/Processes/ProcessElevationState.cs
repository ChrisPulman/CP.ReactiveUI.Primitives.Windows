// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Describes the rights of a process. They never change while the process runs.</summary>
/// <param name="IsElevated">Whether the process has the rights of an administrator.</param>
/// <param name="Kind">How User Account Control treats the process.</param>
/// <param name="IntegrityLevel">
/// The integrity level. A level between two names is rounded down, for example that of an accessibility program to <see cref="ProcessIntegrityLevel.Medium"/>.
/// </param>
[DebuggerDisplay("{IsElevated}, {Kind}, {IntegrityLevel}")]
public readonly record struct ProcessElevationState(bool IsElevated, ProcessElevationKind Kind, ProcessIntegrityLevel IntegrityLevel);
