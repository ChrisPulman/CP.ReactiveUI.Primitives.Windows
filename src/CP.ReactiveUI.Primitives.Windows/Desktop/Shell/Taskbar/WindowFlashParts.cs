// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Defines the parts of a window that flash. The values are those of FLASHW_CAPTION, FLASHW_TRAY and FLASHW_ALL.</summary>
[Flags]
public enum WindowFlashParts
{
    /// <summary>No part.</summary>
    None = 0,

    /// <summary>The caption of the window.</summary>
    Caption = 1 << 0,

    /// <summary>The taskbar button of the window.</summary>
    TaskbarButton = 1 << 1,

    /// <summary>The caption and the taskbar button.</summary>
    All = Caption | TaskbarButton,
}
