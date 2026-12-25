// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Controls the button of a window on the taskbar: progress, a small status icon, and buttons, tooltip and part of the thumbnail.</summary>
/// <remarks>
/// <para>
/// The window must be a top-level window of this process with a button on the taskbar, and its thread must process messages. A console
/// window belongs to another process, so a console application cannot use this class. In a service, every method returns <see langword="false"/>.
/// </para>
/// <para>
/// Create one object for each window. Create and dispose it on the thread of the window, and dispose it before the window closes. All other
/// members work on any thread.
/// </para>
/// <para>
/// Windows accepts the settings only after it created the taskbar button, and forgets them when Explorer starts again. The object keeps every
/// setting and sends it again when the button is created. So a method that returns <see langword="false"/> needs no second call.
/// </para>
/// <para>
/// Windows does not show progress in a contrast theme. Do not use <c>TaskbarItemInfo</c> of WPF for the same window, because Windows accepts
/// the thumbnail buttons of only one of them.
/// </para>
/// </remarks>
[DebuggerDisplay("{_progress.State}: {_progress.Value} of 1000, window: {_windowHandle}")]
public sealed class TaskbarButton : IDisposable
{
    /// <summary>The number of buttons that fit below the thumbnail.</summary>
    public static readonly int MaximumThumbnailButtons = 7;

    /// <summary>The name of the message that Windows sends to a window when it created the taskbar button.</summary>
    private const string CreatedMessageName = "TaskbarButtonCreated";

    /// <summary>The number of steps from the start to the end of the progress.</summary>
    private const uint ProgressSteps = 1000;

    /// <summary>The icon that removes the small icon.</summary>
    private static readonly SafeIconHandle NoIcon = new(IntPtr.Zero);

    /// <summary>Synchronizes the settings and the calls to Windows. It is not held while clicks are delivered.</summary>
    private readonly Lock _gate = new();

    /// <summary>The taskbar functions of Windows.</summary>
    private readonly ITaskbarListApi _api;

    /// <summary>The number of the message that Windows sends when it created the taskbar button.</summary>
    private readonly WindowsMessages _createdMessage;

    /// <summary>Receives the clicks and the end of the window messages.</summary>
    private readonly Signal<int> _clicks = new();

    /// <summary>Delivers the clicks. An observer that throws loses only its own subscription.</summary>
    private readonly RestartableShare<int> _sharedClicks;

    /// <summary>The subscription to the messages of the window.</summary>
    private readonly IDisposable _subscription;

    /// <summary>The window, or zero while there is none.</summary>
    private long _windowHandle;

    /// <summary>The current progress.</summary>
    private (TaskbarProgressState State, uint Value) _progress;

    /// <summary>The progress that Windows accepted last, or null.</summary>
    private (TaskbarProgressState State, uint Value)? _acceptedProgress;

    /// <summary>The copy of the small icon, or null.</summary>
    private SafeIconHandle? _overlayIcon;

    /// <summary>The text of the small icon.</summary>
    private string _overlayDescription = string.Empty;

    /// <summary>The thumbnail buttons, or null when the application did not set any.</summary>
    private ThumbnailToolbar? _toolbar;

    /// <summary>Whether the current taskbar button has the thumbnail buttons, which can be added once and then only changed.</summary>
    private bool _hasToolbar;

    /// <summary>The tooltip of the thumbnail, or null for the title of the window.</summary>
    private string? _toolTip;

    /// <summary>The visible part of the window, or null for all of it.</summary>
    private NativeRect? _clip;

    /// <summary>Whether the object has been disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="TaskbarButton"/> class.</summary>
    /// <param name="windowHandle">The window, or zero while it does not exist.</param>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="api">The taskbar functions of Windows.</param>
    private TaskbarButton(IntPtr windowHandle, IObservable<WindowMessageInfo> messages, ITaskbarListApi api)
    {
        _api = api;
        _createdMessage = (WindowsMessages)WindowsMessage.RegisterWindowsMessage(CreatedMessageName);
        _sharedClicks = new(_clicks);
        Attach((long)windowHandle);
        _subscription = messages.Subscribe(OnMessage, OnMessagesFailed, OnMessagesCompleted);
    }

    /// <summary>Creates the controller for the taskbar button of any window.</summary>
    /// <param name="windowHandle">
    /// The top-level window, or zero while it does not exist. The object then takes the window from the first message.
    /// </param>
    /// <param name="messages">The messages of this window. The end of the stream means that the window is gone.</param>
    /// <returns>The controller.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="messages"/> is <see langword="null"/>.</exception>
    /// <remarks>For a form and for a WPF window, use <c>CreateTaskbarButton()</c> of the window.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TaskbarButton Create(IntPtr windowHandle, IObservable<WindowMessageInfo> messages) =>
        Create(windowHandle, messages, new WindowsTaskbarListApi());

