// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Creates controllers for the taskbar buttons of forms.</summary>
public static class TaskbarButtonFormsExtensions
{
    /// <summary>Provides extension members for <see cref="Form"/>.</summary>
    /// <param name="form">The form.</param>
    extension(Form form)
    {
        /// <summary>Creates the controller for the taskbar button of the form. Call it on the thread of the form.</summary>
        /// <returns>The controller. It also works before the form is visible. Dispose it before the form closes.</returns>
        /// <exception cref="ArgumentNullException">The form is <see langword="null"/>.</exception>
        /// <exception cref="ObjectDisposedException">The form has been disposed.</exception>
        public TaskbarButton CreateTaskbarButton()
        {
            Throw.IfNull(form, nameof(form));
            return TaskbarButton.Create(form.IsHandleCreated ? form.Handle : IntPtr.Zero, form.ObserveWindowMessages());
        }
    }
}
