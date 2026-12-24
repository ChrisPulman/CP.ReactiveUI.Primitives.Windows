// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines the state of a Wi-Fi adapter.</summary>
public enum WirelessInterfaceState
{
    /// <summary>The adapter is not ready, for example because the radio is off.</summary>
    NotReady = 0,

    /// <summary>The adapter is connected to a network.</summary>
    Connected = 1,

    /// <summary>The adapter is the first member of an ad hoc network.</summary>
    AdHocNetworkFormed = 2,

    /// <summary>The adapter disconnects.</summary>
    Disconnecting = 3,

    /// <summary>The adapter is not connected.</summary>
    Disconnected = 4,

    /// <summary>The adapter contacts a network.</summary>
    Associating = 5,

    /// <summary>Windows looks for the settings of the network.</summary>
    Discovering = 6,

    /// <summary>The network checks the credentials.</summary>
    Authenticating = 7,
}
