// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;

/// <summary>The connect states.</summary>
public enum ConnectStates
{
    /// <summary>WFActive: User logged on to WinStation.</summary>
    Active = 0,

    /// <summary>WFConnected: WinStation connected to client.</summary>
    Connected = 1,

    /// <summary>WFConnectQuery: In the process of connecting to client.</summary>
    ConnectQuery = 2,

    /// <summary>WFShadow: Shadowing another WinStation.</summary>
    Shadow = 3,

    /// <summary>WFDisconnected: WinStation logged on without client.</summary>
    Disconnected = 4,

    /// <summary>WFIdle: Waiting for client to connect.</summary>
    Idle = 5,

    /// <summary>WFListen: WinStation is listening for connection.</summary>
    Listen = 6,

    /// <summary>WFReset: WinStation is being reset.</summary>
    Reset = 7,

    /// <summary>WFDown: WinStation is down due to error.</summary>
    Down = 8,

    /// <summary>WFInit: WinStation in initialization.</summary>
    Init = 9,
}
