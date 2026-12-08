// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>
///     Describes the reasons a restart of the system is needed.
///     See <a href="https://docs.microsoft.com/en-us/windows/win32/api/restartmanager/ne-restartmanager-rm_reboot_reason">RM_REBOOT_REASON enumeration</a>
/// </summary>
[Flags]
public enum RmRebootReason
{
    /// <summary>A system restart is not required.</summary>
    None = 0,

    /// <summary>The current user does not have sufficient privileges to shut down one or more processes.</summary>
    RmRebootReasonPermissionDenied = 1 << 0,

    /// <summary>One or more processes are running in another Terminal Services session.</summary>
    RmRebootReasonSessionMismatch = 1 << 1,

    /// <summary>A system restart is needed because one or more processes to be shut down are critical processes.</summary>
    RmRebootReasonCriticalProcess = 1 << 2,

    /// <summary>A system restart is needed because one or more services to be shut down are critical services.</summary>
    RmRebootReasonCriticalService = 1 << 3,

    /// <summary>A system restart is needed because the current process must be shut down.</summary>
    RmRebootReasonDetectedSelf = 1 << 4,
}
