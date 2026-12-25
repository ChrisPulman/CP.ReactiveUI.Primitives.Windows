// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Registers a window as an app bar, keeps it at its screen edge, and removes the registration at the end. Everything runs on the thread
/// of the window, so there is no lock.
/// </summary>
/// <param name="observer">The observer of the placements.</param>
/// <param name="window">The handle of the window.</param>
/// <param name="edge">The screen edge.</param>
/// <param name="thickness">The width of a vertical or the height of a horizontal app bar in physical pixels.</param>
/// <param name="operations">The native operations.</param>
internal sealed class AppBarDocking(IObserver<AppBarPlacement> observer, IntPtr window, AppBarEdges edge, int thickness, AppBarOperations operations) : IObserver<WindowMessageInfo>, IDisposable
{
    /// <summary>The name of the message with which the taskbar notifies the app bars of this library.</summary>
    private const string CallbackMessageName = "CP.ReactiveUI.Primitives.Windows.AppBar";

    /// <summary>ABN_POSCHANGED: the taskbar or another app bar has a new position.</summary>
    private const long PositionChangedNotification = 1;

    /// <summary>ABN_FULLSCREENAPP: the first full-screen application opened, or the last one closed.</summary>
    private const long FullScreenNotification = 2;

    /// <summary>The message with which the taskbar notifies this app bar.</summary>
    private readonly uint _callbackMessage = WindowsMessage.RegisterWindowsMessage(CallbackMessageName);

    /// <summary>The message that announces a new taskbar.</summary>
    private readonly uint _taskbarCreatedMessage = TaskbarCreatedMessage.GetIdentifier();

    /// <summary>Owns the subscription to the messages of the window.</summary>
    private readonly AssignmentSlot _messages = new();

    /// <summary>The bounds that the taskbar was asked for last, or empty bounds after a registration.</summary>
    private NativeRect _requestedBounds;

    /// <summary>The bounds that the window got last.</summary>
    private NativeRect _bounds;

    /// <summary>A value indicating whether a full-screen application is open.</summary>
    private bool _isFullScreenAppOpen;

    /// <summary>A value indicating whether the window was topmost before the full-screen application opened.</summary>
    private bool _wasTopmost;

    /// <summary>A value indicating whether this object registered the window, so that it never removes the registration of another one.</summary>
    private bool _isRegistered;

    /// <inheritdoc />
    public void OnNext(WindowMessageInfo value)
    {
        var number = (uint)value.Message;
        if (_messages.IsDisposed)
        {
            return;
        }

        if (number == _callbackMessage)
        {
            HandleNotification(value.WordParam, value.LongParam != 0);
        }
        else if (number == _taskbarCreatedMessage)
        {
            RegisterAgain();
        }
        else
        {
            HandleWindowMessage(value.Message);
        }
    }

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        if (_messages.IsDisposed)
        {
            return;
        }

        Dispose();
        GuardedDelivery.Error(observer, error);
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        if (_messages.IsDisposed)
        {
            return;
        }

        Dispose();
        GuardedDelivery.Completed(observer);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _messages.Dispose();
        if (!_isRegistered)
        {
            return;
        }

