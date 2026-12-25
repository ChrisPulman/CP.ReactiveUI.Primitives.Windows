// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif
/// <summary>Query for native windows.</summary>
public static partial class InteropWindowQueryExtensions
{
    /// <summary>Provides query predicates for a native window.</summary>
    /// <param name="interopWindow">The receiver used by these extension members.</param>
    extension(IInteropWindow interopWindow)
    {
        /// <summary>Check the Classname of the IInteropWindow against a list of know classes which can be ignored.</summary>
        /// <returns>bool.</returns>
        public bool CanIgnoreClass()
        {
            var className = interopWindow.GetClassname();
            foreach (var ignoreClass in IgnoreClasses)
            {
                if (string.Equals(ignoreClass, className, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Is the specified window a visible popup.</summary>
        /// <returns>true if the IInteropWindow is a popup.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPopup() => interopWindow.IsPopup(ignoreKnowClasses: true);

        /// <summary>Is the specified window a visible popup.</summary>
        /// <param name="ignoreKnowClasses">true to ignore some known internal windows classes.</param>
        /// <returns>true if the IInteropWindow is a popup.</returns>
        public bool IsPopup(bool ignoreKnowClasses)
        {
            if (ignoreKnowClasses && interopWindow.CanIgnoreClass())
            {
                return false;
            }

            if (interopWindow.GetInfo().Bounds.IsEmpty)
            {
                return false;
            }

            if (interopWindow.GetParent() != IntPtr.Zero)
            {
                return false;
            }

            var windowInfo = interopWindow.GetInfo();
            var windowStyle = windowInfo.Style;
            if ((windowStyle & WindowStyleFlags.WS_POPUP) == WindowStyleFlags.None)
            {
                return false;
            }

            var extendedWindowStyle = windowInfo.ExtendedStyle;
            return (interopWindow.IsWin8App()
                    || (extendedWindowStyle & ExtendedWindowStyleFlags.WS_EX_NOREDIRECTIONBITMAP) == 0)
                && !interopWindow.IsBackgroundWin10App()
                && (windowStyle & WindowStyleFlags.WS_VISIBLE) != WindowStyleFlags.None
                && !interopWindow.IsMinimized();
        }

        /// <summary>Check if the window is a top level window.</summary>
        /// <returns>bool.</returns>
        /// <remarks>
        /// A window without a title does not count. Without a cached caption, this uses the title that Windows stores, so it does not wait for
        /// the thread of the window.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsTopLevel() => interopWindow.IsTopLevel(ignoreKnowClasses: true);

        /// <summary>Check if the window is a top level window.</summary>
        /// <param name="ignoreKnowClasses">true to ignore classes from the IgnoreClasses list.</param>
        /// <returns>bool.</returns>
        /// <remarks>
        /// A window without a title does not count. Without a cached caption, this uses the title that Windows stores, so it does not wait for
        /// the thread of the window.
        /// </remarks>
        public bool IsTopLevel(bool ignoreKnowClasses)
        {
            if (ignoreKnowClasses && interopWindow.CanIgnoreClass())
            {
                return false;
            }

            var info = interopWindow.GetInfo();
            if (info.Bounds.IsEmpty)
            {
                return false;
            }

            if (interopWindow.GetParent() != IntPtr.Zero)
            {
                return false;
            }

            return HasTopLevelStyle(interopWindow, info, info.ExtendedStyle);
        }
    }

    /// <summary>Extension members for <c>bool</c>.</summary>
    /// <param name="ignoreKnownClasses">The receiver used by these extension members.</param>
    extension(bool ignoreKnownClasses)
    {
        /// <summary>Iterate the Top level windows, from top to bottom.</summary>
        /// <returns>IEnumerable with all the top level windows.</returns>
        public IEnumerable<IInteropWindow> GetTopLevelWindows()
        {
            foreach (var possibleTopLevel in GetTopWindows())
            {
                if (possibleTopLevel.IsTopLevel(ignoreKnownClasses))
                {
                    yield return possibleTopLevel;
                }
            }
        }
    }

    /// <summary>Extension members for <c>int</c>.</summary>
    /// <param name="processId">The receiver used by these extension members.</param>
    extension(int processId)
    {
        /// <summary>Find windows belonging to the same process (thread) as the process ID.</summary>
        /// <returns>IEnumerable with IInteropWindow.</returns>
        /// <exception cref="ArgumentException">Thrown by the enumeration when no process with this ID is running.</exception>
        public IEnumerable<IInteropWindow> GetWindowsForProcess()
        {
            using var process = Process.GetProcessById(processId);
            foreach (ProcessThread thread in process.Threads)
            {
                var handles = User32Api.EnumThreadWindows(thread.Id);
                thread.Dispose();
                foreach (var handle in handles)
                {
                    yield return InteropWindowFactory.CreateFor(handle);
                }
            }
        }
    }

    /// <summary>Default window classes which can be ignored.</summary>
    private static readonly string[] DefaultIgnoreClasses = ["Progman", "Button", "Dwm"];

    /// <summary>Gets window classes which can be ignored.</summary>
    public static ConcurrentBag<string> IgnoreClasses { get; } = new(DefaultIgnoreClasses);

    /// <summary>Get the window with which the user is currently working.</summary>
    /// <returns>IInteropWindow.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IInteropWindow GetForegroundWindow() => InteropWindowFactory.CreateFor(User32Api.GetForegroundWindow());

    /// <summary>Gets the Desktop window.</summary>
    /// <returns>IInteropWindow for the desktop window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IInteropWindow GetDesktopWindow() => InteropWindowFactory.CreateFor(User32Api.GetDesktopWindow());

    /// <summary>Iterate the Top level windows, from top to bottom.</summary>
    /// <returns>IEnumerable with all the top level windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<IInteropWindow> GetTopLevelWindows() => GetTopLevelWindows(ignoreKnownClasses: true);

    /// <summary>Iterate the windows, from top to bottom.</summary>
    /// <returns>IEnumerable with all the top level windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<IInteropWindow> GetTopWindows() => GetTopWindows(null);

    /// <summary>Checks style flags that determine whether a window is top-level.</summary>
    /// <param name="interopWindow">Window to inspect.</param>
    /// <param name="info">Window information.</param>
    /// <param name="extendedWindowStyle">Extended window style.</param>
    /// <returns>true when the style flags describe a top-level window.</returns>
    private static bool HasTopLevelStyle(IInteropWindow interopWindow, WindowInfo info, ExtendedWindowStyleFlags extendedWindowStyle) =>
        (extendedWindowStyle & ExtendedWindowStyleFlags.WS_EX_TOOLWINDOW) == 0
            && (interopWindow.IsWin8App()
                || (extendedWindowStyle & ExtendedWindowStyleFlags.WS_EX_NOREDIRECTIONBITMAP) == 0)
            && !interopWindow.IsBackgroundWin10App()
            && (info.Style & WindowStyleFlags.WS_VISIBLE) != WindowStyleFlags.None
            && HasTitle(interopWindow)
            && !interopWindow.IsMinimized();

    /// <summary>
    /// Checks the title, and reads it without a message, because the caller did not choose the window and its thread can be busy. An empty
    /// title is not kept. So GetCaption still asks the window, which can answer with a text that Windows does not know.
    /// </summary>
    /// <param name="interopWindow">Window to inspect.</param>
    /// <returns>true when the window has a title.</returns>
    private static bool HasTitle(IInteropWindow interopWindow)
    {
        if (interopWindow.Caption is { } caption)
        {
            return caption.Length != 0;
        }

        var title = User32Api.GetTitle(interopWindow.Handle);
        if (title.Length == 0)
        {
            return false;
        }

        interopWindow.Caption = title;
        return true;
    }
}
