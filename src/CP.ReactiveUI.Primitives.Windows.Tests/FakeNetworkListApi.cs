// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the Windows network list with values that the test sets.</summary>
internal sealed class FakeNetworkListApi : INetworkListApi
{
    /// <summary>Gets or sets the reach and the cost.</summary>
    internal NetworkConnectivity Connectivity { get; set; } = new(NetworkReach.None, NetworkReach.None, NetworkCostLevel.Unknown, false, false, false);

    /// <summary>Gets the number of reads of the reach and the cost.</summary>
    internal int ConnectivityReads { get; private set; }

    /// <summary>Gets or sets the connected networks.</summary>
    internal IReadOnlyList<NetworkProfile> Networks { get; set; } = [];

    /// <summary>Gets the number of reads of the networks.</summary>
    internal int NetworkReads { get; private set; }

    /// <summary>Gets the notifications.</summary>
    internal FakeNativeEvents<NetworkListChange> Events { get; } = new();

    /// <inheritdoc />
    public NetworkConnectivity ReadConnectivity()
    {
        ConnectivityReads++;
        return Connectivity;
    }

    /// <inheritdoc />
    public IReadOnlyList<NetworkProfile> ReadNetworks()
    {
        NetworkReads++;
        return Networks;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public INativeEventSource<NetworkListChange> Watch(Action<NetworkListChange> post) => Events.Open(post);
}