        _isRegistered = false;
        _ = Send(AppBarMessages.Remove);
    }

    /// <summary>Listens to the window, and then registers and places it.</summary>
    /// <param name="messages">The messages of the window.</param>
    internal void Start(IObservable<WindowMessageInfo> messages)
    {
        _messages.Create(messages.Subscribe(this));
        if (_messages.IsDisposed)
        {
            return;
        }

        _ = operations.AllowMessage(window, _callbackMessage);
        _ = operations.AllowMessage(window, _taskbarCreatedMessage);
        Register();
    }

    /// <summary>Handles a notification of the taskbar.</summary>
    /// <param name="notification">The ABN value.</param>
    /// <param name="isOpening">For the notification about a full-screen application, whether it opens.</param>
    private void HandleNotification(long notification, bool isOpening)
    {
        if (notification == PositionChangedNotification)
        {
            UpdatePosition();
        }
        else if (notification == FullScreenNotification && isOpening != _isFullScreenAppOpen)
        {
            ChangeOrder(isOpening);
            Publish();
        }
    }

    /// <summary>Handles the messages for which the taskbar needs a report, and those that change the place of the window.</summary>
    /// <param name="message">The message.</param>
    private void HandleWindowMessage(WindowsMessages message)
    {
        switch (message)
        {
            case WindowsMessages.WM_ACTIVATE:
            {
                _ = Send(AppBarMessages.Activate);
                break;
            }

            case WindowsMessages.WM_WINDOWPOSCHANGED:
            {
                _ = Send(AppBarMessages.WindowPositionChanged);
                break;
            }

            case WindowsMessages.WM_DISPLAYCHANGE:
            {
                UpdatePosition();
                break;
            }

            // The registration must be removed while the window still exists. A form that gets a new handle needs a new subscription.
            case WindowsMessages.WM_DESTROY:
            {
                OnCompleted();
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Puts the window behind a full-screen application, or back to its former place.</summary>
    /// <param name="isOpening">Whether the application opens.</param>
    private void ChangeOrder(bool isOpening)
    {
        _isFullScreenAppOpen = isOpening;
        if (isOpening)
        {
            _wasTopmost = operations.IsTopmost(window);
            operations.SetOrder(window, AppBarNative.Bottom);
            return;
        }

        operations.SetOrder(window, _wasTopmost ? AppBarNative.Topmost : AppBarNative.Top);
    }

    /// <summary>
    /// Registers the window with a new taskbar. Windows also announces one after a change of the DPI of the primary display, when it still
    /// has the registration. A new taskbar reports an open full-screen application again.
    /// </summary>
    private void RegisterAgain()
    {
        _ = Send(AppBarMessages.Remove);
        if (_isFullScreenAppOpen)
        {
            ChangeOrder(false);
        }

        Register();
    }

    /// <summary>Registers the window and places it.</summary>
    private void Register()
    {
        _requestedBounds = NativeRect.Empty;
        _isRegistered = Send(AppBarMessages.New);
        if (!_isRegistered)
        {
            OnError(new InvalidOperationException("The taskbar did not accept the window as an app bar. There is no taskbar, or the window is docked already."));
            return;
        }

        UpdatePosition();
    }

    /// <summary>
    /// Asks the taskbar for the free area at the edge, and takes it when it changed. The comparison is needed because ABM_SETPOS sends
    /// ABN_POSCHANGED to all app bars, also to this one.
    /// </summary>
    private void UpdatePosition()
    {
        if (operations.GetDisplay(window) is not { } display)
        {
            return;
        }

        var request = CreateRequest(display);
        request = CreateRequest(operations.Send(AppBarMessages.QueryPosition, request).Bounds);
        if (request.Bounds == _requestedBounds)
        {
            return;
        }

        _requestedBounds = request.Bounds;
        var bounds = operations.Send(AppBarMessages.SetPosition, request).Bounds;

        // A notification that arrived during the call can have moved the window already.
        if (request.Bounds != _requestedBounds)
        {
            return;
        }

        _bounds = bounds;
        operations.Move(window, bounds);
        Publish();
    }

    /// <summary>Creates a request for the area at the edge of an available area.</summary>
    /// <param name="available">The available area.</param>
    /// <returns>The request.</returns>
    private AppBarData CreateRequest(NativeRect available)
    {
        var data = CreateData();
        data.AppBarEdge = edge;
        data.Bounds = edge switch
        {
            AppBarEdges.Left => new(available.Left, available.Top, thickness, available.Height),
            AppBarEdges.Top => new(available.Left, available.Top, available.Width, thickness),
            AppBarEdges.Right => new(available.Right - thickness, available.Top, thickness, available.Height),
            _ => new(available.Left, available.Bottom - thickness, available.Width, thickness),
        };
        return data;
    }

    /// <summary>Sends a message that needs only the window and the callback message.</summary>
    /// <param name="message">The message.</param>
    /// <returns>Whether the taskbar accepted it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool Send(AppBarMessages message) => operations.Send(message, CreateData()).IsAccepted;

    /// <summary>Creates the members that every message can have.</summary>
    /// <returns>The data.</returns>
    private AppBarData CreateData()
    {
        var data = AppBarData.Create();
        data.SetWindowHandle(window);
        data.CallbackMessageIdentifier = _callbackMessage;
        return data;
    }

    /// <summary>Delivers the placement, and ends the docking when the observer throws.</summary>
    private void Publish()
    {
        if (!GuardedDelivery.TryNext(observer, new(_bounds, _isFullScreenAppOpen)))
        {
            Dispose();
        }
    }
}
