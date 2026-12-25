// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines how much Windows trusts a network. The firewall uses this setting.</summary>
public enum NetworkCategory
{
    /// <summary>A network that the user does not trust.</summary>
    Public = 0,

    /// <summary>A trusted home or work network.</summary>
    Private = 1,

    /// <summary>A network with a domain controller of the domain that the computer belongs to.</summary>
    Domain = 2,
}
