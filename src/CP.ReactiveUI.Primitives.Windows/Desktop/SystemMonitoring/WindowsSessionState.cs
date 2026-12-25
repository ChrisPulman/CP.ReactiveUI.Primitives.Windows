// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The connection state of a Windows session.</summary>
public enum WindowsSessionState
{
    /// <summary>A user is signed in and connected.</summary>
    Active = 0,

    /// <summary>A client is connected, but no user is signed in.</summary>
    Connected = 1,

    /// <summary>A client is connecting.</summary>
    ConnectQuery = 2,

    /// <summary>The session shows another session.</summary>
    Shadow = 3,

    /// <summary>A user is signed in, but no client is connected.</summary>
    Disconnected = 4,

    /// <summary>The session waits for a client.</summary>
    Idle = 5,

    /// <summary>The entry is a listener for new connections, not a user session.</summary>
    Listening = 6,

    /// <summary>The session is being reset.</summary>
    Reset = 7,

    /// <summary>The session failed.</summary>
    Down = 8,

    /// <summary>The session is starting.</summary>
    Initializing = 9,
}
