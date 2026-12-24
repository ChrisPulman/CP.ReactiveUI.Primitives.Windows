// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Observes the Windows network list. All streams share one registration.</summary>
/// <param name="api">The network list functions.</param>
internal sealed class NetworkListStreams(INetworkListApi api)
{
    /// <summary>The shared changes.</summary>
    private readonly IObservable<NetworkListChange> _changes = NativeEventSubscription<NetworkListChange>.Share("Network list", api.Watch);

    /// <summary>Observes the reach and cost.</summary>
    /// <returns>A stream that starts with the current value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IObservable<NetworkConnectivity> ObserveConnectivity() =>
        StateSignal.Create(
            _changes.Where(static change => change != NetworkListChange.Networks),
            api.ReadConnectivity,
            EqualityComparer<NetworkConnectivity>.Default);

    /// <summary>Observes the connected networks.</summary>
    /// <returns>A stream that starts with the current list.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IObservable<IReadOnlyList<NetworkProfile>> ObserveNetworks() =>
        StateSignal.Create(
            _changes.Where(static change => change != NetworkListChange.Cost),
            api.ReadNetworks,
            SequenceComparer<NetworkProfile>.Instance);
}
