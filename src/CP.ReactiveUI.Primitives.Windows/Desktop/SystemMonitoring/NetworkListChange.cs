// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines which part of the network list changed.</summary>
internal enum NetworkListChange
{
    /// <summary>The reach of the computer.</summary>
    Connectivity = 0,

    /// <summary>The cost of the connection.</summary>
    Cost = 1,

    /// <summary>A network, its reach, or one of its properties.</summary>
    Networks = 2,
}
