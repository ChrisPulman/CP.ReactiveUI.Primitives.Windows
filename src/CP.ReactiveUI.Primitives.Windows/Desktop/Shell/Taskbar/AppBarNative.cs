// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Contains the native calls of an app bar, without decisions.</summary>
internal static class AppBarNative
{
    /// <summary>HWND_BOTTOM, which puts a window below all others.</summary>
    internal const int Bottom = 1;

    /// <summary>HWND_TOP, which puts a window above all others that are not topmost.</summary>
    internal const int Top = 0;

    /// <summary>HWND_TOPMOST, which puts a window above all others.</summary>
    internal const int Topmost = -1;

    /// <summary>Sends a message about an app bar to the taskbar.</summary>
    /// <param name="message">The message.</param>
    /// <param name="data">The members that the message needs.</param>
    /// <returns>Whether the taskbar accepted it, and the bounds that it returned.</returns>
    internal static (bool IsAccepted, NativeRect Bounds) Send(AppBarMessages message, AppBarData data)
    {
        var isAccepted = Shell32Api.SendAppBarMessage(message, ref data) != IntPtr.Zero;
        return (isAccepted, data.Bounds);
    }

    /// <summary>Gets the bounds of the display with the largest part of a window, or of the nearest one.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The bounds in physical pixels, or null when there is no display.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static NativeRect? GetDisplay(IntPtr window) =>
        User32Api.GetDisplayInfo(User32Api.MonitorFromWindow(window, MonitorFrom.DefaultToNearest), 0)?.Bounds;

    /// <summary>Gets whether a window is above all windows that are not topmost.</summary>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when it is topmost.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsTopmost(IntPtr window) =>
        (User32Api.GetWindowLongWrapper(window, WindowLongIndex.GWL_EXSTYLE).ToInt64() & (long)ExtendedWindowStyleFlags.WS_EX_TOPMOST) != 0;

    /// <summary>Moves and resizes a window without activating it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="bounds">The bounds in physical pixels.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Move(IntPtr window, NativeRect bounds) => _ = User32Api.SetWindowPos(
        window,
        IntPtr.Zero,
        bounds.X,
        bounds.Y,
        bounds.Width,
        bounds.Height,
        WindowPos.SWP_NOACTIVATE | WindowPos.SWP_NOZORDER);

    /// <summary>Changes the place of a window in the order of the windows without activating it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="place">One of the HWND values of this class.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void SetOrder(IntPtr window, int place) => _ = User32Api.SetWindowPos(
        window,
        (IntPtr)place,
        0,
        0,
        0,
        0,
        WindowPos.SWP_NOACTIVATE | WindowPos.SWP_NOMOVE | WindowPos.SWP_NOSIZE);
}
