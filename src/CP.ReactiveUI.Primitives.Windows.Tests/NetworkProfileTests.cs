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

/// <summary>Verifies the list of connected networks.</summary>
public sealed class NetworkProfileTests
{
    /// <summary>The name of a network.</summary>
    private const string NetworkName = "Office";

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>Verifies the networks of this computer have different identifiers, or Windows reports an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaptureNetworks_ThisComputer_AreReadAsync()
    {
        var (networks, error) = HardwareCall.Try(NetworkMonitoring.CaptureNetworks);
        HashSet<Guid> ids = [];

        await Assert.That(networks is null).IsEqualTo(error is not null);
        foreach (var network in networks ?? [])
        {
            await Assert.That(ids.Add(network.Id)).IsTrue();
            await Assert.That(network.Category is >= NetworkCategory.Public and <= NetworkCategory.Domain).IsTrue();
        }
    }

    /// <summary>Verifies the stream starts with the current networks, or fails with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveNetworks_ThisComputer_StartsWithCurrentListAsync()
    {
        var observer = new WaitingObserver<IReadOnlyList<NetworkProfile>>();
        using var subscription = NetworkMonitoring.ObserveNetworks().Subscribe(observer);

        await Assert.That(observer.Values.Length > 0 || observer.WaitForError() is NativeWin32Exception).IsTrue();
    }

    /// <summary>Verifies every property of the networks is read, an empty text is allowed, and all references are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadNetworks_TwoNetworks_ReadsPropertiesAsync()
    {
        using var native = new NetworkListStub();
        native.Networks.Add(new(NetworkName) { Category = NLM_NETWORK_CATEGORY.NLM_NETWORK_CATEGORY_DOMAIN_AUTHENTICATED, Connectivity = NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV4_INTERNET });
        native.Networks.Add(new(null) { Category = NLM_NETWORK_CATEGORY.NLM_NETWORK_CATEGORY_PRIVATE, Connectivity = NLM_CONNECTIVITY.NLM_CONNECTIVITY_IPV6_SUBNET });

        var networks = new WindowsNetworkListApi(native.Create).ReadNetworks();

        await Assert.That(networks).IsEquivalentTo(
            [
                new NetworkProfile(native.Networks[0].Id, NetworkName, $"Description {NetworkName}", NetworkCategory.Domain, NetworkReach.Internet, NetworkReach.None),
                new NetworkProfile(native.Networks[1].Id, string.Empty, "Description ", NetworkCategory.Private, NetworkReach.None, NetworkReach.Subnet),
            ],
            CollectionOrdering.Matching);
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies a computer without a connection has no networks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadNetworks_NoConnection_IsEmptyAsync()
    {
        using var native = new NetworkListStub();

        await Assert.That(new WindowsNetworkListApi(native.Create).ReadNetworks().Count).IsEqualTo(0);
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies a failure of the list, of the enumerator and of a network is reported, and all references are released.</summary>
    /// <param name="method">The method that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(INetworkListManager.GetNetworks))]
    [Arguments(nameof(IEnumNetworks.Next))]
    [Arguments(nameof(INetwork.GetCategory))]
    public async Task ReadNetworks_Fails_ThrowsAsync(string method)
    {
        using var native = new NetworkListStub();
        native.Failures[method] = AccessDenied;
        native.Networks.Add(new(NetworkName) { CategoryStatus = AccessDenied });

        var error = await Assert.That(() => new WindowsNetworkListApi(native.Create).ReadNetworks()).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies the list is published after a change of the networks, a change of the cost does not read it, and both streams share one registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveNetworks_Changes_PublishNewListsAsync()
    {
        var network = new NetworkProfile(Guid.NewGuid(), NetworkName, string.Empty, NetworkCategory.Private, NetworkReach.Internet, NetworkReach.None);
        var api = new FakeNetworkListApi();
        var streams = new NetworkListStreams(api);
        var lists = new WaitingObserver<IReadOnlyList<NetworkProfile>>();
        var values = new WaitingObserver<NetworkConnectivity>();
        using (streams.ObserveNetworks().Subscribe(lists))
        {
            using (streams.ObserveConnectivity().Subscribe(values))
            {
                api.Connectivity = api.Connectivity with { Cost = NetworkCostLevel.Fixed };
                api.Events.Post(NetworkListChange.Cost);
                _ = values.WaitForValues(Two);
                await Assert.That(api.NetworkReads).IsEqualTo(1);
                api.Networks = [network];
                api.Events.Post(NetworkListChange.Networks);
                _ = lists.WaitForValues(Two);
            }
        }

        await Assert.That(api.Events.Registrations).IsEqualTo(1);
        await Assert.That(lists.Values[0].Count).IsEqualTo(0);
        await Assert.That(lists.Values[1]).IsEquivalentTo([network]);
        await Assert.That($"{network.Name} {network.Description} {network.Category} {network.Ipv4} {network.Ipv6}").IsEqualTo($"{NetworkName}  Private Internet None");
    }
}
