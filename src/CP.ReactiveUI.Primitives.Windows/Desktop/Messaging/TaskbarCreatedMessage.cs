// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Knows the message that Explorer sends to all top-level windows when it created the taskbar, for example after a restart.</summary>
internal static class TaskbarCreatedMessage
{
    /// <summary>The name of the message.</summary>
    private const string Name = "TaskbarCreated";

    /// <summary>Gets the message number, which Windows assigns for the current session.</summary>
    /// <returns>The message number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint GetIdentifier() => WindowsMessage.RegisterWindowsMessage(Name);

    /// <summary>
    /// Allows a window of an elevated process to receive the message from Explorer, which is not elevated. Pass this method to
    /// <see cref="SharedMessageWindow.ObserveWindowMessages(Action{long}, Action{long})"/> as the setup of the shared window.
    /// </summary>
    /// <param name="windowHandle">The window handle.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Allow(long windowHandle) => _ = Allow((IntPtr)windowHandle, GetIdentifier());

    /// <summary>Allows a window of an elevated process to receive a message from a process that is not elevated.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="identifier">The message number.</param>
    /// <returns><see langword="true"/> when Windows changed the filter of the window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Allow(IntPtr windowHandle, uint identifier) =>
        PInvoke.ChangeWindowMessageFilterEx((HWND)windowHandle, identifier, WINDOW_MESSAGE_FILTER_ACTION.MSGFLT_ALLOW);
}
