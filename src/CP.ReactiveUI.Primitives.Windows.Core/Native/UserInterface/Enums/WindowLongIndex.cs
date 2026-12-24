// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Get/Set WindowLong Enum See: http://msdn.microsoft.com/en-us/library/ms633591.aspx.</summary>
public enum WindowLongIndex
{
    /// <summary>Sets the user data associated with the window. This data is intended for use by the application that created the window. Its value is initially zero.</summary>
    GWL_USERDATA = -21,

    /// <summary>Sets a new extended window style.</summary>
    GWL_EXSTYLE = -20,

    /// <summary>Sets a new window style.</summary>
    GWL_STYLE = -16,

    /// <summary>Sets a new identifier of the child window. The window cannot be a top-level window.</summary>
    GWL_ID = -12,

    /// <summary>Gets or sets the owner of a top-level window, or the parent of a child window. Use SetParent to change the parent of a child window.</summary>
    GWLP_HWNDPARENT = -8,

    /// <summary>Sets a new application instance handle.</summary>
    GWL_HINSTANCE = -6,

    /// <summary>Sets a new address for the window procedure. You cannot change this attribute if the window does not belong to the same process as the calling thread.</summary>
    GWL_WNDPROC = -4,

    /// <summary>No window long index.</summary>
    None = 0,
}
