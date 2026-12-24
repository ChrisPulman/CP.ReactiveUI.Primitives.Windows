// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms;
#endif
/// <summary>Passes the messages of a form to a DPI handler, also after the form has recreated its handle.</summary>
internal sealed class FormDpiConnection : IDisposable
{
    /// <summary>The connected form.</summary>
    private readonly Form _form;

    /// <summary>The handler that receives the messages.</summary>
    private readonly DpiHandler _dpiHandler;

    /// <summary>Creates the message stream of the form.</summary>
    private readonly Func<Control, IObservable<WindowMessageInfo>> _windowMessageSource;

    /// <summary>Indicates whether non-client DPI scaling is enabled for each handle.</summary>
    private readonly bool _scalesNonClientArea;

    /// <summary>The subscription to the messages of the current handle.</summary>
    private IDisposable _messageSubscription;

    /// <summary>Initializes a new instance of the <see cref="FormDpiConnection" /> class.</summary>
    /// <param name="form">The form to connect.</param>
    /// <param name="dpiHandler">The handler that receives the messages.</param>
    /// <param name="windowMessageSource">Creates the message stream of the form.</param>
    /// <param name="scalesNonClientArea">A value indicating whether non-client DPI scaling is enabled for each handle.</param>
    internal FormDpiConnection(
        Form form,
        DpiHandler dpiHandler,
        Func<Control, IObservable<WindowMessageInfo>> windowMessageSource,
        bool scalesNonClientArea)
    {
        _form = form;
        _dpiHandler = dpiHandler;
        _windowMessageSource = windowMessageSource;
        _scalesNonClientArea = scalesNonClientArea;
        _messageSubscription = SubscribeToMessages();
        form.HandleCreated += OnHandleCreated;
        form.Disposed += OnFormDisposed;
        if (!scalesNonClientArea || !form.IsHandleCreated)
        {
            return;
        }

        InitializeHandle();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _form.HandleCreated -= OnHandleCreated;
        _form.Disposed -= OnFormDisposed;
        _messageSubscription.Dispose();
    }

    /// <summary>Subscribes to the messages of the form.</summary>
    /// <returns>The message subscription.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IDisposable SubscribeToMessages() => _windowMessageSource(_form).Subscribe(OnMessage);

    /// <summary>Reports the current handle to the DPI handler as if its creation messages had been received.</summary>
    private void InitializeHandle()
    {
        var windowHandle = _form.Handle.ToInt64();
        if (_scalesNonClientArea)
        {
            _ = _dpiHandler.HandleWindowMessages(WindowMessageInfo.Create(windowHandle, (int)WindowsMessages.WM_NCCREATE, 0L, 0L));
        }

        _ = _dpiHandler.HandleWindowMessages(WindowMessageInfo.Create(windowHandle, (int)WindowsMessages.WM_CREATE, 0L, 0L));
    }

    /// <summary>Passes a message to the DPI handler. The end of a handle is ignored because the form can create another one.</summary>
    /// <param name="message">The window message.</param>
    private void OnMessage(WindowMessageInfo message)
    {
        if (message.Message == WindowsMessages.WM_DESTROY)
        {
            return;
        }

        _ = _dpiHandler.HandleWindowMessages(message);
    }

    /// <summary>Follows the form to its new handle.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event data.</param>
    private void OnHandleCreated(object sender, EventArgs e)
    {
        _messageSubscription.Dispose();
        _messageSubscription = SubscribeToMessages();
        InitializeHandle();
    }

    /// <summary>Completes the DPI handler when the form is disposed.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event data.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void OnFormDisposed(object sender, EventArgs e) => _dpiHandler.Complete();
}
