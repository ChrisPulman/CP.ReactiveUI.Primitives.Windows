// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif
/// <summary>
///     A set of bit flags that specify various aspects of mouse motion and button clicks.
///     The bits in this member can be any reasonable combination of the following values.
///     The bit flags that specify mouse button status are set to indicate changes in status, not ongoing conditions.
///     For example, if the left mouse button is pressed and held down,
///     MOUSEEVENTF_LEFTDOWN is set when the left button is first pressed, but not for subsequent motions.
///     Similarly, MOUSEEVENTF_LEFTUP is set only when the button is first released.
///     You cannot specify both the MOUSEEVENTF_WHEEL flag and either MOUSEEVENTF_XDOWN or MOUSEEVENTF_XUP flags
///     simultaneously
///     in the flags parameter, because they both require use of the mouseData field.
///     See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/ms646273(v=vs.85).aspx"></a>
/// </summary>
[Flags]
public enum MouseEventFlags
{
    /// <summary>Default value.</summary>
    None = 0,
    /// <summary>Movement occurred.</summary>
    Move = 1 << 0,
    /// <summary>The left button was pressed.</summary>
    LeftDown = 1 << 1,
    /// <summary>The left button was released.</summary>
    LeftUp = 1 << 2,
    /// <summary>The right button was pressed.</summary>
    RightDown = 1 << 3,
    /// <summary>The right button was released.</summary>
    RightUp = 1 << 4,
    /// <summary>The middle button was pressed.</summary>
    MiddleDown = 1 << 5,
    /// <summary>The middle button was released.</summary>
    MiddleUp = 1 << 6,
    /// <summary>An X button was pressed.</summary>
    XDown = 1 << 7,
    /// <summary>An X button was released.</summary>
    XUp = 1 << 8,
    /// <summary>The wheel was moved, if the mouse has a wheel. The amount of movement is specified in mouseData.</summary>
    Wheel = 1 << 11,
    /// <summary>
    ///     The wheel was moved horizontally, if the mouse has a wheel.
    ///     The amount of movement is specified in mouseData.
    ///     Windows XP/2000:  This value is not supported.
    /// </summary>
    HorizontalWheel = 1 << 12,
    /// <summary>
    ///     The WM_MOUSEMOVE messages will not be coalesced. The default behavior is to coalesce WM_MOUSEMOVE messages.
    ///     Windows XP/2000:  This value is not supported.
    /// </summary>
    MoveNocoalesce = 1 << 13,
    /// <summary>Maps coordinates to the entire desktop. Must be used with MOUSEEVENTF_ABSOLUTE.</summary>
    Virtualdesk = 1 << 14,
    /// <summary>
    ///     The dx and dy members contain normalized absolute coordinates.
    ///     If the flag is not set, dxand dy contain relative data (the change in position since the last reported position).
    ///     This flag can be set, or not set, regardless of what kind of mouse or other pointing device, if any, is connected
    ///     to the system.
    ///     For further information about relative mouse motion, see the following Remarks section.
    /// </summary>
    Absolute = 1 << 15,
}
