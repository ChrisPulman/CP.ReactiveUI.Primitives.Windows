// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.Enums;
#endif
/// <summary>Flags for the RegisterApplicationRestart function.</summary>
[Flags]
public enum ApplicationRestartFlags
{
    /// <summary>No flags set. The application will be restarted with default behavior.</summary>
    None = 0,
    /// <summary>Do not restart the process if it terminates due to an unhandled exception.</summary>
    RestartNoCrash = 1 << 0,
    /// <summary>Do not restart the process if it terminates due to the application not responding.</summary>
    RestartNoHang = 1 << 1,
    /// <summary>Do not restart the process if it terminates due to the installation of an update.</summary>
    RestartNoPatch = 1 << 2,
    /// <summary>Do not restart the process if the computer is restarted as the result of an update.</summary>
    RestartNoReboot = 1 << 3,
}
