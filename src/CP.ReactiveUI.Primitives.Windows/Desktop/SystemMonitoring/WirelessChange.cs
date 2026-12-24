// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reports one change of a Wi-Fi adapter.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="InterfaceId">The adapter.</param>
/// <param name="ProfileName">The profile for a connection change; otherwise, an empty string.</param>
/// <param name="Ssid">The network for a connection change; otherwise, an empty string.</param>
/// <param name="ReasonCode">The Windows WLAN_REASON_CODE for a connection change or a failed scan. Zero means success.</param>
[System.Diagnostics.DebuggerDisplay("{Kind} {Ssid,nq}")]
public readonly record struct WirelessChange(WirelessChangeKind Kind, Guid InterfaceId, string ProfileName, string Ssid, long ReasonCode)
{
    /// <summary>Gets whether the operation succeeded.</summary>
    public bool IsSuccess => ReasonCode == 0;
}
