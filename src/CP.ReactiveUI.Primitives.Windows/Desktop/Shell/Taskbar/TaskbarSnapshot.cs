// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Describes the taskbar of the primary display.</summary>
/// <param name="IsPresent">Whether there is a taskbar. It is missing while Explorer restarts and in the session of the services.</param>
/// <param name="Edge">The screen edge of the taskbar. It has no meaning when there is no taskbar.</param>
/// <param name="Bounds">The bounds in physical pixels, which are empty when there is no taskbar. The scaling of the display is not removed when the process is aware of it.</param>
/// <param name="IsAutoHide">Whether the taskbar hides itself. The bounds are then the ones of the visible taskbar.</param>
[System.Diagnostics.DebuggerDisplay("{Edge}: {Bounds}, hides: {IsAutoHide}")]
public sealed record TaskbarSnapshot(bool IsPresent, AppBarEdges Edge, NativeRect Bounds, bool IsAutoHide);
