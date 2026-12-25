// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes a network that the computer is connected to, as Windows shows it in the settings.</summary>
/// <param name="Id">The identifier that Windows assigned to the network.</param>
/// <param name="Name">The name of the network.</param>
/// <param name="Description">The description of the network.</param>
/// <param name="Category">How much Windows trusts the network.</param>
/// <param name="Ipv4">The reach through IPv4.</param>
/// <param name="Ipv6">The reach through IPv6.</param>
[System.Diagnostics.DebuggerDisplay("{Name,nq} ({Category}, {Ipv4}, {Ipv6})")]
public sealed record NetworkProfile(Guid Id, string Name, string Description, NetworkCategory Category, NetworkReach Ipv4, NetworkReach Ipv6);
