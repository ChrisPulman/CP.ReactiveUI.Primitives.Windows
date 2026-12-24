// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The severity of an event.</summary>
public enum EventLogSeverity
{
    /// <summary>The provider set no level, or a level of its own. Event Viewer shows an event without a level as information.</summary>
    None = 0,

    /// <summary>A failure from which the application or component cannot recover.</summary>
    Critical = 1,

    /// <summary>A significant problem.</summary>
    Error = 2,

    /// <summary>A possible problem.</summary>
    Warning = 3,

    /// <summary>A successful operation.</summary>
    Information = 4,

    /// <summary>Detailed tracing.</summary>
    Verbose = 5,
}
