// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms;
#endif
/// <summary>Creates the handle of a form while the calling thread uses a DPI awareness context.</summary>
internal sealed class FormHandleCreator
{
    /// <summary>The form whose handle should be created.</summary>
    private readonly Form _form;

    /// <summary>The primary DPI awareness context.</summary>
    private readonly DpiAwarenessContext _dpiAwarenessContext;

    /// <summary>The fallback DPI awareness context.</summary>
    private readonly DpiAwarenessContext? _alternativeAwarenessContext;

    /// <summary>Initializes a new instance of the <see cref="FormHandleCreator" /> class.</summary>
    /// <param name="form">The form whose handle should be created.</param>
    /// <param name="dpiAwarenessContext">The primary DPI awareness context.</param>
    /// <param name="alternativeAwarenessContext">The fallback DPI awareness context.</param>
    internal FormHandleCreator(Form form, DpiAwarenessContext dpiAwarenessContext, DpiAwarenessContext? alternativeAwarenessContext = null)
    {
        Throw.IfNull(form);
        _form = form;
        _dpiAwarenessContext = dpiAwarenessContext;
        _alternativeAwarenessContext = alternativeAwarenessContext;
    }

    /// <summary>
    /// Creates the form handle when the form has none. The thread context changes back before this method returns, whatever the
    /// handlers of the new handle do.
    /// </summary>
    internal void EnsureHandleCreated()
    {
        if (_form.IsHandleCreated)
        {
            return;
        }

        using var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(_dpiAwarenessContext, _alternativeAwarenessContext);
        _ = _form.Handle;
    }
}
