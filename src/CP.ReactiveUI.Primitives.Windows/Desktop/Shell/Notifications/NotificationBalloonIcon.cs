// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Defines the icons of a balloon.</summary>
public enum NotificationBalloonIcon
{
    /// <summary>No icon.</summary>
    None = 0,

    /// <summary>The information icon.</summary>
    Information = 1,

    /// <summary>The warning icon.</summary>
    Warning = 2,

    /// <summary>The error icon.</summary>
    Error = 3,

    /// <summary>The icon in <see cref="NotificationBalloon.CustomIcon"/>, or the notification icon when that is null.</summary>
    Custom = 4,
}
