// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The states of a Windows service.</summary>
public enum ServiceState
{
    /// <summary>Windows reported a state that this version does not know.</summary>
    Unknown = 0,

    /// <summary>The service is not running.</summary>
    Stopped = 1,

    /// <summary>The service is starting.</summary>
    StartPending = 2,

    /// <summary>The service is stopping.</summary>
    StopPending = 3,

    /// <summary>The service is running.</summary>
    Running = 4,

    /// <summary>The service is about to continue.</summary>
    ContinuePending = 5,

    /// <summary>The service is pausing.</summary>
    PausePending = 6,

    /// <summary>The service is paused.</summary>
    Paused = 7,
}
