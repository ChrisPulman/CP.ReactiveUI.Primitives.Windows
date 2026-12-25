// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Defines the actions that a notification icon reports.</summary>
public enum NotificationIconEventKind
{
    /// <summary>The user selected the icon with the mouse.</summary>
    Select = 0,

    /// <summary>The user selected the icon with the SPACE or ENTER key.</summary>
    KeySelect = 1,

    /// <summary>The user double-clicked the icon with the primary mouse button, which also selects it. <see cref="Select"/> comes first.</summary>
    DoubleClick = 2,

    /// <summary>The user clicked the icon with the middle mouse button.</summary>
    MiddleClick = 3,

    /// <summary>The user asked for the context menu with the mouse or the keyboard.</summary>
    ContextMenu = 4,

    /// <summary>The pointer rests on an icon without a tooltip, so the application can open its own popup.</summary>
    PopupOpen = 5,

    /// <summary>The pointer left the icon, so the application closes its own popup.</summary>
    PopupClose = 6,

    /// <summary>Windows shows the balloon.</summary>
    BalloonShown = 7,

    /// <summary>The balloon disappeared, for example because the application removed it, or Windows did not show it during quiet time.</summary>
    BalloonHidden = 8,

    /// <summary>The balloon disappeared because its time was over.</summary>
    BalloonTimedOut = 9,

    /// <summary>The user clicked the balloon.</summary>
    BalloonClicked = 10,
}
