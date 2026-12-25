// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop;
#endif

/// <summary>Defines the messages logged by the desktop features.</summary>
internal static partial class DesktopLog
{
    /// <summary>Logs a failure to print a window.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The native failure.</param>
    /// <param name="window">The window handle.</param>
    [LoggerMessage(EventId = 2001, Level = LogLevel.Error, Message = "PrintWindow failed for window {Window}")]
    internal static partial void PrintWindowFailed(this ILogger logger, Exception exception, IntPtr window);

    /// <summary>Logs a failure to read scroll bar information.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="error">The native error code.</param>
    [LoggerMessage(EventId = 2002, Level = LogLevel.Debug, Message = "GetScrollBarInfo failed for window {Window} with error {Error}")]
    internal static partial void ScrollBarInfoFailed(this ILogger logger, IntPtr window, Win32Error error);

    /// <summary>Logs the scroll position of a window.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="hasScrollInfo">Whether the window has scroll information.</param>
    /// <param name="scrollInfo">The scroll information.</param>
    [LoggerMessage(EventId = 2003, Level = LogLevel.Debug, Message = "Scroll information available for window {Window}: {HasScrollInfo}, {ScrollInfo}")]
    internal static partial void ScrollInfoRead(this ILogger logger, IntPtr window, bool hasScrollInfo, ScrollInfo scrollInfo);

    /// <summary>Logs a registry value that does not fit the installed-software details.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The conversion failure.</param>
    /// <param name="name">The registry value name.</param>
    /// <param name="value">The registry value.</param>
    [LoggerMessage(EventId = 2004, Level = LogLevel.Warning, Message = "Registry value {Name} couldn't be converted from {Value}")]
    internal static partial void RegistryValueSkipped(this ILogger logger, Exception exception, string name, object value);

    /// <summary>Logs a new layout scale for a WPF element.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="elementType">The element type.</param>
    /// <param name="scaleFactor">The scale factor.</param>
    [LoggerMessage(EventId = 2100, Level = LogLevel.Debug, Message = "Scaling the layout of {ElementType} by {ScaleFactor}")]
    internal static partial void LayoutScaled(this ILogger logger, Type elementType, double scaleFactor);

    /// <summary>Logs that DPI handling starts for a WPF window.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="windowType">The window type.</param>
    [LoggerMessage(EventId = 2101, Level = LogLevel.Debug, Message = "Handling DPI changes for {WindowType}")]
    internal static partial void DpiHandlerAttached(this ILogger logger, Type windowType);

    /// <summary>Logs that DPI handling ends for a WPF window.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="windowType">The window type.</param>
    [LoggerMessage(EventId = 2102, Level = LogLevel.Debug, Message = "Stopped handling DPI changes for {WindowType}")]
    internal static partial void DpiHandlerDetached(this ILogger logger, Type windowType);

    /// <summary>Logs a failure to enable non-client DPI scaling.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="error">The native error code.</param>
    [LoggerMessage(EventId = 2103, Level = LogLevel.Debug, Message = "EnableNonClientDpiScaling failed for window {Window} with error {Error}")]
    internal static partial void NonClientScalingFailed(this ILogger logger, IntPtr window, Win32Error error);

    /// <summary>Logs a window message handled by a DPI handler.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="message">The window message.</param>
    /// <param name="window">The window handle.</param>
    [LoggerMessage(EventId = 2104, Level = LogLevel.Debug, Message = "Handling DPI message {Message} for window {Window}")]
    internal static partial void DpiMessageHandled(this ILogger logger, WindowsMessages message, IntPtr window);

    /// <summary>Logs a DPI change notification from a parent window.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="position">Whether the notification arrived before or after the parent changed.</param>
    [LoggerMessage(EventId = 2105, Level = LogLevel.Debug, Message = "DPI changed for window {Window} {Position} its parent")]
    internal static partial void ParentDpiChanged(this ILogger logger, IntPtr window, string position);

    /// <summary>Logs that the DPI stream of a window completes.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="window">The window handle.</param>
    [LoggerMessage(EventId = 2106, Level = LogLevel.Debug, Message = "Completing the DPI changes of window {Window}")]
    internal static partial void DpiCompleted(this ILogger logger, IntPtr window);

    /// <summary>Logs a DPI notification that did not change the DPI.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="dpi">The current DPI.</param>
    [LoggerMessage(EventId = 2107, Level = LogLevel.Debug, Message = "DPI is still {Dpi}")]
    internal static partial void DpiUnchanged(this ILogger logger, int dpi);

    /// <summary>Logs a DPI change.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="previousDpi">The previous DPI.</param>
    /// <param name="currentDpi">The current DPI.</param>
    [LoggerMessage(EventId = 2108, Level = LogLevel.Debug, Message = "Changing DPI from {PreviousDpi} to {CurrentDpi}")]
    internal static partial void DpiChanged(this ILogger logger, int previousDpi, int currentDpi);

    /// <summary>Logs that the running Windows version has no DPI awareness.</summary>
    /// <param name="logger">The logger to write to.</param>
    [LoggerMessage(EventId = 2109, Level = LogLevel.Debug, Message = "DPI awareness requires Windows 8.1 or later")]
    internal static partial void DpiAwarenessUnsupported(this ILogger logger);

    /// <summary>Logs the DPI awareness of the current process.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="process">The process name.</param>
    /// <param name="awareness">The DPI awareness.</param>
    [LoggerMessage(EventId = 2110, Level = LogLevel.Debug, Message = "Process {Process} has DPI awareness {Awareness}")]
    internal static partial void DpiAwarenessRead(this ILogger logger, string process, DpiAwareness awareness);

    /// <summary>Logs a later start of a single-instance application that did not deliver its arguments.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The reason.</param>
    [LoggerMessage(EventId = 2500, Level = LogLevel.Warning, Message = "The connection of a later start of this application failed")]
    internal static partial void InstanceStartRejected(this ILogger logger, Exception exception);

    /// <summary>Logs a crash dump that could not be written, or an old one that could not be deleted.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The reason.</param>
    [LoggerMessage(EventId = 2510, Level = LogLevel.Error, Message = "A crash dump could not be written, or an old one could not be deleted")]
    internal static partial void CrashDumpFailed(this ILogger logger, Exception exception);
}
