// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif

/// <summary>Restores and observes window placements.</summary>
public static class InteropWindowPlacementExtensions
{
    /// <summary>Provides placement members for a native window.</summary>
    /// <param name="window">The window.</param>
    extension(IInteropWindow window)
    {
        /// <summary>
        /// Applies a placement that was saved in an earlier session. A minimized window is opened. A window whose title bar the user cannot reach any more is
        /// moved into the display that shows most of it, or else into the primary one, and made smaller when it does not fit there.
        /// </summary>
        /// <param name="placement">The saved placement.</param>
        /// <returns>The window for fluent calls.</returns>
        public IInteropWindow RestorePlacement(WindowPlacement placement)
        {
            Throw.IfNull(window);
            placement = VisiblePlacement.Open(placement);
            _ = window.SetPlacement(placement);
            if (placement.ShowCmd != ShowWindowCommands.Maximize
                && VisiblePlacement.FindReachableBounds(window.GetInfo(forceUpdate: true, autoCorrect: false).Bounds, DisplayTopology.GetSnapshot()) is { } bounds)
            {
                _ = User32Api.SetWindowPos(window.Handle, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, WindowPos.SWP_NOACTIVATE | WindowPos.SWP_NOZORDER);
            }

            window.Info = null;
            window.Placement = null;
            return window;
        }

        /// <summary>
        /// Observes the placement after the window was moved, resized, minimized, maximized or restored. Subscribe and dispose on the same thread with a
        /// running message pump.
        /// </summary>
        /// <returns>Changed placements without an initial one. Limit the rate before you save them, because a drag creates many.</returns>
        public IObservable<WindowPlacement> ObservePlacementChanges()
        {
            Throw.IfNull(window);
            return InteropWindowObservationExtensions.ObserveChanges(
                window,
                WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_LOCATIONCHANGE),
                WinEvents.EVENT_OBJECT_LOCATIONCHANGE,
                () => window.GetPlacement(forceUpdate: true));
        }
    }
}
