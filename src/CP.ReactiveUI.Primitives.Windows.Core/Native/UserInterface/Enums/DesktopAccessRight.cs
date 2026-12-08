// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Used to open a desktop.</summary>
[Flags]
public enum DesktopAccessRight
{
    /// <summary>No desktop access rights.</summary>
    None = 0,

    /// <summary>The DESKTOP_READOBJECTS value.</summary>
    DESKTOP_READOBJECTS = 1 << 0,

    /// <summary>The DESKTOP_CREATEWINDOW value.</summary>
    DESKTOP_CREATEWINDOW = 1 << 1,

    /// <summary>The DESKTOP_CREATEMENU value.</summary>
    DESKTOP_CREATEMENU = 1 << 2,

    /// <summary>The DESKTOP_HOOKCONTROL value.</summary>
    DESKTOP_HOOKCONTROL = 1 << 3,

    /// <summary>The DESKTOP_JOURNALRECORD value.</summary>
    DESKTOP_JOURNALRECORD = 1 << 4,

    /// <summary>The DESKTOP_JOURNALPLAYBACK value.</summary>
    DESKTOP_JOURNALPLAYBACK = 1 << 5,

    /// <summary>The DESKTOP_ENUMERATE value.</summary>
    DESKTOP_ENUMERATE = 1 << 6,

    /// <summary>The DESKTOP_WRITEOBJECTS value.</summary>
    DESKTOP_WRITEOBJECTS = 1 << 7,

    /// <summary>The DESKTOP_SWITCHDESKTOP value.</summary>
    DESKTOP_SWITCHDESKTOP = 1 << 8,

    /// <summary>The GENERIC_ALL value.</summary>
    GENERIC_ALL =
        DESKTOP_READOBJECTS
        | DESKTOP_CREATEWINDOW
        | DESKTOP_CREATEMENU
        | DESKTOP_HOOKCONTROL
        | DESKTOP_JOURNALRECORD
        | DESKTOP_JOURNALPLAYBACK
        | DESKTOP_ENUMERATE
        | DESKTOP_WRITEOBJECTS
        | DESKTOP_SWITCHDESKTOP,
}
