// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms;
#endif
/// <summary>Extensions for Windows Form.</summary>
public static class FormsDpiExtensions
{
    /// <summary>Creates the window-message stream for a Windows Forms control.</summary>
    private static Func<Control, IObservable<WindowMessageInfo>> _windowMessageSource =
        static control => control.ObserveWindowMessages();

    /// <summary>Extension methods for context menu strips.</summary>
    /// <param name="contextMenuStrip">The context menu strip to attach DPI behavior to.</param>
    extension(ContextMenuStrip contextMenuStrip)
    {
        /// <summary>
        /// Handle DPI changes for the specified ContextMenuStrip. A menu without a handle gets one at once, while the calling thread
        /// uses a per-monitor DPI awareness context.
        /// </summary>
        /// <returns>DpiHandler.</returns>
        public DpiHandler AttachDpiHandler()
        {
            Throw.IfNull(contextMenuStrip);

            var windowMessages = _windowMessageSource(contextMenuStrip);
            DpiHandler dpiHandler = new(needsListenerWorkaround: true, changesThreadContext: false);
            dpiHandler.MessageHandler = windowMessages.Subscribe(message =>
            {
                if (message.Message == WindowsMessages.WM_DESTROY && contextMenuStrip.RecreatingHandle)
                {
                    return;
                }

                _ = dpiHandler.HandleContextMenuMessages(message);
            });
            EnsureHandleCreated(dpiHandler, contextMenuStrip);
            return dpiHandler;
        }
    }

    /// <summary>Extension methods for forms.</summary>
    /// <param name="form">The form to attach DPI behavior to.</param>
    extension(Form form)
    {
        /// <summary>
        ///     Handle DPI changes for the specified Form
        ///     Using this DOES NOT enable dpi scaling in the non client area, for this you will need to call:
        ///     DpiHandler.TryEnableNonClientDpiScaling(this.Handle) from the WndProc in the WM_NCCREATE message.
        ///     A form without a handle gets one at once, while the calling thread uses a per-monitor DPI awareness context.
        ///     Prefer AttachDpiAwareBehavior, which also enables the scaling of the non client area.
        ///     The handler follows the form when its handle is recreated and ends when the form is disposed.
        /// </summary>
        /// <returns>DpiHandler.</returns>
        /// <remarks>
        ///     Windows Forms on .NET creates every handle of a form in the DPI awareness context that the thread had when the form was
        ///     constructed, so construct the form inside <see cref="NativeDpiMethods.DefaultScopedThreadDpiAwarenessContext" />.
        /// </remarks>
        public DpiHandler AttachDpiHandler()
        {
            Throw.IfNull(form);
            Throw.IfDisposed(form.IsDisposed, form);

            DpiHandler dpiHandler = new(needsListenerWorkaround: true, changesThreadContext: false);
            dpiHandler.MessageHandler = new FormDpiConnection(form, dpiHandler, _windowMessageSource, scalesNonClientArea: false);
            EnsureHandleCreated(dpiHandler, form);
            return dpiHandler;
        }

        /// <summary>Attach DPI-aware behavior to the specified Form.</summary>
        /// <returns>DPI-aware form behavior.</returns>
        public DpiAwareFormBehavior AttachDpiAwareBehavior() => new(form);

        /// <summary>Attach DPI-unaware behavior to the specified Form.</summary>
        /// <returns>DPI-unaware form behavior.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public DpiUnawareFormBehavior AttachDpiUnawareBehavior() => CreateDpiUnawareBehavior(form);
    }

    /// <summary>Exchanges the Forms message source for deterministic tests.</summary>
    /// <param name="windowMessageSource">The replacement message source.</param>
    /// <returns>The previous message source.</returns>
    internal static Func<Control, IObservable<WindowMessageInfo>> ExchangeWindowMessageSource(
        Func<Control, IObservable<WindowMessageInfo>> windowMessageSource)
    {
        Throw.IfNull(windowMessageSource);
        var previousWindowMessageSource = _windowMessageSource;
        _windowMessageSource = windowMessageSource;
        return previousWindowMessageSource;
    }

    /// <summary>Creates the handle of a control in a per-monitor DPI awareness context when the control has none.</summary>
    /// <param name="dpiHandler">The handler that follows the control.</param>
    /// <param name="control">The control.</param>
    private static void EnsureHandleCreated(DpiHandler dpiHandler, Control control)
    {
        if (control.IsHandleCreated)
        {
            return;
        }

        dpiHandler.CreatePerMonitorWindow(() => _ = control.Handle);
    }

    /// <summary>Creates DPI-unaware behavior for the specified form.</summary>
    /// <param name="form">The form to attach to.</param>
    /// <returns>DPI-unaware form behavior.</returns>
    private static DpiUnawareFormBehavior CreateDpiUnawareBehavior(Form form) => new(form);
}
