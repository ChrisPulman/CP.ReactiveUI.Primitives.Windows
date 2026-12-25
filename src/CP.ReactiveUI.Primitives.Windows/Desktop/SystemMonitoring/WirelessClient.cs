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

/// <summary>Reads and controls Wi-Fi adapters. Each call uses its own connection to the Wi-Fi service.</summary>
/// <param name="api">The native Wi-Fi functions.</param>
internal sealed unsafe class WirelessClient(IWirelessApi api)
{
    /// <summary>Gets the shared changes.</summary>
    internal IObservable<WirelessChange> Changes { get; } = NativeEventSubscription<WirelessChange>.Share("Wi-Fi", post => Watch(api, post));

    /// <summary>Reads the adapters and their connections.</summary>
    /// <returns>The adapters, or an empty list when the Wi-Fi service does not run.</returns>
    internal IReadOnlyList<WirelessInterface> Capture()
    {
        try
        {
            return Run(ReadInterfaces);
        }
        catch (NotSupportedException)
        {
            return [];
        }
    }

    /// <summary>Reads the networks in range.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The networks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IReadOnlyList<WirelessNetwork> GetNetworks(Guid interfaceId) => Run(client =>
    {
        WLAN_AVAILABLE_NETWORK_LIST* list = null;
        WirelessError.Check(api.GetNetworks(client, interfaceId, &list));
        try
        {
            var networks = new WirelessNetwork[checked((int)list->dwNumberOfItems)];
            var items = (WLAN_AVAILABLE_NETWORK*)&list->Network;
            for (var index = 0; index < networks.Length; index++)
            {
                networks[index] = WirelessConverter.ToNetwork(items + index);
            }

            return Array.AsReadOnly(networks);
        }
        finally
        {
            api.Free(list);
        }
    });

    /// <summary>Reads the names of the saved profiles.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The names.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IReadOnlyList<string> GetProfiles(Guid interfaceId) => Run(client =>
    {
        WLAN_PROFILE_INFO_LIST* list = null;
        WirelessError.Check(api.GetProfiles(client, interfaceId, &list));
        try
        {
            var names = new string[checked((int)list->dwNumberOfItems)];
            var items = (WLAN_PROFILE_INFO*)&list->ProfileInfo;
            for (var index = 0; index < names.Length; index++)
            {
                names[index] = items[index].strProfileName.ToString();
            }

            return Array.AsReadOnly(names);
        }
        finally
        {
            api.Free(list);
        }
    });

    /// <summary>Starts a scan.</summary>
    /// <param name="interfaceId">The adapter.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Scan(Guid interfaceId) => WirelessError.Check(Run(client => api.Scan(client, interfaceId)));

    /// <summary>Starts to connect.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="profileName">The saved profile.</param>
    internal void Connect(Guid interfaceId, string profileName)
    {
        Throw.IfNullOrWhiteSpace(profileName, nameof(profileName));
        WirelessError.Check(Run(client => api.Connect(client, interfaceId, profileName)));
    }

    /// <summary>Disconnects an adapter.</summary>
    /// <param name="interfaceId">The adapter.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Disconnect(Guid interfaceId) => WirelessError.Check(Run(client => api.Disconnect(client, interfaceId)));

    /// <summary>Registers for changes.</summary>
    /// <param name="api">The native Wi-Fi functions.</param>
    /// <param name="post">Stores a change.</param>
    /// <returns>The registration.</returns>
    /// <exception cref="NotSupportedException">This installation of Windows has no Wi-Fi service, or it does not run.</exception>
    private static WirelessWatcher Watch(IWirelessApi api, Action<WirelessChange> post) => new(api, post);

    /// <summary>Opens a connection for one operation.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <returns>The result.</returns>
    /// <exception cref="NotSupportedException">This installation of Windows has no Wi-Fi service, or it does not run.</exception>
    private T Run<T>(Func<IntPtr, T> operation)
    {
        using var client = WirelessClientHandle.Open(api);
        return client.Use(operation);
    }

    /// <summary>Reads the adapters.</summary>
    /// <param name="client">The connection to the Wi-Fi service.</param>
    /// <returns>The adapters.</returns>
    private IReadOnlyList<WirelessInterface> ReadInterfaces(IntPtr client)
    {
        WLAN_INTERFACE_INFO_LIST* list = null;
        WirelessError.Check(api.EnumerateInterfaces(client, &list));
        try
        {
            var interfaces = new WirelessInterface[checked((int)list->dwNumberOfItems)];
            var items = (WLAN_INTERFACE_INFO*)&list->InterfaceInfo;
            for (var index = 0; index < interfaces.Length; index++)
            {
                var item = items + index;
                var id = item->InterfaceGuid;
                var state = (WirelessInterfaceState)(int)item->isState;
                var connection = state == WirelessInterfaceState.Connected
                    ? MonitoringResult<WirelessConnection>.Capture(() => ReadConnection(client, id))
                    : null;
                interfaces[index] = new(
                    id,
                    item->strInterfaceDescription.ToString(),
                    state,
                    connection?.Value,
                    connection?.Status ?? MonitoringStatus.Unavailable);
            }

            return Array.AsReadOnly(interfaces);
        }
        finally
        {
            api.Free(list);
        }
    }

    /// <summary>Reads the current connection of an adapter.</summary>
    /// <param name="client">The connection to the Wi-Fi service.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The connection.</returns>
    private WirelessConnection ReadConnection(IntPtr client, Guid interfaceId)
    {
        WLAN_CONNECTION_ATTRIBUTES* connection = null;
        WirelessError.Check(api.QueryConnection(client, interfaceId, &connection));
        try
        {
            return WirelessConverter.ToConnection(connection);
        }
        finally
        {
            api.Free(connection);
        }
    }
}
