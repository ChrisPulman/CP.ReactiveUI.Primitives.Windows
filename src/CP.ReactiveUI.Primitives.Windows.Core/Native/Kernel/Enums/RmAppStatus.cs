// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>
///     Describes the current status of an application that is acted upon by the Restart Manager.
///     See <a href="https://docs.microsoft.com/en-us/windows/win32/api/restartmanager/ne-restartmanager-rm_app_status">RM_APP_STATUS enumeration</a>
/// </summary>
[Flags]
public enum RmAppStatus
{
    /// <summary>The application is in a state that is not described by any other enumerated state.</summary>
    None = 0,

    /// <summary>The application is currently running.</summary>
    RmStatusRunning = 1 << 0,

    /// <summary>The Restart Manager has stopped the application.</summary>
    RmStatusStopped = 1 << 1,

    /// <summary>An action outside the Restart Manager has stopped the application.</summary>
    RmStatusStoppedOther = 1 << 2,

    /// <summary>The Restart Manager has restarted the application.</summary>
    RmStatusRestarted = 1 << 3,

    /// <summary>The Restart Manager encountered an error when stopping the application.</summary>
    RmStatusErrorOnStop = 1 << 4,

    /// <summary>The Restart Manager encountered an error when restarting the application.</summary>
    RmStatusErrorOnRestart = 1 << 5,

    /// <summary>Shutdown is masked by a filter.</summary>
    RmStatusShutdownMasked = 1 << 6,

    /// <summary>Restart is masked by a filter.</summary>
    RmStatusRestartMasked = 1 << 7,
}
