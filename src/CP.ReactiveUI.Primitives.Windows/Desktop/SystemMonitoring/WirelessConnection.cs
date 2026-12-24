// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Net.NetworkInformation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes the current connection of a Wi-Fi adapter.</summary>
/// <param name="Ssid">The name of the network.</param>
/// <param name="ProfileName">The saved profile of the connection, or an empty string.</param>
/// <param name="AccessPoint">The hardware address of the access point.</param>
/// <param name="SignalQuality">The signal quality from 0 to 100.</param>
/// <param name="ReceiveKilobitsPerSecond">The receiving rate.</param>
/// <param name="TransmitKilobitsPerSecond">The transmission rate.</param>
/// <param name="Security">How the network checks its users.</param>
[System.Diagnostics.DebuggerDisplay("{Ssid,nq} ({SignalQuality} %)")]
public sealed record WirelessConnection(
    string Ssid,
    string ProfileName,
    PhysicalAddress AccessPoint,
    int SignalQuality,
    long ReceiveKilobitsPerSecond,
    long TransmitKilobitsPerSecond,
    WirelessSecurity Security);
