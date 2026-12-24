// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines what happened to a Wi-Fi adapter. The values are those of the Windows WLAN_NOTIFICATION_ACM enumeration.</summary>
public enum WirelessChangeKind
{
    /// <summary>No change.</summary>
    None = 0,

    /// <summary>A scan ended, so the list of networks is up to date.</summary>
    ScanCompleted = 7,

    /// <summary>A scan failed.</summary>
    ScanFailed = 8,

    /// <summary>The adapter starts to connect.</summary>
    Connecting = 9,

    /// <summary>The attempt to connect ended. <see cref="WirelessChange.IsSuccess"/> tells whether the adapter is connected.</summary>
    ConnectionCompleted = 10,

    /// <summary>One attempt to connect failed. Windows may try again.</summary>
    ConnectionAttemptFailed = 11,

    /// <summary>An adapter was added or enabled.</summary>
    InterfaceArrived = 13,

    /// <summary>An adapter was removed or disabled.</summary>
    InterfaceRemoved = 14,

    /// <summary>A saved profile was added, changed, or deleted.</summary>
    ProfilesChanged = 15,

    /// <summary>The adapter starts to disconnect.</summary>
    Disconnecting = 20,

    /// <summary>The adapter is disconnected.</summary>
    Disconnected = 21,

    /// <summary>Windows updated the list of networks.</summary>
    NetworksRefreshed = 26,
}
