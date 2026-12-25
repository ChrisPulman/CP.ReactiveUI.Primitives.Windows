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

    /// <summary>The event id for a network that is left out of the list.</summary>
    private const int NetworkSkippedEventId = 3300;

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The status for something that does not exist any more.</summary>
    private const int NotFound = unchecked((int)0x80070490);

    /// <summary>The status that COM methods use for an unexpected state.</summary>
    private const int Unexpected = unchecked((int)0x8000FFFF);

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

    /// <summary>Verifies a failure of the list, of the enumerator and of an identifier is reported, and all references are released.</summary>
    /// <param name="method">The method that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(INetworkListManager.GetNetworks))]
    [Arguments(nameof(IEnumNetworks.Next))]
    [Arguments(nameof(INetwork.GetNetworkId))]
    public async Task ReadNetworks_Fails_ThrowsAsync(string method)
    {
        using var native = new NetworkListStub();
        native.Failures[method] = AccessDenied;
        native.Networks.Add(new(NetworkName));
        native.Networks[0].Failures[method] = AccessDenied;

        var error = await Assert.That(() => new WindowsNetworkListApi(native.Create).ReadNetworks()).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(native.IsReleased).IsTrue();
    }

    /// <summary>Verifies a network that Windows removed during the read is left out, and the networks before and after it are read.</summary>
    /// <param name="method">The first method that fails for the removed network.</param>
    /// <param name="status">The native status.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(INetwork.GetCategory), NotFound)]
    [Arguments(nameof(INetwork.GetConnectivity), NotFound)]
    [Arguments(nameof(INetwork.GetName), NotFound)]
    [Arguments(nameof(INetwork.GetDescription), NotFound)]
    [Arguments(nameof(INetwork.GetCategory), Unexpected)]
    public async Task ReadNetworks_NetworkRemoved_LeavesItOutAsync(string method, int status)
    {
        using var log = new RecordedLog();
        using var native = new NetworkListStub();
        native.Networks.Add(new("First"));
        native.Networks.Add(new(NetworkName));
        native.Networks.Add(new("Last"));
        native.Networks[1].Failures[method] = status;

        var networks = new WindowsNetworkListApi(native.Create).ReadNetworks();

        await Assert.That(networks.Count).IsEqualTo(Two);
        await Assert.That(networks[0].Id).IsEqualTo(native.Networks[0].Id);
        await Assert.That(networks[1].Id).IsEqualTo(native.Networks[Two].Id);
        await Assert.That(native.IsReleased).IsTrue();
        await Assert.That(log.Entries.ConvertAll(static entry => (entry.EventId, entry.Level, entry.Message)))
            .IsEquivalentTo([(NetworkSkippedEventId, LogLevel.Debug, $"Network {native.Networks[1].Id} was left out, because Windows returned 0x{status:X8} for its values")]);
    }

    /// <summary>Verifies the failure of the service of the network list is reported, and not an empty list, when no network can be read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadNetworks_ManagerFailsToo_ThrowsAsync()
    {
        using var log = new RecordedLog();
        using var native = new NetworkListStub();
        native.Networks.Add(new(NetworkName));
        native.Networks[0].Failures[nameof(INetwork.GetCategory)] = Unexpected;
        native.Failures[nameof(INetworkListManager.GetConnectivity)] = AccessDenied;

        var error = await Assert.That(() => new WindowsNetworkListApi(native.Create).ReadNetworks()).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(native.IsReleased).IsTrue();
        await Assert.That(log.Entries.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the stream continues with the other networks when one is removed while the list is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveNetworks_NetworkRemoved_ContinuesAsync()
    {
        using var native = new NetworkListStub();
        native.Networks.Add(new(NetworkName));
        native.Networks.Add(new("Removed"));
        var lists = new WaitingObserver<IReadOnlyList<NetworkProfile>>();
        using (new NetworkListStreams(new WindowsNetworkListApi(native.Create)).ObserveNetworks().Subscribe(lists))
        {
            native.Networks[1].Failures[nameof(INetwork.GetName)] = NotFound;
            ReportRemoval(native.Points[NetworkListStub.NetworkEvents].Callback, native.Networks[1].Id);
            _ = lists.WaitForValues(Two);
        }

        await Assert.That(lists.Error).IsNull();
        await Assert.That(Array.ConvertAll(lists.Values, static list => list.Count)).IsEquivalentTo([Two, 1], CollectionOrdering.Matching);
        await Assert.That(lists.Values[1][0].Id).IsEqualTo(native.Networks[0].Id);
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

    /// <summary>Calls NetworkDeleted of the registered callback, as Windows does.</summary>
    /// <param name="callback">The callback for the changes of the networks.</param>
    /// <param name="networkId">The identifier of the removed network.</param>
    private static unsafe void ReportRemoval(IntPtr callback, Guid networkId)
    {
        var method = (delegate* unmanaged[Stdcall]<IntPtr, Guid, int>)(*(IntPtr**)callback)[Four];
        Marshal.ThrowExceptionForHR(method(callback, networkId));
    }
}
