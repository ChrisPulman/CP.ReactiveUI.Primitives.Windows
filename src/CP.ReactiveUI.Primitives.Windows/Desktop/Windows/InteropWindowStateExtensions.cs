// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif

/// <summary>Reads and changes how a window relates to other windows and to screen capture.</summary>
public static class InteropWindowStateExtensions
{
    /// <summary>The insertion position above all windows that are not topmost (HWND_TOPMOST).</summary>
    private const int TopmostPosition = -1;

    /// <summary>The insertion position above all windows that are not topmost, for a window that must not be topmost itself (HWND_NOTOPMOST).</summary>
    private const int NotTopmostPosition = -2;

    /// <summary>The first Windows build that leaves a window out of a capture instead of showing it black.</summary>
    private const int ExcludeFromCaptureBuild = 19_041;

    /// <summary>Provides state members for a top-level window.</summary>
    /// <param name="window">The window.</param>
    extension(IInteropWindow window)
    {
        /// <summary>Determines whether the window stays above all normal windows.</summary>
        /// <returns><see langword="true" /> when the window is topmost.</returns>
        public bool IsTopmost()
        {
            Throw.IfNull(window);
            return (window.GetInfo(forceUpdate: true).ExtendedStyle & ExtendedWindowStyleFlags.WS_EX_TOPMOST) != 0;
        }

        /// <summary>
        /// Keeps the window above all normal windows, or ends that. The window is not activated. Call it when the window is visible, because Windows
        /// can ignore it for a window that was never shown.
        /// </summary>
        /// <param name="isTopmost">Whether the window stays above others.</param>
        /// <returns>
        /// <see langword="true" /> when the window has the state; <see langword="false" /> when Windows ignored the change, or for a window of a
        /// process with higher rights.
        /// </returns>
        public bool SetTopmost(bool isTopmost)
        {
            Throw.IfNull(window);
            var isAccepted = User32Api.SetWindowPos(
                window.Handle,
                (IntPtr)(isTopmost ? TopmostPosition : NotTopmostPosition),
                0,
                0,
                0,
                0,
                WindowPos.SWP_NOACTIVATE | WindowPos.SWP_NOMOVE | WindowPos.SWP_NOSIZE);

            // Windows reports success also for a change that it ignores.
            return window.IsTopmost() == isTopmost && isAccepted;
        }

        /// <summary>Determines whether the content of the window is hidden from screen captures.</summary>
        /// <returns><see langword="true" /> when captures show no content.</returns>
        public bool IsExcludedFromCapture()
        {
            Throw.IfNull(window);
            return User32Api.GetWindowDisplayAffinity(window.Handle, out var affinity) && affinity != WindowDisplayAffinity.None;
        }

        /// <summary>
        /// Hides the content of a window of this process from screenshots, recordings and screen sharing. The window is missing in a capture from Windows 10
        /// version 2004 on, and black before. It is no protection against a determined user, who can take a photograph.
        /// </summary>
        /// <param name="isExcluded">Whether captures leave the window out.</param>
        /// <returns><see langword="true" /> when Windows accepted the setting; <see langword="false" /> for a window of another process.</returns>
        public bool SetExcludedFromCapture(bool isExcluded)
        {
            Throw.IfNull(window);
            return User32Api.SetWindowDisplayAffinity(window.Handle, isExcluded ? GetExclusion() : WindowDisplayAffinity.None);
        }
    }

    /// <summary>Gets the strongest exclusion of the running Windows version.</summary>
    /// <returns>The display affinity.</returns>
    private static WindowDisplayAffinity GetExclusion() =>
        WindowsVersion.IsWindows10BuildOrLater(ExcludeFromCaptureBuild) ? WindowDisplayAffinity.ExcludeFromCapture : WindowDisplayAffinity.Monitor;
}
