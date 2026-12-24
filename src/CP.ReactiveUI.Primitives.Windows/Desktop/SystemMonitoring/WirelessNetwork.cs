// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes a Wi-Fi network in range. A network with more than one saved profile is in the list once for each profile.</summary>
/// <param name="Ssid">The name of the network, or an empty string when it is hidden.</param>
/// <param name="ProfileName">The saved profile for the network, or an empty string when there is none.</param>
/// <param name="SignalQuality">The signal quality from 0 to 100.</param>
/// <param name="IsSecured">Whether the network needs credentials or encrypts its traffic.</param>
/// <param name="Security">How the network checks its users.</param>
/// <param name="IsConnected">Whether the adapter is connected to this network.</param>
/// <param name="IsConnectable">Whether the adapter can connect to this network.</param>
/// <param name="AccessPointCount">The number of access points in range.</param>
[System.Diagnostics.DebuggerDisplay("{Ssid,nq} ({SignalQuality} %)")]
public sealed record WirelessNetwork(
    string Ssid,
    string ProfileName,
    int SignalQuality,
    bool IsSecured,
    WirelessSecurity Security,
    bool IsConnected,
    bool IsConnectable,
    int AccessPointCount);
