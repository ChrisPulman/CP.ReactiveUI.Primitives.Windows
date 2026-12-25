// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes what the computer can reach now, and what the connection costs.</summary>
/// <param name="Ipv4">The reach through IPv4.</param>
/// <param name="Ipv6">The reach through IPv6.</param>
/// <param name="Cost">How the user pays for the connection.</param>
/// <param name="IsApproachingDataLimit">Whether the data plan is almost used up.</param>
/// <param name="IsOverDataLimit">Whether the data plan is used up.</param>
/// <param name="IsRoaming">Whether the connection uses the network of another provider.</param>
[System.Diagnostics.DebuggerDisplay("{Reach} ({Cost})")]
public sealed record NetworkConnectivity(
    NetworkReach Ipv4,
    NetworkReach Ipv6,
    NetworkCostLevel Cost,
    bool IsApproachingDataLimit,
    bool IsOverDataLimit,
    bool IsRoaming)
{
    /// <summary>Gets the better reach of IPv4 and IPv6.</summary>
    public NetworkReach Reach => Ipv4 > Ipv6 ? Ipv4 : Ipv6;

    /// <summary>Gets whether the computer is connected to any network.</summary>
    public bool IsConnected => Reach != NetworkReach.None;

    /// <summary>Gets whether the internet can be reached.</summary>
    public bool HasInternet => Reach == NetworkReach.Internet;

    /// <summary>Gets whether large downloads should wait, or null when Windows does not know the cost.</summary>
    public bool? IsMetered => Cost == NetworkCostLevel.Unknown ? null : Cost != NetworkCostLevel.Unrestricted || IsApproachingDataLimit || IsOverDataLimit || IsRoaming;
}
