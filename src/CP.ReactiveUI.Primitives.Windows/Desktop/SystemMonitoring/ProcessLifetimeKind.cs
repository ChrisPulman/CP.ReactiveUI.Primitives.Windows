// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines the changes in the list of processes.</summary>
public enum ProcessLifetimeKind
{
    /// <summary>No change.</summary>
    None = 0,

    /// <summary>The process ran already when the observation started.</summary>
    Running = 1,

    /// <summary>The process started.</summary>
    Started = 2,

    /// <summary>The process ended.</summary>
    Exited = 3,
}
