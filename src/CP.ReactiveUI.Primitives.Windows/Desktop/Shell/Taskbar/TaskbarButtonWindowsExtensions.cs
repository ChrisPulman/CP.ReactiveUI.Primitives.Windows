// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows;
using System.Windows.Interop;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Creates controllers for the taskbar buttons of WPF windows.</summary>
public static class TaskbarButtonWindowsExtensions
{
    /// <summary>Provides extension members for <see cref="Window"/>.</summary>
    /// <param name="window">The window.</param>
    extension(Window window)
    {
        /// <summary>Creates the controller for the taskbar button of the window. Call it on the thread of the window.</summary>
        /// <returns>The controller. It also works before the window is visible. Dispose it before the window closes.</returns>
        /// <exception cref="ArgumentNullException">The window is <see langword="null"/>.</exception>
        public TaskbarButton CreateTaskbarButton()
        {
            Throw.IfNull(window, nameof(window));
            return TaskbarButton.Create(new WindowInteropHelper(window).Handle, window.ObserveWindowMessages());
        }
    }
}
