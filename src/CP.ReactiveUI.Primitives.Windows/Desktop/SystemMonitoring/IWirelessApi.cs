// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.NetworkManagement.WiFi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines the native Wi-Fi functions one to one, so that tests can replace the hardware. Every method returns a Win32 error code.</summary>
internal unsafe interface IWirelessApi
{
    /// <summary>Opens a connection to the Wi-Fi service.</summary>
    /// <param name="client">Receives the handle.</param>
    /// <returns>The Win32 error code.</returns>
    uint Open(IntPtr* client);

    /// <summary>Closes a connection. It also ends the notifications of that connection and waits for a running one.</summary>
    /// <param name="client">The handle.</param>
    /// <returns>The Win32 error code.</returns>
    uint Close(IntPtr client);

    /// <summary>Frees memory that another function returned.</summary>
    /// <param name="memory">The memory.</param>
    void Free(void* memory);

    /// <summary>Lists the adapters.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaces">Receives the list, which the caller frees.</param>
    /// <returns>The Win32 error code.</returns>
    uint EnumerateInterfaces(IntPtr client, WLAN_INTERFACE_INFO_LIST** interfaces);

    /// <summary>Reads the current connection.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="connection">Receives the connection, which the caller frees.</param>
    /// <returns>The Win32 error code.</returns>
    uint QueryConnection(IntPtr client, Guid interfaceId, WLAN_CONNECTION_ATTRIBUTES** connection);

    /// <summary>Lists the networks in range.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="networks">Receives the list, which the caller frees.</param>
    /// <returns>The Win32 error code.</returns>
    uint GetNetworks(IntPtr client, Guid interfaceId, WLAN_AVAILABLE_NETWORK_LIST** networks);

    /// <summary>Lists the saved profiles.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="profiles">Receives the list, which the caller frees.</param>
    /// <returns>The Win32 error code.</returns>
    uint GetProfiles(IntPtr client, Guid interfaceId, WLAN_PROFILE_INFO_LIST** profiles);

    /// <summary>Starts a scan.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The Win32 error code.</returns>
    uint Scan(IntPtr client, Guid interfaceId);

    /// <summary>Starts to connect.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="profileName">The saved profile.</param>
    /// <returns>The Win32 error code.</returns>
    uint Connect(IntPtr client, Guid interfaceId, string profileName);

    /// <summary>Starts to disconnect.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The Win32 error code.</returns>
    uint Disconnect(IntPtr client, Guid interfaceId);

    /// <summary>Starts the notifications of the auto configuration module.</summary>
    /// <param name="client">The handle.</param>
    /// <param name="context">The value that the callback receives.</param>
    /// <returns>The Win32 error code.</returns>
    uint Register(IntPtr client, IntPtr context);
}
