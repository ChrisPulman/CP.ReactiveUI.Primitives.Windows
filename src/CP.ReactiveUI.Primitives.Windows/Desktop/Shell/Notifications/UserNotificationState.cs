// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Defines whether the user can see a notification now. The values are those of QUERY_USER_NOTIFICATION_STATE.</summary>
public enum UserNotificationState
{
    /// <summary>Windows did not report a state.</summary>
    Unknown = 0,

    /// <summary>The user is not present: a screen saver runs, the computer is locked, or another user is active.</summary>
    NotPresent = 1,

    /// <summary>A full-screen application runs, or the presentation settings are on.</summary>
    Busy = 2,

    /// <summary>A full-screen Direct3D application runs in exclusive mode.</summary>
    FullScreenDirect3D = 3,

    /// <summary>The user turned on the presentation settings, which block notifications.</summary>
    PresentationMode = 4,

    /// <summary>The user accepts notifications.</summary>
    AcceptsNotifications = 5,

    /// <summary>It is quiet time: the first hour after a user signed in for the first time or after an upgrade of Windows. Show only critical notifications.</summary>
    QuietTime = 6,

    /// <summary>An application from the Microsoft Store runs.</summary>
    AppInForeground = 7,
}