    /// <summary>Observes the clicks on the thumbnail buttons.</summary>
    /// <returns>
    /// The position of each button that the user clicks from now on. The first button has the position zero. The values arrive on the thread
    /// of the window. The stream completes when this object is disposed or the window is gone, and it ends with the error of the message stream.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<int> ObserveThumbnailButtonClicks() => _sharedClicks;

    /// <summary>Shows progress as a green bar.</summary>
    /// <param name="value">The completed part from 0 to 1. A value outside is limited, and <see cref="double.NaN"/> counts as 0.</param>
    /// <returns><see langword="true"/> when Windows accepted it now; <see langword="false"/> when the object sends it with the taskbar button.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetProgress(double value) => SetProgress(TaskbarProgressState.Normal, value);

    /// <summary>Shows progress in a state.</summary>
    /// <param name="state">The state, which selects the color or the animation.</param>
    /// <param name="value">
    /// The completed part from 0 to 1. A value outside is limited, and <see cref="double.NaN"/> counts as 0. It has no meaning for
    /// <see cref="TaskbarProgressState.None"/> and <see cref="TaskbarProgressState.Indeterminate"/>.
    /// </param>
    /// <returns><see langword="true"/> when Windows accepted it now; <see langword="false"/> when the object sends it with the taskbar button.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    public bool SetProgress(TaskbarProgressState state, double value)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            return TrySetProgress(state, value);
        }
    }

    /// <summary>Removes the progress.</summary>
    /// <returns><see langword="true"/> when Windows accepted it now; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ClearProgress() => SetProgress(TaskbarProgressState.None, 0D);

    /// <summary>Shows a small icon on the taskbar button, such as a status or a mark for unread messages.</summary>
    /// <param name="icon">The icon, which should have 16 x 16 pixels at 96 DPI. The object keeps a copy.</param>
    /// <param name="description">The text for screen readers.</param>
    /// <returns><see langword="true"/> when Windows accepted it now; <see langword="false"/> when the object sends it with the taskbar button.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> or <paramref name="description"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Windows cannot copy <paramref name="icon"/>, for example because it was destroyed.</exception>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    /// <remarks>
    /// Windows does not show the icon when the taskbar has small buttons. When the windows of an application share one taskbar button, Windows
    /// shows the icon that was set last.
    /// </remarks>
    public bool SetOverlayIcon(SafeIconHandle icon, string description)
    {
        Throw.IfNull(icon, nameof(icon));
        Throw.IfNull(description, nameof(description));
        lock (_gate)
        {
            ThrowIfDisposed();
            return ChangeOverlayIcon(ThumbnailToolbar.CopyIcon(icon, nameof(icon)), description);
        }
    }

    /// <summary>Removes the small icon.</summary>
    /// <returns><see langword="true"/> when Windows accepted it now; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    public bool ClearOverlayIcon()
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            return ChangeOverlayIcon(null, string.Empty);
        }
    }

    /// <summary>Sets the buttons below the thumbnail of the window. A later call can change their number and their order.</summary>
    /// <param name="buttons">
    /// Up to seven buttons from left to right, or an empty list to hide them all. The object copies the icons, which should have the size of
    /// the icons of Windows, 32 x 32 pixels at 96 DPI.
    /// </param>
    /// <returns><see langword="true"/> when Windows accepted them now; <see langword="false"/> when the object sends them with the taskbar button.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="buttons"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="buttons"/> has more than seven buttons, contains <see langword="null"/>, or has an icon that Windows cannot copy.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    /// <remarks>
    /// In an elevated process, the window then accepts <c>WM_COMMAND</c> from every process on the desktop, because Explorer sends the clicks
    /// this way. Such a process can also start the menu items and native buttons of this window, so ask the user before a dangerous command.
    /// The window accepts the message until it closes, also after <see cref="Dispose"/>.
    /// </remarks>
    public bool SetThumbnailButtons(IReadOnlyList<ThumbnailButton> buttons)
    {
        Throw.IfNull(buttons, nameof(buttons));
        lock (_gate)
        {
            ThrowIfDisposed();
            var toolbar = ThumbnailToolbar.Create(buttons);
            var previous = _toolbar;
            _toolbar = toolbar;
            var isAccepted = SendToolbar(toolbar);
            previous?.Dispose();
            return isAccepted;
        }
    }

    /// <summary>Sets the tooltip of the thumbnail.</summary>
    /// <param name="toolTip">The text, or <see langword="null"/> for the title of the window.</param>
    /// <returns><see langword="true"/> when Windows accepted it now; <see langword="false"/> when the object sends it with the taskbar button.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    public bool SetThumbnailToolTip(string? toolTip)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            _toolTip = toolTip;
            return SendToolTip();
        }
    }

    /// <summary>Shows only a part of the window in the thumbnail.</summary>
    /// <param name="clip">The part in client coordinates of the window.</param>
    /// <returns><see langword="true"/> when Windows accepted it now; <see langword="false"/> when the object sends it with the taskbar button.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetThumbnailClip(NativeRect clip) => ChangeClip(clip);

    /// <summary>Shows the whole window in the thumbnail.</summary>
    /// <returns><see langword="true"/> when Windows accepted it now; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ClearThumbnailClip() => ChangeClip(null);

    /// <summary>Removes the settings of this object from the taskbar button and completes the stream of clicks. Call it on the thread of the window.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            Reset();
        }

        _subscription.Dispose();
        _sharedClicks.Close();
        _clicks.Dispose();
    }

    /// <summary>Creates the controller with other taskbar functions, which a test needs.</summary>
    /// <param name="windowHandle">The window, or zero while it does not exist.</param>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="api">The taskbar functions.</param>
    /// <returns>The controller.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="messages"/> is <see langword="null"/>.</exception>
    internal static TaskbarButton Create(IntPtr windowHandle, IObservable<WindowMessageInfo> messages, ITaskbarListApi api)
    {
        Throw.IfNull(messages, nameof(messages));
        return new(windowHandle, messages, api);
    }

    /// <summary>Shows progress, but does nothing after the disposal. A stream can outlive the taskbar button that shows its progress.</summary>
    /// <param name="state">The state.</param>
    /// <param name="value">The completed part from 0 to 1.</param>
    /// <returns><see langword="true"/> when Windows accepted it now.</returns>
    internal bool TrySetProgress(TaskbarProgressState state, double value)
    {
        lock (_gate)
        {
            if (_isDisposed)
            {
                return false;
            }

            _progress = (state, GetSteps(state, value));
            return SendProgress();
        }
    }

    /// <summary>Converts the completed part to steps. Equal steps need no new call to Windows, so a fast stream is cheap.</summary>
    /// <param name="state">The state.</param>
    /// <param name="value">The completed part.</param>
    /// <returns>The steps, which are zero for a state without a value.</returns>
    private static uint GetSteps(TaskbarProgressState state, double value) =>
        state is TaskbarProgressState.None or TaskbarProgressState.Indeterminate || !(value > 0D)
            ? 0U
            : (uint)Math.Round(Math.Min(value, 1D) * ProgressSteps);

    /// <summary>Handles a message of the window on its thread.</summary>
    /// <param name="message">The message.</param>
    private void OnMessage(WindowMessageInfo message)
    {
        if (message.Handle != Volatile.Read(ref _windowHandle))
        {
            Attach(message.Handle);
        }

        if (message.Message == _createdMessage)
        {
            Restore();
        }
        else if (message.Message == WindowsMessages.WM_COMMAND && ThumbnailToolbar.TryGetClickedPosition(message.WordParam, out var position))
        {
            _clicks.OnNext(position);
        }
    }

    /// <summary>Ends the stream of clicks with the error of the message stream.</summary>
    /// <param name="error">The error.</param>
    private void OnMessagesFailed(Exception error)
    {
        Detach();
        _clicks.OnError(error);
    }

    /// <summary>Completes the stream of clicks, because the window is gone.</summary>
    private void OnMessagesCompleted()
    {
        Detach();
        _sharedClicks.Close();
    }

    /// <summary>Takes a new window. A WPF window gets its handle later than the object, and a form can create its handle again.</summary>
    /// <param name="windowHandle">The window, or zero.</param>
    private void Attach(long windowHandle)
    {
        if (windowHandle == 0)
        {
            return;
        }

        lock (_gate)
        {
            _windowHandle = windowHandle;
            _hasToolbar = false;
            _acceptedProgress = null;
            _ = _api.AllowMessage((IntPtr)windowHandle, (uint)_createdMessage);
        }
    }

    /// <summary>Forgets the window, so that no later call uses its handle.</summary>
    private void Detach()
    {
        lock (_gate)
        {
            _windowHandle = 0;
        }
    }

    /// <summary>Sends every setting, because the taskbar has a new button for the window.</summary>
    private void Restore()
    {
        lock (_gate)
        {
            _hasToolbar = false;
            _acceptedProgress = null;
            if (_toolbar is not null)
            {
                _ = SendToolbar(_toolbar);
            }

            if (_progress.State != TaskbarProgressState.None)
            {
                _ = SendProgress();
            }

            if (_overlayIcon is not null)
            {
                _ = SendOverlayIcon();
            }

            if (_toolTip is not null)
            {
                _ = SendToolTip();
            }

            if (_clip is not null)
            {
                _ = SendClip();
            }
        }
    }

    /// <summary>Removes every setting that the application made. The caller holds the gate.</summary>
    private void Reset()
    {
        if (_progress.State != TaskbarProgressState.None)
        {
            _progress = default;
            _ = SendProgress();
        }

        if (_overlayIcon is not null)
        {
            _ = ChangeOverlayIcon(null, string.Empty);
        }

        if (_toolTip is not null)
        {
            _toolTip = null;
            _ = SendToolTip();
        }

        if (_clip is not null)
        {
            _clip = null;
            _ = SendClip();
        }

        if (_toolbar is null)
        {
            return;
        }

        using var hidden = ThumbnailToolbar.Create([]);
        _ = SendToolbar(hidden);
        _toolbar.Dispose();
        _toolbar = null;
    }

    /// <summary>Changes the small icon and releases the previous one. The caller holds the gate.</summary>
    /// <param name="icon">The icon, which this object then owns, or null to remove it.</param>
    /// <param name="description">The text for screen readers.</param>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    private bool ChangeOverlayIcon(SafeIconHandle? icon, string description)
    {
        var previous = _overlayIcon;
        _overlayIcon = icon;
        _overlayDescription = description;
        var isAccepted = SendOverlayIcon();
        previous?.Dispose();
        return isAccepted;
    }

    /// <summary>Changes the visible part of the window.</summary>
    /// <param name="clip">The part, or null for the whole window.</param>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    private bool ChangeClip(NativeRect? clip)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            _clip = clip;
            return SendClip();
        }
    }

    /// <summary>Sends the progress, unless Windows accepted the same one before. The caller holds the gate.</summary>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    private bool SendProgress()
    {
        if (EqualityComparer<(TaskbarProgressState State, uint Value)?>.Default.Equals(_acceptedProgress, _progress))
        {
            return true;
        }

        var isAccepted = Send(static (api, window, progress) => api.SetProgress(window, progress.State, progress.Value, ProgressSteps), _progress);
        _acceptedProgress = isAccepted ? _progress : null;
        return isAccepted;
    }

    /// <summary>Sends the small icon. The caller holds the gate.</summary>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool SendOverlayIcon() => (_overlayIcon ?? NoIcon).UseNativeHandle(icon => Send(
        static (api, window, overlay) => api.SetOverlayIcon(window, overlay.Icon, overlay.Description),
        (Icon: icon, Description: _overlayDescription)));

    /// <summary>
    /// Sends the thumbnail buttons. The caller holds the gate. Windows accepts new buttons only once, and the taskbar can keep them when it
    /// reports a new button. So a refused addition becomes a change.
    /// </summary>
    /// <param name="toolbar">The buttons.</param>
    /// <returns><see langword="true"/> when Windows accepted them.</returns>
    private bool SendToolbar(ThumbnailToolbar toolbar)
    {
        if (!_hasToolbar)
        {
            // A click arrives as WM_COMMAND from Explorer. An elevated process must allow it, but only when there are buttons.
            _ = Send(static (api, window, message) => api.AllowMessage(window, message), (uint)WindowsMessages.WM_COMMAND);
            _hasToolbar = Send(static (api, window, buttons) => api.AddThumbnailButtons(window, buttons), toolbar.Buttons);
            if (_hasToolbar)
            {
                return true;
            }
        }

        _hasToolbar = Send(static (api, window, buttons) => api.UpdateThumbnailButtons(window, buttons), toolbar.Buttons);
        return _hasToolbar;
    }

    /// <summary>Sends the tooltip. The caller holds the gate.</summary>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool SendToolTip() => Send(static (api, window, toolTip) => api.SetThumbnailToolTip(window, toolTip), _toolTip);

    /// <summary>Sends the visible part. The caller holds the gate.</summary>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool SendClip() => Send(static (api, window, clip) => api.SetThumbnailClip(window, clip), _clip);

    /// <summary>Calls Windows when there is a window. The caller holds the gate.</summary>
    /// <typeparam name="T">The type of the setting.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="value">The setting.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    private bool Send<T>(Func<ITaskbarListApi, IntPtr, T, bool> call, T value) => _windowHandle != 0 && call(_api, (IntPtr)_windowHandle, value);

    /// <summary>Throws when the object has been disposed. The caller holds the gate.</summary>
    /// <exception cref="ObjectDisposedException">The object has been disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed() => Throw.IfDisposed(_isDisposed, this);
}
