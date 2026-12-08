// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;

/// <summary>Defines session change events for the <see cref="F:CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages.WM_WTSSESSION_CHANGE" /> message.</summary>
public enum WtsSessionChangeEvents
{
    /// <summary>No session change event was specified.</summary>
    None = 0,

    /// <summary>A session was connected to the console terminal.</summary>
    WTS_CONSOLE_CONNECT = 1,

    /// <summary>A session was disconnected from the console terminal.</summary>
    WTS_CONSOLE_DISCONNECT = 2,

    /// <summary>A session was connected to the remote terminal.</summary>
    WTS_REMOTE_CONNECT = 3,

    /// <summary>A session was disconnected from the remote terminal.</summary>
    WTS_REMOTE_DISCONNECT = 4,

    /// <summary>A user has logged on to the session.</summary>
    WTS_SESSION_LOGON = 5,

    /// <summary>A user has logged off the session.</summary>
    WTS_SESSION_LOGOFF = 6,

    /// <summary>A session has been locked.</summary>
    WTS_SESSION_LOCK = 7,

    /// <summary>A session has been unlocked.</summary>
    WTS_SESSION_UNLOCK = 8,

    /// <summary>A session has changed its remote controlled status.</summary>
    WTS_SESSION_REMOTE_CONTROL = 9,

    /// <summary>A session was created.</summary>
    WTS_SESSION_CREATE = 10,

    /// <summary>A session was terminated.</summary>
    WTS_SESSION_TERMINATE = 11,
}
