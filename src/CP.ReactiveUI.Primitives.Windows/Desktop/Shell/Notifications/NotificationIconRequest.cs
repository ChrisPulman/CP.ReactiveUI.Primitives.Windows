// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>The values of one call of Shell_NotifyIcon. Every call has the complete state of the icon.</summary>
internal sealed class NotificationIconRequest
{
    /// <summary>Gets the window that receives the messages of the icon.</summary>
    internal IntPtr WindowHandle { get; init; }

    /// <summary>Gets the number of the icon in the window.</summary>
    internal uint Id { get; init; }

    /// <summary>Gets the GUID that identifies the icon, or <see cref="Guid.Empty"/> when the window and the number do.</summary>
    internal Guid Identity { get; init; }

    /// <summary>Gets the message that the window receives.</summary>
    internal uint CallbackMessage { get; init; }

    /// <summary>Gets the icon.</summary>
    internal IntPtr IconHandle { get; init; }

    /// <summary>Gets the tooltip.</summary>
    internal string ToolTip { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether the call changes the balloon. It removes it when <see cref="Balloon"/> is null.</summary>
    internal bool ChangesBalloon { get; init; }

    /// <summary>Gets the balloon to show.</summary>
    internal NotificationBalloon? Balloon { get; init; }

    /// <summary>Gets the custom icon of the balloon.</summary>
    internal IntPtr BalloonIconHandle { get; init; }
}
