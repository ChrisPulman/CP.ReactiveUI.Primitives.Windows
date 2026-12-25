// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines the functions of the Windows network list, so that tests can replace the network.</summary>
internal interface INetworkListApi
{
    /// <summary>Reads the reach and cost of the computer.</summary>
    /// <returns>The connectivity.</returns>
    NetworkConnectivity ReadConnectivity();

    /// <summary>Lists the connected networks.</summary>
    /// <returns>The networks.</returns>
    IReadOnlyList<NetworkProfile> ReadNetworks();

    /// <summary>Registers for changes on the current thread.</summary>
    /// <param name="post">Stores a change. It is called on a thread of Windows.</param>
    /// <returns>The registration.</returns>
    INativeEventSource<NetworkListChange> Watch(Action<NetworkListChange> post);
}
