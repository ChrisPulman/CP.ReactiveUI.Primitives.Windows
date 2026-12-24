// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Draws the attention of the user to a window without activating it, for example when a long task ended. The methods can be called on
/// every thread and need no message loop. Windows reports no errors, so a wrong handle has no effect.
/// </summary>
public static class WindowAttention
{
    /// <summary>FLASHW_STOP, which stops the flashing and restores the window.</summary>
    private const uint StopFlag = 0;

    /// <summary>FLASHW_TIMERNOFG, which repeats the flashing until the window is in the foreground.</summary>
    private const uint UntilForegroundFlag = 0x0C;

    /// <summary>The operation that calls Windows.</summary>
    private static readonly FlashWindowOperation NativeFlash = FlashNative;

    /// <summary>Flashes the taskbar button and the caption of a window until the user activates the window.</summary>
    /// <param name="windowHandle">The handle of a top-level window.</param>
    /// <returns>An object that stops the flashing earlier when you dispose it. You do not have to dispose it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable Request(IntPtr windowHandle) => Request(windowHandle, WindowFlashParts.All);

    /// <summary>Flashes parts of a window until the user activates the window.</summary>
    /// <param name="windowHandle">The handle of a top-level window.</param>
    /// <param name="parts">The parts to flash.</param>
    /// <returns>An object that stops the flashing earlier when you dispose it. You do not have to dispose it.</returns>
    /// <exception cref="ArgumentOutOfRangeException">There is no part to flash.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable Request(IntPtr windowHandle, WindowFlashParts parts) => Request(windowHandle, parts, NativeFlash);

    /// <summary>
    /// Flashes parts of a window a number of times. The taskbar button can stay highlighted afterwards, until the user activates the window or
    /// <see cref="Stop(IntPtr)"/> is called.
    /// </summary>
    /// <param name="windowHandle">The handle of a top-level window.</param>
    /// <param name="parts">The parts to flash.</param>
    /// <param name="count">The number of flashes, which is at least one.</param>
    /// <param name="interval">The time between two flashes in whole milliseconds, or <see cref="TimeSpan.Zero"/> for the blink rate of the cursor.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// There is no part to flash, the count is less than one, or the interval is negative or longer than <see cref="uint.MaxValue"/> milliseconds.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Flash(IntPtr windowHandle, WindowFlashParts parts, int count, TimeSpan interval) =>
        Flash(windowHandle, parts, count, interval, NativeFlash);

    /// <summary>Stops the flashing of a window and removes the highlight of its taskbar button.</summary>
    /// <param name="windowHandle">The handle of a top-level window.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Stop(IntPtr windowHandle) => Stop(windowHandle, NativeFlash);

    /// <summary>Flashes parts of a window until the user activates the window.</summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <param name="parts">The parts to flash.</param>
    /// <param name="flash">The native operation.</param>
    /// <returns>An object that stops the flashing.</returns>
    internal static IDisposable Request(IntPtr windowHandle, WindowFlashParts parts, FlashWindowOperation flash)
    {
        flash(windowHandle, GetFlags(parts) | UntilForegroundFlag, 0, 0);
        return Scope.Create((windowHandle, flash), static flashing => Stop(flashing.windowHandle, flashing.flash));
    }

    /// <summary>Flashes parts of a window a number of times.</summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <param name="parts">The parts to flash.</param>
    /// <param name="count">The number of flashes.</param>
    /// <param name="interval">The time between two flashes.</param>
    /// <param name="flash">The native operation.</param>
    /// <exception cref="ArgumentOutOfRangeException">The interval is negative or too long.</exception>
    internal static void Flash(IntPtr windowHandle, WindowFlashParts parts, int count, TimeSpan interval, FlashWindowOperation flash)
    {
        var flags = GetFlags(parts);
        Throw.IfNegativeOrZero(count, nameof(count));
        if (interval < TimeSpan.Zero || interval.TotalMilliseconds > uint.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "The interval must be between zero and 4294967295 milliseconds.");
        }

        flash(windowHandle, flags, (uint)count, (uint)interval.TotalMilliseconds);
    }

    /// <summary>Stops the flashing of a window.</summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <param name="flash">The native operation.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Stop(IntPtr windowHandle, FlashWindowOperation flash) => flash(windowHandle, StopFlag, 0, 0);

    /// <summary>Flashes a window with the native function, whose result is only the state before the call.</summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <param name="flags">The FLASHW flags.</param>
    /// <param name="count">The number of flashes.</param>
    /// <param name="interval">The time between two flashes in milliseconds.</param>
    private static unsafe void FlashNative(IntPtr windowHandle, uint flags, uint count, uint interval) => _ = PInvoke.FlashWindowEx(new FLASHWINFO
    {
        cbSize = (uint)sizeof(FLASHWINFO),
        hwnd = (HWND)windowHandle,
        dwFlags = (FLASHWINFO_FLAGS)flags,
        uCount = count,
        dwTimeout = interval,
    });

    /// <summary>Gets the FLASHW flags of the parts.</summary>
    /// <param name="parts">The parts.</param>
    /// <returns>The flags.</returns>
    /// <exception cref="ArgumentOutOfRangeException">There is no part, or an unknown one.</exception>
    private static uint GetFlags(WindowFlashParts parts) =>
        parts is >= WindowFlashParts.Caption and <= WindowFlashParts.All
            ? (uint)parts
            : throw new ArgumentOutOfRangeException(nameof(parts), parts, "Choose the caption, the taskbar button, or both.");
}
