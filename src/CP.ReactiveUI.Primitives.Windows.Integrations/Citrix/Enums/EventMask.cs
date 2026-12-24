// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;

/// <summary>The session events that WFWaitSystemEvent waits for and returns.</summary>
/// <remarks>One change can return several events. Citrix documents which events belong together; the members name them.</remarks>
[Flags]
public enum EventMask
{
    /// <summary>WF_EVENT_NONE: no event. This is only a return value.</summary>
    None = 0x00000000,

    /// <summary>WF_EVENT_CREATE: an ICA session was created. Also returns <see cref="StateChange" />.</summary>
    Create = 1 << 0,

    /// <summary>WF_EVENT_DELETE: an ICA session was deleted. Also returns <see cref="StateChange" />.</summary>
    Delete = 1 << 1,

    /// <summary>WF_EVENT_LOGON: a user logged on. Also returns <see cref="StateChange" />.</summary>
    Logon = 1 << 5,

    /// <summary>WF_EVENT_LOGOFF: a user logged off. Also returns <see cref="Delete" /> and <see cref="StateChange" />.</summary>
    Logoff = 1 << 6,

    /// <summary>WF_EVENT_CONNECT: a client connected to an ICA session. Also returns <see cref="StateChange" />.</summary>
    Connect = 1 << 3,

    /// <summary>WF_EVENT_DISCONNECT: a client disconnected from an ICA session. Also returns <see cref="StateChange" />.</summary>
    Disconnect = 1 << 4,

    /// <summary>WF_EVENT_RENAME: an ICA session was renamed.</summary>
    Rename = 1 << 2,

    /// <summary>WF_EVENT_STATECHANGE: the connection state of an ICA session changed, see <see cref="ConnectStates" />.</summary>
    StateChange = 1 << 7,

    /// <summary>WF_EVENT_LICENSE: a license was added or deleted with License Manager.</summary>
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

    /// <summary>WF_EVENT_ALL: Wait for any event type.</summary>
    All = Create | Delete | Rename | Connect | Disconnect | Logon | Logoff | StateChange | License
        | Reserved00000200 | Reserved00000400 | Reserved00000800 | Reserved00001000 | Reserved00002000
        | Reserved00004000 | Reserved00008000 | Reserved00010000 | Reserved00020000 | Reserved00040000
        | Reserved00080000 | Reserved00100000 | Reserved00200000 | Reserved00400000 | Reserved00800000
        | Reserved01000000 | Reserved02000000 | Reserved04000000 | Reserved08000000 | Reserved10000000
        | Reserved20000000 | Reserved40000000,
}
