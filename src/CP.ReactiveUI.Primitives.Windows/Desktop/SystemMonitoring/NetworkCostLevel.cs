// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines how the user pays for a connection.</summary>
public enum NetworkCostLevel
{
    /// <summary>Windows does not know the cost, or there is no connection.</summary>
    Unknown = 0,

    /// <summary>The use of the connection is not limited.</summary>
    Unrestricted = 1,

    /// <summary>The connection has a fixed amount of data.</summary>
    Fixed = 2,

    /// <summary>The cost depends on the amount of data.</summary>
    Variable = 3,
}
