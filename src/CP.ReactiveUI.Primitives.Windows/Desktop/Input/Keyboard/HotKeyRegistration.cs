// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>
/// Owns the registration of one hot key. Windows accepts the registration and its release only on the thread that owns the window. So other
/// threads post a private message, and the thread of the window then registers or releases the hot key.
/// </summary>
/// <param name="request">The hot key.</param>
/// <param name="observer">The recipient.</param>
/// <param name="operations">The native operations.</param>
internal sealed class HotKeyRegistration(HotKeyRequest request, IObserver<HotKey> observer, HotKeyOperations operations) : IObserver<WindowMessage>, IDisposable
{
    /// <summary>Synchronizes the state with the messages that are posted for it.</summary>
    private readonly Lock _gate = new();

    /// <summary>The message subscription, which stays until the thread of the window released the hot key.</summary>
    private readonly AssignmentSlot _messages = new();

    /// <summary>The window handle subscription.</summary>
    private readonly AssignmentSlot _handles = new();

    /// <summary>The window, or zero before it exists.</summary>
    private long _window;

    /// <summary>Whether the stream ended or was released.</summary>
    private bool _hasEnded;

    /// <summary>Whether Windows accepted the hot key. Only the thread of the window uses this.</summary>
    private bool _isRegistered;

    /// <summary>Handles the messages of this registration on the thread of the window.</summary>
    /// <param name="value">The message.</param>
    public void OnNext(WindowMessage value)
    {
        if (value.WParam != request.Identifier)
        {
            return;
        }

        if (value.Msg == WindowsMessages.WM_HOTKEY)
        {
            if (!Volatile.Read(ref _hasEnded))
            {
                observer.OnNext(request.HotKey);
            }
        }
        else if (value.Msg == (WindowsMessages)operations.SynchronizeMessage)
        {
            Synchronize(value.WindowHandle);
        }
    }

    /// <summary>Ends the stream after the window or the registration failed.</summary>
    /// <param name="error">The error.</param>
    public void OnError(Exception error)
    {
        var isFirst = TryEnd();
        ReleaseSubscriptions();
        if (isFirst)
        {
            observer.OnError(error);
        }
    }

    /// <summary>Ends the stream after the window was destroyed, which also releases the hot key.</summary>
    public void OnCompleted()
    {
        var isFirst = TryEnd();
        ReleaseSubscriptions();
        if (isFirst)
        {
            observer.OnCompleted();
        }
    }

    /// <summary>
    /// Asks the thread of the window to release the hot key. No value is delivered after this call. When it returns, also for a second
    /// caller, the request is in the message queue, so a registration that is posted later finds free keys.
    /// </summary>
    public void Dispose()
    {
        bool isPosted;
        lock (_gate)
        {
            if (_hasEnded)
            {
                return;
            }

            _hasEnded = true;
            isPosted = TryPost();
        }

        _handles.Dispose();
        if (!isPosted)
        {
            _messages.Dispose();
        }
    }

    /// <summary>Subscribes to the window.</summary>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="handles">The window handles.</param>
    internal void Connect(IObservable<WindowMessage> messages, IObservable<long> handles)
    {
        _messages.Create(messages.Subscribe(this));
        _handles.Create(handles.Subscribe(UseWindow));
    }

    /// <summary>Asks the thread of a new window to register the hot key.</summary>
    /// <param name="window">The window, or zero.</param>
    private void UseWindow(long window)
    {
        NativeWin32Exception error;
        lock (_gate)
        {
            _window = window;
            if (_hasEnded || window == 0 || TryPost())
            {
                return;
            }

            error = new(Marshal.GetLastWin32Error());
        }

        // The window publishes its handle under a lock, which an observer must not hold. The thread of the window cannot report the error,
        // because the message that would tell it to do so is the one that Windows refused.
        _ = ThreadPool.UnsafeQueueUserWorkItem(_ => OnError(error), null);
    }

    /// <summary>Registers the hot key, or releases it after the stream ended. Runs on the thread of the window.</summary>
    /// <param name="window">The window.</param>
    private void Synchronize(nint window)
    {
        if (Volatile.Read(ref _hasEnded))
        {
            if (_isRegistered)
            {
                _isRegistered = false;
                _ = operations.Unregister(window, request.Identifier);
            }

            _messages.Dispose();
        }
        else if (!_isRegistered)
        {
            _isRegistered = operations.Register(window, request.Identifier, request.NativeModifiers, (uint)request.HotKey.Key);
            if (!_isRegistered)
            {
                OnError(new NativeWin32Exception(Marshal.GetLastWin32Error()));
            }
        }
    }

    /// <summary>Posts the private message. The caller holds the lock, so the order of the messages is the order of the changes.</summary>
    /// <returns><see langword="true"/> when the thread of the window gets the message.</returns>
    private bool TryPost() => _window != 0 && operations.Post((nint)_window, operations.SynchronizeMessage, request.Identifier);

    /// <summary>Marks the stream as ended.</summary>
    /// <returns><see langword="true"/> for the first call.</returns>
    private bool TryEnd()
    {
        lock (_gate)
        {
            var isFirst = !_hasEnded;
            _hasEnded = true;
            return isFirst;
        }
    }

    /// <summary>Releases both subscriptions.</summary>
    private void ReleaseSubscriptions()
    {
        _handles.Dispose();
        _messages.Dispose();
    }
}
