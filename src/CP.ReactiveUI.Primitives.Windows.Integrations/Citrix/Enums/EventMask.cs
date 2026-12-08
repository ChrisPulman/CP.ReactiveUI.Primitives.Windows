// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;

/// <summary>
/// XenApp Server creates ICA connections dynamically as needed. The following table lists and describes
/// the events (possible values for EventMask), and indicates the flags triggered by the event.
/// </summary>
[Flags]
public enum EventMask
{
    /// <summary>WF_EVENT_NONE: No event (this event is used only as a return value in pEventFlags).</summary>
    None = 0x00000000,

    /// <summary>WF_EVENT_CREATE: New ICA session created Create, State Change, All.</summary>
    Create = 1 << 0,

    /// <summary>WF_EVENT_DELETE: Existing ICA session deleted Delete, State Change, All.</summary>
    Delete = 1 << 1,

    /// <summary>WF_EVENT_LOGON: User logon to system (from console or WinStation) Logon, State Change, All.</summary>
    Logon = 1 << 5,

    /// <summary>WF_EVENT_LOGOFF: User logoff to system (from console or WinStation) Logoff, State Change, All.</summary>
    Logoff = 1 << 6,

    /// <summary>WF_EVENT_CONNECT: ICA session connect from client Connect, State Change, All.</summary>
    Connect = 1 << 3,

    /// <summary>
    /// WF_EVENT_DISCONNECT: ICA session disconnect from client Disconnect, State Event Description Flags triggered Change,
    /// All.
    /// </summary>
    Disconnect = 1 << 4,

    /// <summary>WF_EVENT_RENAME: Existing ICA session renamed Rename, All.</summary>
    Rename = 1 << 2,

    /// <summary>
    /// WF_EVENT_STATECHANGE: ICA session state change (this event is triggered when WF_CONNECTSTATE_CLASS (defined in
    /// Wfapi.h) changes).
    /// </summary>
    StateChange = 1 << 7,

    /// <summary>
    /// WF_EVENT_LICENSE: License state change (this event is triggered when a license is added or deleted using License
    /// Manager) License, All.
    /// </summary>
    License = 1 << 8,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00000200 = 1 << 9,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00000400 = 1 << 10,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00000800 = 1 << 11,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00001000 = 1 << 12,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00002000 = 1 << 13,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00004000 = 1 << 14,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00008000 = 1 << 15,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00010000 = 1 << 16,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00020000 = 1 << 17,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00040000 = 1 << 18,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00080000 = 1 << 19,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00100000 = 1 << 20,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00200000 = 1 << 21,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00400000 = 1 << 22,

    /// <summary>Reserved event mask bit.</summary>
    Reserved00800000 = 1 << 23,

    /// <summary>Reserved event mask bit.</summary>
    Reserved01000000 = 1 << 24,

    /// <summary>Reserved event mask bit.</summary>
    Reserved02000000 = 1 << 25,

    /// <summary>Reserved event mask bit.</summary>
    Reserved04000000 = 1 << 26,

    /// <summary>Reserved event mask bit.</summary>
    Reserved08000000 = 1 << 27,

    /// <summary>Reserved event mask bit.</summary>
    Reserved10000000 = 1 << 28,

    /// <summary>Reserved event mask bit.</summary>
    Reserved20000000 = 1 << 29,

    /// <summary>Reserved event mask bit.</summary>
    Reserved40000000 = 1 << 30,

    /// <summary>
    /// WF_EVENT_ALL: Wait for any event type WF_EVENT_FLUSH Unblock all waiting events(this event is used only as an
    /// EventMask).
    /// </summary>
    All = Create | Delete | Rename | Connect | Disconnect | Logon | Logoff | StateChange | License
        | Reserved00000200 | Reserved00000400 | Reserved00000800 | Reserved00001000 | Reserved00002000
        | Reserved00004000 | Reserved00008000 | Reserved00010000 | Reserved00020000 | Reserved00040000
        | Reserved00080000 | Reserved00100000 | Reserved00200000 | Reserved00400000 | Reserved00800000
        | Reserved01000000 | Reserved02000000 | Reserved04000000 | Reserved08000000 | Reserved10000000
        | Reserved20000000 | Reserved40000000,
}
