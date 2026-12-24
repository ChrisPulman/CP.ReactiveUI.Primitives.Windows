// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Controls;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
#endif

/// <summary>Changes the title bar, the border and the material of windows.</summary>
public static partial class DwmApi
{
    /// <summary>The native value for a border that is not drawn (DWMWA_COLOR_NONE).</summary>
    private const uint NoColor = 0xFFFF_FFFE;

    /// <summary>The native value for the color that Windows selects (DWMWA_COLOR_DEFAULT).</summary>
    private const uint DefaultColor = 0xFFFF_FFFF;

    /// <summary>Sets a window attribute that has 32 bits.</summary>
    private static Func<IntPtr, DwmWindowAttributes, uint, HResult> _setWindowAttributeOperation = SetNativeWindowAttribute;

    /// <summary>Allows Windows to draw the title bar and the border of a window in dark colors.</summary>
    /// <param name="windowHandle">The top-level window.</param>
    /// <param name="isDark"><see langword="true" /> for dark colors, <see langword="false" /> for light colors.</param>
    /// <returns><see langword="true" /> when Windows accepted the setting, which needs Windows 11.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetImmersiveDarkMode(IntPtr windowHandle, bool isDark) =>
        SetWindowAttribute(windowHandle, DwmWindowAttributes.UseImmersiveDarkMode, isDark ? 1U : 0U);

    /// <summary>Gets the material that Windows draws behind a window.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <returns>The material, or <see cref="DwmSystemBackdropType.Auto" /> when it cannot be read.</returns>
    public static DwmSystemBackdropType GetSystemBackdrop(IntPtr windowHandle) =>
        _getUIntWindowAttributeOperation(windowHandle, DwmWindowAttributes.SystemBackdropType, out var backdrop, DwordSize).Succeeded()
            ? (DwmSystemBackdropType)backdrop
            : DwmSystemBackdropType.Auto;

    /// <summary>
    /// Selects the material that Windows draws behind a window. It is visible in the title bar, and in the client area only where
    /// the frame was extended with <see cref="ExtendFrameIntoClientArea" /> and the window draws transparent pixels.
    /// </summary>
    /// <param name="windowHandle">The top-level window.</param>
    /// <param name="backdropType">The material.</param>
    /// <returns><see langword="true" /> when Windows accepted the setting, which needs Windows 11 version 22H2.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetSystemBackdrop(IntPtr windowHandle, DwmSystemBackdropType backdropType) =>
        SetWindowAttribute(windowHandle, DwmWindowAttributes.SystemBackdropType, unchecked((uint)backdropType));

    /// <summary>Sets the color of the window border.</summary>
    /// <param name="windowHandle">The top-level window.</param>
    /// <param name="color">The color, a color with alpha zero for no border, or <see langword="null" /> for the color that Windows selects.</param>
    /// <returns><see langword="true" /> when Windows accepted the setting, which needs Windows 11.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetBorderColor(IntPtr windowHandle, DrawingColor? color) =>
        SetWindowAttribute(windowHandle, DwmWindowAttributes.BorderColor, color is { A: 0 } ? NoColor : ToColorReference(color));

    /// <summary>Sets the background color of the title bar.</summary>
    /// <param name="windowHandle">The top-level window.</param>
    /// <param name="color">The color, whose alpha value is ignored, or <see langword="null" /> for the color that Windows selects.</param>
    /// <returns><see langword="true" /> when Windows accepted the setting, which needs Windows 11.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetCaptionColor(IntPtr windowHandle, DrawingColor? color) =>
        SetWindowAttribute(windowHandle, DwmWindowAttributes.CaptionColor, ToColorReference(color));

    /// <summary>Sets the color of the title bar text.</summary>
    /// <param name="windowHandle">The top-level window.</param>
    /// <param name="color">The color, whose alpha value is ignored, or <see langword="null" /> for the color that Windows selects.</param>
    /// <returns><see langword="true" /> when Windows accepted the setting, which needs Windows 11.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetCaptionTextColor(IntPtr windowHandle, DrawingColor? color) =>
        SetWindowAttribute(windowHandle, DwmWindowAttributes.TextColor, ToColorReference(color));

    /// <summary>Extends the window frame, and with it the material of the window, into the client area.</summary>
    /// <param name="windowHandle">The top-level window.</param>
    /// <param name="margins">The margins.</param>
    /// <returns><see langword="true" /> when Windows extended the frame.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static unsafe bool ExtendFrameIntoClientArea(IntPtr windowHandle, DwmMargins margins) =>
        PInvoke.DwmExtendFrameIntoClientArea((HWND)windowHandle, (MARGINS*)&margins).Succeeded;

    /// <summary>Converts a color to the native order of its channels.</summary>
    /// <param name="color">The color, or <see langword="null" /> for the color that Windows selects.</param>
    /// <returns>The native color.</returns>
    internal static uint ToColorReference(DrawingColor? color) =>
        color is { } value ? unchecked((uint)System.Drawing.ColorTranslator.ToWin32(value)) : DefaultColor;

    /// <summary>Replaces the operation that sets a window attribute for a test.</summary>
    /// <param name="operation">The replacement.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideSetWindowAttributeForTesting(Func<IntPtr, DwmWindowAttributes, uint, HResult> operation) =>
        Scope.Create(Interlocked.Exchange(ref _setWindowAttributeOperation, operation), static previous => Volatile.Write(ref _setWindowAttributeOperation, previous));

    /// <summary>Sets a window attribute that has 32 bits.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true" /> when Windows accepted the value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SetWindowAttribute(IntPtr windowHandle, DwmWindowAttributes attribute, uint value) =>
        Volatile.Read(ref _setWindowAttributeOperation)(windowHandle, attribute, value).Succeeded();

    /// <summary>Calls the native function with a value that has 32 bits.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe HResult SetNativeWindowAttribute(IntPtr windowHandle, DwmWindowAttributes attribute, uint value) =>
        DwmSetWindowAttribute(windowHandle, attribute, (IntPtr)(&value), DwordSize);
}
