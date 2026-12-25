// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Calls the native functions for notification icons.</summary>
#if NETFRAMEWORK
internal static unsafe class NotificationIconNative
#else
internal static unsafe partial class NotificationIconNative
#endif
{
    /// <summary>NIM_ADD, which adds an icon.</summary>
    internal const uint Add = 0;

    /// <summary>NIM_MODIFY, which changes an icon.</summary>
    internal const uint Modify = 1;

    /// <summary>NIM_DELETE, which removes an icon.</summary>
    internal const uint Delete = 2;

    /// <summary>NIM_SETFOCUS, which returns the focus to the taskbar.</summary>
    internal const uint SetFocus = 3;

    /// <summary>NIM_SETVERSION, which selects the behavior and is needed after every <see cref="Add"/>.</summary>
    internal const uint SetVersion = 4;

    /// <summary>TPM_RETURNCMD, TPM_NONOTIFY and TPM_RIGHTBUTTON: the menu returns the choice, sends no messages and accepts both mouse buttons.</summary>
    private const uint TrackFlags = 0x0182;

    /// <summary>Sends a request to the taskbar.</summary>
    /// <param name="operation">The NIM operation.</param>
    /// <param name="request">The values.</param>
    /// <returns><see langword="true"/> when the taskbar accepted the request.</returns>
    internal static bool Notify(uint operation, NotificationIconRequest request)
    {
        fixed (byte* data = NotificationIconConverter.ToData(request).AsSpan())
        {
            return NativeMethods.ShellNotifyIcon(operation, data) != 0;
        }
    }

    /// <summary>Gets the position of an icon.</summary>
    /// <param name="request">The values that identify the icon.</param>
    /// <returns>The HRESULT, and the bounds, which are valid when it is not a failure.</returns>
    internal static (int Status, NativeRect Bounds) GetBounds(NotificationIconRequest request)
    {
        RECT bounds = default;
        int status;
        fixed (byte* identifier = NotificationIconConverter.ToIdentifier(request).AsSpan())
        {
            status = NativeMethods.ShellNotifyIconGetRect(identifier, &bounds);
        }

        return (status, new(new NativePoint(bounds.left, bounds.top), new NativePoint(bounds.right, bounds.bottom)));
    }

    /// <summary>Posts a message without parameters to a window. A failure is ignored.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void PostMessage(IntPtr window, uint message) => _ = PInvoke.PostMessage((HWND)window, message, 0, 0);

    /// <summary>Runs an action on a thread pool thread, which has no window and so receives no messages.</summary>
    /// <param name="action">The action.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Queue(Action action) => _ = ThreadPool.UnsafeQueueUserWorkItem(static state => ((Action)state!)(), action);

    /// <summary>Gets whether the ESC key was down when the calling thread received its last message from the keyboard.</summary>
    /// <returns><see langword="true"/> when it was down.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsEscapePressed() => NativeHookMethods.GetKeyState(VirtualKeyCode.Escape) < 0;

    /// <summary>Shows a menu, and returns after the user closed it. The window must belong to the calling thread.</summary>
    /// <param name="window">The window that owns the menu.</param>
    /// <param name="lines">The flags and texts of the lines.</param>
    /// <param name="alignment">The TPM flag for the side of the menu that is at the position.</param>
    /// <param name="position">The position on the screen.</param>
    /// <returns>The one-based number of the chosen line, or zero when the user chose none.</returns>
    internal static int ShowMenu(
        IntPtr window,
        IReadOnlyList<(MENU_ITEM_FLAGS Flags, string Text)> lines,
        uint alignment,
        NativePoint position)
    {
        var menu = PInvoke.CreatePopupMenu();
        for (var index = 0; index < lines.Count; index++)
        {
            fixed (char* text = lines[index].Text.AsSpan())
            {
                _ = PInvoke.AppendMenu(menu, lines[index].Flags, (nuint)(index + 1), text);
            }
        }

        // Without a foreground window, a click outside the menu does not close it.
        _ = User32Api.SetForegroundWindow(window);
        var choice = PInvoke.TrackPopupMenuEx(menu, alignment | TrackFlags, position.X, position.Y, (HWND)window, null);

        // The next menu would close at once without this message, see the remarks of TrackPopupMenu.
        PostMessage(window, (uint)WindowsMessages.WM_NULL);
        _ = PInvoke.DestroyMenu(menu);
        return choice;
    }

    /// <summary>Contains the native entry points.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Sends a request to the taskbar.</summary>
        /// <param name="operation">The NIM operation.</param>
        /// <param name="data">The NOTIFYICONDATAW structure.</param>
        /// <returns>Not zero when the taskbar accepted the request. There is no error code.</returns>
#if NETFRAMEWORK
        [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int ShellNotifyIcon(uint operation, byte* data);
#else
        [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int ShellNotifyIcon(uint operation, byte* data);
#endif

        /// <summary>Gets the position of an icon.</summary>
        /// <param name="identifier">The NOTIFYICONIDENTIFIER structure.</param>
        /// <param name="bounds">Receives the position in screen coordinates.</param>
        /// <returns>The HRESULT.</returns>
#if NETFRAMEWORK
        [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconGetRect")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int ShellNotifyIconGetRect(byte* identifier, RECT* bounds);
#else
        [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconGetRect")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int ShellNotifyIconGetRect(byte* identifier, RECT* bounds);
#endif
    }
}
