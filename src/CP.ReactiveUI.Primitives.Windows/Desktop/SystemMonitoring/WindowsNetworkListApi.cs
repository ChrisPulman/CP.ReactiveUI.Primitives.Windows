// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.CodeAnalysis;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Networking.NetworkListManager;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads the Windows network list. Every call runs in the multithreaded apartment.</summary>
/// <param name="createManager">Creates an INetworkListManager reference, which the caller releases.</param>
internal sealed unsafe class WindowsNetworkListApi(Func<IntPtr> createManager) : INetworkListApi
{
    /// <summary>The part of the cost that contains the level.</summary>
    private const uint CostLevelMask = 0xFFFF;

    /// <summary>The logger.</summary>
    private static readonly HostLogger Log = new(typeof(NetworkMonitoring));

    /// <summary>Gets the network list of this computer.</summary>
    internal static WindowsNetworkListApi Instance { get; } = new(CreateManager);

    /// <summary>Gets a value indicating whether this Windows version has the cost interface. Windows 7 does not.</summary>
#if NET
    [System.Runtime.Versioning.SupportedOSPlatformGuard("windows8.0")]
#endif
    private static bool HasCostManager => WindowsVersion.IsWindows8OrLater;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NetworkConnectivity ReadConnectivity() => ComApartment.Run(() =>
    {
        var manager = (INetworkListManager*)createManager();
        try
        {
            NLM_CONNECTIVITY connectivity;
            NativeError.ThrowIfFailed(manager->GetConnectivity(&connectivity));
            var cost = ReadCost(manager);
            return new NetworkConnectivity(
                ToIpv4Reach(connectivity),
                ToIpv6Reach(connectivity),
                ToCostLevel(cost),
                Has(cost, NLM_CONNECTION_COST.NLM_CONNECTION_COST_APPROACHINGDATALIMIT),
                Has(cost, NLM_CONNECTION_COST.NLM_CONNECTION_COST_OVERDATALIMIT),
                Has(cost, NLM_CONNECTION_COST.NLM_CONNECTION_COST_ROAMING));
        }
        finally
        {
            _ = manager->Release();
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<NetworkProfile> ReadNetworks() => ComApartment.Run(() =>
    {
        List<NetworkProfile> networks = [];
        var manager = (INetworkListManager*)createManager();
        IEnumNetworks* items = null;
        try
        {
            NativeError.ThrowIfFailed(manager->GetNetworks(NLM_ENUM_NETWORK.NLM_ENUM_NETWORK_CONNECTED, &items));
            while (TryReadNext(items, out var network, out var status))
            {
                if (status.Succeeded)
                {
                    networks.Add(network);
                    continue;
                }

                // Windows does not document the error of a removed network. An error of the whole list also stops the manager.
                NLM_CONNECTIVITY connectivity;
                NativeError.ThrowIfFailed(manager->GetConnectivity(&connectivity));
                Log.NetworkSkipped(network.Id, status.Value);
            }
        }
        finally
        {
            if (items is not null)
            {
                _ = items->Release();
            }

            _ = manager->Release();
        }

        return networks.AsReadOnly();
    });

    /// <inheritdoc />
    public INativeEventSource<NetworkListChange> Watch(Action<NetworkListChange> post)
    {
        var manager = (INetworkListManager*)createManager();
        try
        {
            IConnectionPointContainer* container;
            NativeError.ThrowIfFailed(Query(manager, IConnectionPointContainer.IID_Guid, (void**)&container));
            return new NetworkListWatcher(container, post);
        }
        finally
        {
            _ = manager->Release();
        }
    }

    /// <summary>Converts the IPv4 part of the connectivity flags.</summary>
    /// <param name="connectivity">The flags.</param>
    /// <returns>The reach.</returns>
    internal static NetworkReach ToIpv4Reach(NLM_CONNECTIVITY connectivity) => connectivity switch
    {
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_INTERNET) => NetworkReach.Internet,
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_LOCALNETWORK) => NetworkReach.LocalNetwork,
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_SUBNET) => NetworkReach.Subnet,
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_NOTRAFFIC) => NetworkReach.NoTraffic,
        _ => NetworkReach.None,
    };

    /// <summary>Converts the IPv6 part of the connectivity flags.</summary>
    /// <param name="connectivity">The flags.</param>
    /// <returns>The reach.</returns>
    internal static NetworkReach ToIpv6Reach(NLM_CONNECTIVITY connectivity) => connectivity switch
    {
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_INTERNET) => NetworkReach.Internet,
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_LOCALNETWORK) => NetworkReach.LocalNetwork,
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_SUBNET) => NetworkReach.Subnet,
        _ when Has(connectivity, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_NOTRAFFIC) => NetworkReach.NoTraffic,
        _ => NetworkReach.None,
    };

    /// <summary>Converts the cost level.</summary>
    /// <param name="cost">The cost flags.</param>
    /// <returns>The level.</returns>
    internal static NetworkCostLevel ToCostLevel(uint cost) => (NLM_CONNECTION_COST)(cost & CostLevelMask) switch
    {
        NLM_CONNECTION_COST.NLM_CONNECTION_COST_UNRESTRICTED => NetworkCostLevel.Unrestricted,
        NLM_CONNECTION_COST.NLM_CONNECTION_COST_FIXED => NetworkCostLevel.Fixed,
        NLM_CONNECTION_COST.NLM_CONNECTION_COST_VARIABLE => NetworkCostLevel.Variable,
        _ => NetworkCostLevel.Unknown,
    };

    /// <summary>Creates the network list manager of Windows.</summary>
    /// <returns>The reference.</returns>
    private static IntPtr CreateManager()
    {
        NativeError.ThrowIfFailed(NetworkListManager.CreateInstance<INetworkListManager>(out var manager));
        return (IntPtr)manager;
    }

    /// <summary>Requests another interface of the manager.</summary>
    /// <param name="manager">The network list manager.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static HRESULT Query(INetworkListManager* manager, Guid interfaceId, void** result) => manager->QueryInterface(&interfaceId, result);

    /// <summary>Reads the cost of the connection.</summary>
    /// <param name="manager">The network list manager.</param>
    /// <returns>The flags, or zero when Windows cannot tell the cost.</returns>
    private static uint ReadCost(INetworkListManager* manager)
    {
        INetworkCostManager* costs;
        if (!HasCostManager || Query(manager, INetworkCostManager.IID_Guid, (void**)&costs).Failed)
        {
            return 0;
        }

        uint cost;
        var status = costs->GetCost(&cost, null);
        _ = costs->Release();
        return status.Succeeded ? cost : 0;
    }

    /// <summary>Reads the next network of the list.</summary>
    /// <param name="items">The networks.</param>
    /// <param name="profile">Receives the description. Only its identifier is valid when the status is a failure.</param>
    /// <param name="status">Receives the first failure for the values of the network, or a success.</param>
    /// <returns><see langword="false"/> at the end of the list.</returns>
    private static bool TryReadNext(IEnumNetworks* items, [NotNullWhen(true)] out NetworkProfile? profile, out HRESULT status)
    {
        INetwork* network;
        uint count;
        profile = null;
        status = items->Next(1, &network, &count);
        NativeError.ThrowIfFailed(status);
        if (status != HRESULT.S_OK)
        {
            return false;
        }

        try
        {
            profile = Read(network, out status);
            return true;
        }
        finally
        {
            _ = network->Release();
        }
    }

    /// <summary>Reads the values of a network.</summary>
    /// <param name="network">The network.</param>
    /// <param name="status">Receives the first failure, or a success. The identifier has no part in it, because Windows returns it also for a removed network.</param>
    /// <returns>The description. Only its identifier is valid after a failure.</returns>
    private static NetworkProfile Read(INetwork* network, out HRESULT status)
    {
        Guid id;
        BSTR name = default;
        BSTR description = default;
        NLM_NETWORK_CATEGORY category = default;
        NLM_CONNECTIVITY connectivity = default;
        NativeError.ThrowIfFailed(network->GetNetworkId(&id));
        status = network->GetCategory(&category);
        status = status.Failed ? status : network->GetConnectivity(&connectivity);
        status = status.Failed ? status : network->GetName(&name);
        status = status.Failed ? status : network->GetDescription(&description);
        return new(id, Take(name), Take(description), (NetworkCategory)category, ToIpv4Reach(connectivity), ToIpv6Reach(connectivity));
    }

    /// <summary>Copies and frees a string that Windows allocated.</summary>
    /// <param name="text">The string, which is null when it is empty.</param>
    /// <returns>The copy.</returns>
    private static string Take(BSTR text)
    {
        var result = text.ToString() ?? string.Empty;
        PInvoke.SysFreeString(text);
        return result;
    }

    /// <summary>Determines whether a connectivity flag is set.</summary>
    /// <param name="value">The flags.</param>
    /// <param name="flag">The flag.</param>
    /// <returns><see langword="true"/> when the flag is set.</returns>
    private static bool Has(NLM_CONNECTIVITY value, NLM_CONNECTIVITY flag) => ((int)value & (int)flag) != 0;

    /// <summary>Determines whether a cost flag is set.</summary>
    /// <param name="value">The flags.</param>
    /// <param name="flag">The flag.</param>
    /// <returns><see langword="true"/> when the flag is set.</returns>
    private static bool Has(uint value, NLM_CONNECTION_COST flag) => (value & (uint)flag) != 0;
}
