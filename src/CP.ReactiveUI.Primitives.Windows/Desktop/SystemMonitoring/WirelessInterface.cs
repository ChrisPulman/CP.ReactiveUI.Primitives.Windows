// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes a Wi-Fi adapter.</summary>
/// <param name="Id">The identifier of the adapter, which the other methods need.</param>
/// <param name="Description">The name of the adapter.</param>
/// <param name="State">The state of the adapter.</param>
/// <param name="Connection">The current connection, or null when there is none or Windows does not allow to read it.</param>
/// <param name="ConnectionStatus">
/// <see cref="MonitoringStatus.Available"/> when <paramref name="Connection"/> is set, <see cref="MonitoringStatus.Unavailable"/> while the adapter is
/// not connected, <see cref="MonitoringStatus.AccessDenied"/> when the user does not allow applications to use the location, and
/// <see cref="MonitoringStatus.Failed"/> when Windows cannot read the connection, for example because it ended at that moment.
/// </param>
[System.Diagnostics.DebuggerDisplay("{Description,nq} ({State})")]
public sealed record WirelessInterface(Guid Id, string Description, WirelessInterfaceState State, WirelessConnection? Connection, MonitoringStatus ConnectionStatus);
