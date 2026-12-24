// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Defines how the taskbar button of a window shows progress.</summary>
public enum TaskbarProgressState
{
    /// <summary>The button shows no progress.</summary>
    None = 0,

    /// <summary>The button shows an animation without a value.</summary>
    Indeterminate = 1,

    /// <summary>The button shows a green bar.</summary>
    Normal = 2,

    /// <summary>The button shows a red bar, because the work failed.</summary>
    Error = 3,

    /// <summary>The button shows a yellow bar, because the work waits.</summary>
    Paused = 4,
}
