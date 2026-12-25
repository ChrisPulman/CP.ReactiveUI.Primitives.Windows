// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>The native operations of a notification icon, which tests replace.</summary>
/// <param name="Notify">Sends a request with a NIM operation, and returns whether the taskbar accepted it.</param>
/// <param name="GetBounds">Gets the position of the icon and an HRESULT.</param>
/// <param name="AllowMessage">Allows a window to receive a message from a process that is not elevated.</param>
/// <param name="PostMessage">Posts a message with a long parameter to a window.</param>
/// <param name="ShowMenu">Shows a menu with an alignment and a position, and returns the one-based number of the chosen line, or zero.</param>
internal sealed record NotificationIconOperations(
    Func<uint, NotificationIconRequest, bool> Notify,
    Func<NotificationIconRequest, (int Status, NativeRect Bounds)> GetBounds,
    Func<IntPtr, uint, bool> AllowMessage,
    Action<IntPtr, uint, int> PostMessage,
    Func<IntPtr, IReadOnlyList<(MENU_ITEM_FLAGS Flags, string Text)>, uint, NativePoint, int> ShowMenu)
{
    /// <summary>Gets the operations that call Windows.</summary>
    internal static NotificationIconOperations Native { get; } = new(
        NotificationIconNative.Notify,
        NotificationIconNative.GetBounds,
        TaskbarCreatedMessage.Allow,
        NotificationIconNative.PostMessage,
        NotificationIconNative.ShowMenu);
}
