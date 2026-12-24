// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows;

/// <summary>Defines the messages logged by the Core package.</summary>
internal static partial class CoreLog
{
    /// <summary>Logs a successful desktop switch.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="desktop">The desktop handle.</param>
    [LoggerMessage(EventId = 1000, Level = LogLevel.Debug, Message = "Switched to desktop {Desktop}")]
    internal static partial void DesktopSwitched(this ILogger logger, IntPtr desktop);

    /// <summary>Logs a failed desktop switch.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The native failure.</param>
    /// <param name="desktop">The desktop handle.</param>
    [LoggerMessage(EventId = 1001, Level = LogLevel.Error, Message = "SetThreadDesktop couldn't switch to desktop {Desktop}")]
    internal static partial void DesktopSwitchFailed(this ILogger logger, Exception exception, IntPtr desktop);

    /// <summary>Logs a failure to open the input desktop.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The native failure.</param>
    [LoggerMessage(EventId = 1002, Level = LogLevel.Error, Message = "OpenInputDesktop couldn't get the current desktop")]
    internal static partial void DesktopOpenFailed(this ILogger logger, Exception exception);

    /// <summary>Logs a GDI+ blur call that failed for the supplied arguments.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The native failure, or null when only a status is known.</param>
    /// <param name="operation">The blur operation.</param>
    /// <param name="status">The failure status.</param>
    [LoggerMessage(EventId = 1003, Level = LogLevel.Error, Message = "GDI+ blur operation {Operation} failed: {Status}")]
    internal static partial void BlurFailed(this ILogger logger, Exception exception, string operation, string status);

    /// <summary>Logs the failure that made the GDI+ blur effect unavailable.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure.</param>
    /// <param name="operation">The blur operation.</param>
    [LoggerMessage(EventId = 1004, Level = LogLevel.Error, Message = "GDI+ blur is disabled because {Operation} is unavailable")]
    internal static partial void BlurDisabled(this ILogger logger, Exception exception, string operation);

    /// <summary>Logs a failure to release the device context of a Graphics object or to dispose the object.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure.</param>
    [LoggerMessage(EventId = 1005, Level = LogLevel.Warning, Message = "The device context of a Graphics object could not be released")]
    internal static partial void GraphicsReleaseFailed(this ILogger logger, Exception exception);
}
