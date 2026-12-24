// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>GetWindowsDisplayAffinity Enum values are described here: https://docs.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity.</summary>
public enum WindowDisplayAffinity
{
    /// <summary>Non affinity.</summary>
    None = 0,

    /// <summary>Enable window contents to be displayed on a monitor.</summary>
    Monitor = 1,

    /// <summary>The window is displayed on a monitor and is left out of screen captures. Windows 10 version 2004 and later.</summary>
    ExcludeFromCapture = 17,
}
