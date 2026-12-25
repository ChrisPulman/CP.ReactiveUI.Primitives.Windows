// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines how a Wi-Fi network checks its users. The values are those of the Windows DOT11_AUTH_ALGORITHM enumeration, and unknown values are kept.</summary>
public enum WirelessSecurity
{
    /// <summary>Windows did not report a method.</summary>
    None = 0,

    /// <summary>An open network.</summary>
    Open = 1,

    /// <summary>A shared WEP key.</summary>
    SharedKey = 2,

    /// <summary>WPA with a user account.</summary>
    WpaEnterprise = 3,

    /// <summary>WPA with a password.</summary>
    WpaPersonal = 4,

    /// <summary>WPA in an ad hoc network.</summary>
    WpaAdHoc = 5,

    /// <summary>WPA2 with a user account.</summary>
    Wpa2Enterprise = 6,

    /// <summary>WPA2 with a password.</summary>
    Wpa2Personal = 7,

    /// <summary>WPA3 with a user account and 192-bit security.</summary>
    Wpa3Enterprise192 = 8,

    /// <summary>WPA3 with a password.</summary>
    Wpa3Personal = 9,

    /// <summary>An open network that encrypts the traffic (OWE).</summary>
    EnhancedOpen = 10,

    /// <summary>WPA3 with a user account.</summary>
    Wpa3Enterprise = 11,
}
