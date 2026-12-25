// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif
using TUnit.Assertions.Enums;
using Windows.Win32.Networking.NetworkListManager;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the network list is read and observed through COM.</summary>
public sealed class WindowsNetworkListApiTests
{
    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The status for a missing network.</summary>
    private const int NoNetwork = unchecked((int)0x800704C6);

    /// <summary>The number of notifications that the callbacks of all three interfaces have.</summary>
    private const int NotificationCount = 7;

    /// <summary>Verifies the reach, the cost level and the cost flags are converted, and all references are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadConnectivity_ConvertsFlagsAsync()
    {
        using var native = new NetworkListStub
        {
            Connectivity = Combine(NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_INTERNET, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_SUBNET),
            Cost = Combine(NLM_CONNECTION_COST.NLM_CONNECTION_COST_FIXED, NLM_CONNECTION_COST.NLM_CONNECTION_COST_ROAMING),
        };
        var api = new WindowsNetworkListApi(native.Create);

        var roaming = api.ReadConnectivity();
        native.Cost = Combine(NLM_CONNECTION_COST.NLM_CONNECTION_COST_UNRESTRICTED, NLM_CONNECTION_COST.NLM_CONNECTION_COST_APPROACHINGDATALIMIT);
        var approaching = api.ReadConnectivity();
        native.Cost = Combine(NLM_CONNECTION_COST.NLM_CONNECTION_COST_VARIABLE, NLM_CONNECTION_COST.NLM_CONNECTION_COST_OVERDATALIMIT);
        var over = api.ReadConnectivity();

        await Assert.That(roaming).IsEqualTo(new(NetworkReach.Internet, NetworkReach.Subnet, NetworkCostLevel.Fixed, false, false, true));
        await Assert.That(approaching).IsEqualTo(new(NetworkReach.Internet, NetworkReach.Subnet, NetworkCostLevel.Unrestricted, true, false, false));
        await Assert.That(over).IsEqualTo(new(NetworkReach.Internet, NetworkReach.Subnet, NetworkCostLevel.Variable, false, true, false));
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies the cost is unknown when Windows cannot tell it, has no cost interface, or is too old for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task ReadConnectivity_NoCost_IsUnknownAsync()
    {
        using var native = new NetworkListStub { Cost = (uint)NLM_CONNECTION_COST.NLM_CONNECTION_COST_FIXED };
        using var withoutCosts = new NetworkListStub(hasCosts: false) { Cost = native.Cost };
        NetworkConnectivity windows7;
        using (WindowsVersion.OverrideVersionProviderForTesting(static () => new(Six, 1)))
        {
            windows7 = new WindowsNetworkListApi(native.Create).ReadConnectivity();
        }

        native.Failures[nameof(INetworkCostManager.GetCost)] = NoNetwork;

        await Assert.That(windows7.Cost).IsEqualTo(NetworkCostLevel.Unknown);
        await Assert.That(new WindowsNetworkListApi(native.Create).ReadConnectivity()).IsEqualTo(windows7);
        await Assert.That(new WindowsNetworkListApi(withoutCosts.Create).ReadConnectivity()).IsEqualTo(windows7);
        await Assert.That(native.IsReleased).IsTrue();
        await Assert.That(withoutCosts.IsReleased).IsTrue();
    }

    /// <summary>Verifies a failure is reported with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadConnectivity_Fails_ThrowsAsync()
    {
        using var native = new NetworkListStub();
        native.Failures[nameof(INetworkListManager.GetConnectivity)] = AccessDenied;

        var error = await Assert.That(() => new WindowsNetworkListApi(native.Create).ReadConnectivity()).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies the best flag of each protocol decides, and the flags of the other protocol are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToReach_ConvertsEachFlagAsync()
    {
        NLM_CONNECTIVITY[] ipv4 =
        [
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_DISCONNECTED,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_NOTRAFFIC,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_SUBNET,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_LOCALNETWORK,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_INTERNET,
        ];
        NLM_CONNECTIVITY[] ipv6 =
        [
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_DISCONNECTED,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_NOTRAFFIC,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_SUBNET,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_LOCALNETWORK,
            NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_INTERNET,
        ];
        NetworkReach[] expected = [NetworkReach.None, NetworkReach.NoTraffic, NetworkReach.Subnet, NetworkReach.LocalNetwork, NetworkReach.Internet];

        await Assert.That(Array.ConvertAll(ipv4, WindowsNetworkListApi.ToIpv4Reach)).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(Array.ConvertAll(ipv6, WindowsNetworkListApi.ToIpv6Reach)).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(Array.TrueForAll(ipv4, static flag => WindowsNetworkListApi.ToIpv6Reach(flag) == NetworkReach.None)).IsTrue();
        await Assert.That(Array.TrueForAll(ipv6, static flag => WindowsNetworkListApi.ToIpv4Reach(flag) == NetworkReach.None)).IsTrue();
        await Assert.That(WindowsNetworkListApi.ToIpv4Reach(Combine(NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_SUBNET, NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_INTERNET)))
            .IsEqualTo(NetworkReach.Internet);
    }

    /// <summary>Verifies every notification of the three interfaces is stored, and all registrations end with the source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_NativeCallbacks_ReportChangedPartAsync()
    {
        using var native = new NetworkListStub();
        List<NetworkListChange> changes = [];
        using (var source = new WindowsNetworkListApi(native.Create).Watch(changes.Add))
        {
            source.Prepare(NetworkListChange.Cost);
            SendEveryNotification(native);
        }

        await Assert.That(changes.Count).IsEqualTo(NotificationCount);
        await Assert.That(changes).IsEquivalentTo(
            [
                NetworkListChange.Connectivity,
                NetworkListChange.Networks,
                NetworkListChange.Networks,
                NetworkListChange.Networks,
                NetworkListChange.Networks,
                NetworkListChange.Cost,
                NetworkListChange.Cost,
            ],
            CollectionOrdering.Matching);
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies a computer without cost notifications reports the other changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_NoCostNotifications_RegistersOthersAsync()
    {
        using var native = new NetworkListStub(hasCosts: false);
        using (new WindowsNetworkListApi(native.Create).Watch(static _ => { }))
        {
            await Assert.That(native.Points[NetworkListStub.ManagerEvents].Callback).IsNotEqualTo(IntPtr.Zero);
            await Assert.That(native.Points[NetworkListStub.NetworkEvents].Callback).IsNotEqualTo(IntPtr.Zero);
        }

        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies a missing connection point and a rejected registration end the registrations that already exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_Fails_ReleasesRegistrationsAsync()
    {
        using var missing = new NetworkListStub();
        missing.Points[NetworkListStub.NetworkEvents].Dispose();
        _ = missing.Points.Remove(NetworkListStub.NetworkEvents);
        using var rejected = new NetworkListStub();
        rejected.Points[NetworkListStub.NetworkEvents].Status = AccessDenied;

        await Assert.That(() => new WindowsNetworkListApi(missing.Create).Watch(static _ => { })).ThrowsExactly<NativeWin32Exception>();
        var error = await Assert.That(() => new WindowsNetworkListApi(rejected.Create).Watch(static _ => { })).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(missing.IsReleased).IsTrue();
        await Assert.That(rejected.IsReleased).IsTrue();
    }

    /// <summary>Combines two flags of the reach.</summary>
    /// <param name="first">The first flag.</param>
    /// <param name="second">The second flag.</param>
    /// <returns>Both flags.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NLM_CONNECTIVITY Combine(NLM_CONNECTIVITY first, NLM_CONNECTIVITY second) => (NLM_CONNECTIVITY)((int)first | (int)second);

    /// <summary>Combines a level and a flag of the cost.</summary>
    /// <param name="level">The level.</param>
    /// <param name="flag">The flag.</param>
    /// <returns>The native cost.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Combine(NLM_CONNECTION_COST level, NLM_CONNECTION_COST flag) => (uint)level | (uint)flag;

    /// <summary>Calls all methods of the callbacks through their native method tables, as Windows does.</summary>
    /// <param name="native">The network list with the registered callbacks.</param>
    private static unsafe void SendEveryNotification(NetworkListStub native)
    {
        const int Connectivity = (int)NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_INTERNET;
        var networkId = Guid.NewGuid();
        var manager = native.Points[NetworkListStub.ManagerEvents].Callback;
        var networks = native.Points[NetworkListStub.NetworkEvents].Callback;
        var costs = native.Points[NetworkListStub.CostEvents].Callback;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, int, int>)GetMethod(manager, Three))(manager, Connectivity));
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, Guid, int>)GetMethod(networks, Three))(networks, networkId));
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, Guid, int>)GetMethod(networks, Four))(networks, networkId));
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, Guid, int, int>)GetMethod(networks, Five))(networks, networkId, Connectivity));
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, Guid, int, int>)GetMethod(networks, Six))(networks, networkId, 1));
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, int>)GetMethod(costs, Three))(costs, 1, IntPtr.Zero));
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)GetMethod(costs, Four))(costs, IntPtr.Zero));
    }

    /// <summary>Reads a method from the method table of an object.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="slot">The position of the method.</param>
    /// <returns>The method.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe IntPtr GetMethod(IntPtr instance, int slot) => (*(IntPtr**)instance)[slot];
}
