// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Specifies window class style flags used when registering a window class in the Windows API.</summary>
/// <remarks>These flags control various behaviors and characteristics of windows created with the associated
/// class, such as redraw behavior, device context allocation, and special effects. Multiple values can be combined
/// using a bitwise OR operation. These styles correspond to the CS_* constants used in native Win32
/// programming.</remarks>
[Flags]
public enum WindowsClassStyles
{
    /// <summary>No window class style flags.</summary>
    None = 0,

    /// <summary>Redraws the entire window if a movement or size adjustment changes the height of the client area.</summary>
    VREDRAW = 1 << 0,

    /// <summary>Redraws the entire window if a movement or size adjustment changes the width of the client area.</summary>
    HREDRAW = 1 << 1,

    /// <summary>Sends a double-click message to the window procedure when the user double-clicks the mouse while the cursor is within a window belonging to the class.</summary>
    DBLCLKS = 1 << 3,

    /// <summary>Allocates a unique device context for each window in the class.</summary>
    OWNDC = 1 << 5,

    /// <summary>Allocates one device context to be shared by all windows in the class.</summary>
    CLASSDC = 1 << 6,

    /// <summary>Sets the clipping rectangle of the child window to that of the parent window so that the child can draw on the parent.</summary>
    PARENTDC = 1 << 7,

    /// <summary>Disables Close on the window menu.</summary>
    NOCLOSE = 1 << 9,

    /// <summary>Saves, as a bitmap, the portion of the screen image obscured by a window of this class.</summary>
    SAVEBITS = 1 << 11,

    /// <summary>Aligns the window's client area on a byte boundary (in the x direction).</summary>
    BYTEALIGNCLIENT = 1 << 12,

    /// <summary>Aligns the window on a byte boundary (in the x direction).</summary>
    BYTEALIGNWINDOW = 1 << 13,

    /// <summary>Indicates that the window class is an application global class.</summary>
    GLOBALCLASS = 1 << 14,

    /// <summary>Enables the drop shadow effect on a window.</summary>
    DROPSHADOW = 1 << 17,

    /// <summary>(Internal Use) IME window class.</summary>
    IME = 1 << 16,
}
