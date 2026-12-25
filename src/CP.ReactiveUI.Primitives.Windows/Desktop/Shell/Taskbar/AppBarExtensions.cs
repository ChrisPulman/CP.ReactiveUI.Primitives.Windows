// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Docks windows to an edge of the screen, as the taskbar does.</summary>
public static class AppBarExtensions
{
    /// <summary>Provides app bar members for a form.</summary>
    /// <param name="form">The form, normally without a border and without a taskbar button.</param>
    extension(Form form)
    {
        /// <summary>
        /// Docks the form to an edge of its display while there is a subscription, and reserves the area, so that maximized windows do not
        /// cover it. Subscribe and dispose on the thread of the form. Subscribe once for each form.
        /// </summary>
        /// <param name="edge">The screen edge.</param>
        /// <param name="thickness">The width at the left or right edge, or the height at the top or bottom edge, in physical pixels.</param>
        /// <returns>
        /// The placement and its changes on the thread of the form. The stream completes when the handle of the form is destroyed. It ends
        /// with an <see cref="InvalidOperationException"/> when there is no taskbar or the form is docked already.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">The edge is unknown, or the thickness is less than one.</exception>
        /// <remarks>
        /// The form is behind other windows while a full-screen application is open. Set <see cref="Form.TopMost"/>, because Windows can
        /// leave a form that is not topmost behind the windows that overlap it afterwards.
        /// </remarks>
        public IObservable<AppBarPlacement> DockToEdge(AppBarEdges edge, int thickness)
        {
            Throw.IfNull(form);
            return Dock(() => form.Handle, () => form.ObserveWindowMessages(), edge, thickness, AppBarOperations.Native);
        }
    }

    /// <summary>Provides app bar members for a WPF window.</summary>
    /// <param name="window">The window, normally with the style None, without resizing and without a taskbar button.</param>
    extension(Window window)
    {
        /// <summary>
        /// Docks the window to an edge of its display while there is a subscription, and reserves the area, so that maximized windows do not
        /// cover it. Subscribe after the event SourceInitialized. Subscribe and dispose on the thread of the window. Subscribe once for
        /// each window.
        /// </summary>
        /// <param name="edge">The screen edge.</param>
        /// <param name="thickness">The width at the left or right edge, or the height at the top or bottom edge, in physical pixels.</param>
        /// <returns>
        /// The placement and its changes on the thread of the window. The stream completes when the window is closed. It ends with an
        /// <see cref="InvalidOperationException"/> when the window has no handle yet, there is no taskbar, or the window is docked already.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">The edge is unknown, or the thickness is less than one.</exception>
        /// <remarks>
        /// The window is behind other windows while a full-screen application is open. Set <see cref="Window.Topmost"/>, because Windows
        /// can leave a window that is not topmost behind the windows that overlap it afterwards.
        /// </remarks>
        public IObservable<AppBarPlacement> DockToEdge(AppBarEdges edge, int thickness)
        {
            Throw.IfNull(window);
            return Dock(() => new WindowInteropHelper(window).Handle, () => window.ObserveWindowMessages(), edge, thickness, AppBarOperations.Native);
        }
    }

    /// <summary>Creates the stream that docks a window.</summary>
    /// <param name="getHandle">Gets the handle of the window, or zero when it has none.</param>
    /// <param name="getMessages">Gets the messages of the window.</param>
    /// <param name="edge">The screen edge.</param>
    /// <param name="thickness">The thickness in physical pixels.</param>
    /// <param name="operations">The native operations.</param>
    /// <returns>The placements.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The edge is unknown, or the thickness is less than one.</exception>
    internal static IObservable<AppBarPlacement> Dock(
        Func<IntPtr> getHandle,
        Func<IObservable<WindowMessageInfo>> getMessages,
        AppBarEdges edge,
        int thickness,
        AppBarOperations operations)
    {
        if (edge is < AppBarEdges.Left or > AppBarEdges.Bottom)
        {
            throw new ArgumentOutOfRangeException(nameof(edge), edge, "The screen edge is unknown.");
        }

        Throw.IfNegativeOrZero(thickness, nameof(thickness));
        return ReactiveSignal.Create<AppBarPlacement>(observer =>
        {
            var handle = getHandle();
            if (handle == IntPtr.Zero)
            {
                GuardedDelivery.Error(observer, new InvalidOperationException("The window has no handle yet. Subscribe after the event SourceInitialized."));
                return EmptyDisposable.Instance;
            }

            AppBarDocking docking = new(observer, handle, edge, thickness, operations);
            docking.Start(getMessages());
            return docking;
        });
    }
}
