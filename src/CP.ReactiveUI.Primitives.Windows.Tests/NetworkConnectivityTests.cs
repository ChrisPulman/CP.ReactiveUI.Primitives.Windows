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

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the reach and the cost of the connection.</summary>
public sealed class NetworkConnectivityTests
{
    /// <summary>Verifies this computer has a connectivity, or Windows reports an error, for example for a disabled service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaptureConnectivity_ThisComputer_IsReadAsync()
    {
        var (connectivity, error) = HardwareCall.Try(NetworkMonitoring.CaptureConnectivity);

        await Assert.That(connectivity is null).IsEqualTo(error is not null);
        await Assert.That((connectivity?.Cost ?? NetworkCostLevel.Unknown) is >= NetworkCostLevel.Unknown and <= NetworkCostLevel.Variable).IsTrue();
    }

    /// <summary>Verifies the stream starts with the current value and releases the registrations with Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveConnectivity_ThisComputer_StartsWithCurrentValueAsync()
    {
        var observer = new WaitingObserver<NetworkConnectivity>();
        using var subscription = NetworkMonitoring.ObserveConnectivity().Subscribe(observer);

        await Assert.That(observer.Values.Length > 0 || observer.WaitForError() is NativeWin32Exception).IsTrue();
    }

    /// <summary>Verifies the value follows the reach and the cost, equal values are published once, and changes of single networks are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveConnectivity_Changes_PublishNewValuesAsync()
    {
        var offline = Create(NetworkReach.None, NetworkReach.None, NetworkCostLevel.Unknown);
        var online = Create(NetworkReach.Internet, NetworkReach.None, NetworkCostLevel.Unknown);
        var metered = Create(NetworkReach.Internet, NetworkReach.None, NetworkCostLevel.Fixed);
        var api = new FakeNetworkListApi { Connectivity = offline };
        var observer = new WaitingObserver<NetworkConnectivity>();
        using (new NetworkListStreams(api).ObserveConnectivity().Subscribe(observer))
        {
            api.Events.Post(NetworkListChange.Networks);
            api.Events.Post(NetworkListChange.Connectivity);
            api.Connectivity = online;
            api.Events.Post(NetworkListChange.Connectivity);
            _ = observer.WaitForValues(Two);
            api.Connectivity = metered;
            api.Events.Post(NetworkListChange.Cost);
            _ = observer.WaitForValues(Three);
        }

        await Assert.That(api.Events.WaitForReleases(1)).IsTrue();
        await Assert.That(observer.Values).IsEquivalentTo([offline, online, metered], CollectionOrdering.Matching);
        await Assert.That(api.ConnectivityReads).IsEqualTo(Four);
    }

    /// <summary>Verifies the better reach of both protocols counts.</summary>
    /// <param name="ipv4">The reach through IPv4.</param>
    /// <param name="ipv6">The reach through IPv6.</param>
    /// <param name="expected">The better reach, whether there is a connection, and whether the internet can be reached.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, "None False False")]
    [Arguments(1, 0, "NoTraffic True False")]
    [Arguments(2, 3, "LocalNetwork True False")]
    [Arguments(4, 3, "Internet True True")]
    public async Task Reach_IsTheBetterOneAsync(int ipv4, int ipv6, string expected)
    {
        var connectivity = Create((NetworkReach)ipv4, (NetworkReach)ipv6, NetworkCostLevel.Unknown);

        await Assert.That($"{connectivity.Reach} {connectivity.IsConnected} {connectivity.HasInternet}").IsEqualTo(expected);
        await Assert.That($"{(int)connectivity.Ipv4} {(int)connectivity.Ipv6}").IsEqualTo($"{ipv4} {ipv6}");
    }

    /// <summary>Verifies which connections should not be used for large downloads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsMetered_DependsOnCostAndLimitsAsync()
    {
        var unlimited = Create(NetworkReach.Internet, NetworkReach.None, NetworkCostLevel.Unrestricted);

        await Assert.That((unlimited with { Cost = NetworkCostLevel.Unknown }).IsMetered).IsNull();
        await Assert.That(unlimited.IsMetered).IsFalse();
        await Assert.That((unlimited with { Cost = NetworkCostLevel.Fixed }).IsMetered).IsTrue();
        await Assert.That((unlimited with { Cost = NetworkCostLevel.Variable }).IsMetered).IsTrue();
        await Assert.That((unlimited with { IsApproachingDataLimit = true }).IsMetered).IsTrue();
        await Assert.That((unlimited with { IsOverDataLimit = true }).IsMetered).IsTrue();
        await Assert.That((unlimited with { IsRoaming = true }).IsMetered).IsTrue();
    }

    /// <summary>Creates a connectivity without limits.</summary>
    /// <param name="ipv4">The reach through IPv4.</param>
    /// <param name="ipv6">The reach through IPv6.</param>
    /// <param name="cost">The cost level.</param>
    /// <returns>The connectivity.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NetworkConnectivity Create(NetworkReach ipv4, NetworkReach ipv6, NetworkCostLevel cost) => new(ipv4, ipv6, cost, false, false, false);
}
