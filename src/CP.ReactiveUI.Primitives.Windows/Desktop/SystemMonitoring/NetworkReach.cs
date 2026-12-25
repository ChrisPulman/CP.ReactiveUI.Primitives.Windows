// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines how far a computer or a network can reach. A higher value includes the lower ones.</summary>
public enum NetworkReach
{
    /// <summary>There is no connection.</summary>
    None = 0,

    /// <summary>There is a connection, but Windows has not seen any traffic yet.</summary>
    NoTraffic = 1,

    /// <summary>Only computers in the same subnet can be reached.</summary>
    Subnet = 2,

    /// <summary>A router and other subnets can be reached, but not the internet.</summary>
    LocalNetwork = 3,

    /// <summary>The internet can be reached.</summary>
    Internet = 4,
}
