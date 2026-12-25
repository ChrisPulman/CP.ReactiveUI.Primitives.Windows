// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Describes one action of the user on a notification icon.</summary>
/// <param name="Kind">The action.</param>
/// <param name="Position">
/// The place on the screen for a window or a menu that the application opens. It has a meaning for selections, clicks, context menus and
/// popups, but not for balloons.
/// </param>
[DebuggerDisplay("{Kind}: {Position}")]
public readonly record struct NotificationIconEvent(NotificationIconEventKind Kind, NativePoint Position);
