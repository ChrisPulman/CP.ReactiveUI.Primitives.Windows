// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Net.NetworkInformation;
using Windows.Win32;
using Windows.Win32.NetworkManagement.WiFi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Copies native Wi-Fi structures.</summary>
internal static unsafe class WirelessConverter
{
    /// <summary>The number of bytes in a hardware address.</summary>
    private const int AddressLength = 6;

    /// <summary>The longest network name in bytes.</summary>
    private const int MaximumSsidLength = 32;

    /// <summary>
    /// The size of the connection data that the library reads. The text of the profile follows it, and its length and the padding after it
    /// can differ, so a check of the whole structure could lose a notification.
    /// </summary>
    private static readonly int ConnectionDataSize = sizeof(WLAN_CONNECTION_NOTIFICATION_DATA) - sizeof(uint);

    /// <summary>Copies a connection.</summary>
    /// <param name="value">The native connection.</param>
    /// <returns>The copy.</returns>
    internal static WirelessConnection ToConnection(WLAN_CONNECTION_ATTRIBUTES* value)
    {
        var association = &value->wlanAssociationAttributes;
        var address = new byte[AddressLength];
        for (var index = 0; index < AddressLength; index++)
        {
            address[index] = association->dot11Bssid.Value[index];
        }

        return new(
            ToText(&association->dot11Ssid),
            value->strProfileName.ToString(),
            new(address),
            checked((int)association->wlanSignalQuality),
            association->ulRxRate,
            association->ulTxRate,
            (WirelessSecurity)(int)value->wlanSecurityAttributes.dot11AuthAlgorithm);
    }

    /// <summary>Copies a network.</summary>
    /// <param name="value">The native network.</param>
    /// <returns>The copy.</returns>
    internal static WirelessNetwork ToNetwork(WLAN_AVAILABLE_NETWORK* value) =>
        new(
            ToText(&value->dot11Ssid),
            value->strProfileName.ToString(),
            checked((int)value->wlanSignalQuality),
            value->bSecurityEnabled,
            (WirelessSecurity)(int)value->dot11DefaultAuthAlgorithm,
            (value->dwFlags & PInvoke.WLAN_AVAILABLE_NETWORK_CONNECTED) != 0,
            value->bNetworkConnectable,
            checked((int)value->uNumberOfBssids));

    /// <summary>Copies a notification.</summary>
    /// <param name="data">The native notification.</param>
    /// <returns>The change, or null when the library does not report this notification.</returns>
    internal static WirelessChange? ToChange(L2_NOTIFICATION_DATA* data)
    {
        var kind = (WirelessChangeKind)data->NotificationCode;
        switch (kind)
        {
            case WirelessChangeKind.Connecting or WirelessChangeKind.ConnectionCompleted or WirelessChangeKind.ConnectionAttemptFailed
                or WirelessChangeKind.Disconnecting or WirelessChangeKind.Disconnected when data->dwDataSize >= ConnectionDataSize:
            {
                var connection = (WLAN_CONNECTION_NOTIFICATION_DATA*)data->pData;
                return new(kind, data->InterfaceGuid, connection->strProfileName.ToString(), ToText(&connection->dot11Ssid), connection->wlanReasonCode);
            }

            case WirelessChangeKind.ScanFailed when data->dwDataSize >= sizeof(uint):
            {
                return new(kind, data->InterfaceGuid, string.Empty, string.Empty, *(uint*)data->pData);
            }

            case WirelessChangeKind.ScanCompleted or WirelessChangeKind.InterfaceArrived or WirelessChangeKind.InterfaceRemoved
                or WirelessChangeKind.ProfilesChanged or WirelessChangeKind.NetworksRefreshed:
            {
                return new(kind, data->InterfaceGuid, string.Empty, string.Empty, 0);
            }

            default:
            {
                return null;
            }
        }
    }

    /// <summary>Copies a network name. Windows does not define its encoding; almost all networks use UTF-8.</summary>
    /// <param name="ssid">The native name.</param>
    /// <returns>The name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ToText(DOT11_SSID* ssid) =>
        Encoding.UTF8.GetString(ssid->ucSSID.Value, checked((int)Math.Min(ssid->uSSIDLength, MaximumSsidLength)));
}
