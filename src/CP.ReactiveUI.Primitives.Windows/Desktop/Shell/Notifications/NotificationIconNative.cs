// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;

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

    /// <summary>Posts a message to a window. A failure is ignored.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="longParam">The long parameter.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void PostMessage(IntPtr window, uint message, int longParam) => _ = PInvoke.PostMessage((HWND)window, message, 0, longParam);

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
