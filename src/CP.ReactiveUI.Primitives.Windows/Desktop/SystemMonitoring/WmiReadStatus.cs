// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Describes why a wait for a WMI row ended.</summary>
internal enum WmiReadStatus
{
    /// <summary>A row was read.</summary>
    Row = 0,

    /// <summary>No row arrived in time; the query is still running.</summary>
    TimedOut = 1,

    /// <summary>The query has no more rows.</summary>
    Completed = 2,
}
