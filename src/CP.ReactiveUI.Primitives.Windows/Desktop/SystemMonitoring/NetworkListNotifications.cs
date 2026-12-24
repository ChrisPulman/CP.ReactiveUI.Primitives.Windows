// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Signals changes of the network list. The state itself is read again on the delivery thread.</summary>
/// <param name="post">Stores a change.</param>
#if NET
[System.Runtime.InteropServices.Marshalling.GeneratedComClass]
internal sealed partial class NetworkListNotifications(Action<NetworkListChange> post) : INetworkListNotifications, INetworkNotifications, INetworkCostNotifications
#else
internal sealed class NetworkListNotifications(Action<NetworkListChange> post) : INetworkListNotifications, INetworkNotifications, INetworkCostNotifications
#endif
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ConnectivityChanged(int connectivity) => Report(NetworkListChange.Connectivity);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NetworkAdded(Guid networkId) => Report(NetworkListChange.Networks);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NetworkDeleted(Guid networkId) => NetworkAdded(networkId);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NetworkConnectivityChanged(Guid networkId, int connectivity) => Report(NetworkListChange.Networks);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NetworkPropertyChanged(Guid networkId, int flags) => NetworkConnectivityChanged(networkId, flags);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CostChanged(uint cost, IntPtr destination) => Report(NetworkListChange.Cost);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int DataPlanStatusChanged(IntPtr destination) => Report(NetworkListChange.Cost);

    /// <summary>Stores a change.</summary>
    /// <param name="change">The change.</param>
    /// <returns>The successful native status.</returns>
    private int Report(NetworkListChange change)
    {
        post(change);
        return 0;
    }
}
