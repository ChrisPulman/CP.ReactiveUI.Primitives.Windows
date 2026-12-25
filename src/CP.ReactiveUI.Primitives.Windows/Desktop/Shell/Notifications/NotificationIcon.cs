// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Shows an icon in the notification area of the taskbar and publishes what the user does with it.</summary>
/// <remarks>
/// It needs no window, no STA thread and no message loop, and every member can be called on every thread. The streams of the user's actions
/// send their values on the thread of <see cref="SharedMessageWindow"/>, which all icons of the process use. Dispose the icon before the
/// process ends. Otherwise the taskbar shows its picture until the pointer moves over it. A Windows service has no taskbar, so its icons
/// are never shown.
/// </remarks>
[DebuggerDisplay("Id: {_id}, Shown: {IsShown}")]
public sealed class NotificationIcon : IDisposable
{
    /// <summary>The number of characters of a tooltip that Windows can show. A longer tooltip is cut.</summary>
    public static readonly int MaximumToolTipLength = 127;

    /// <summary>The name of the message that the icons with a number share. The icons with a GUID add the GUID.</summary>
    private const string CallbackMessageName = "CP.ReactiveUI.Primitives.Windows.NotificationIcon";

    /// <summary>The number of bits before the high word of a message parameter.</summary>
    private const int HighWordShift = 16;

    /// <summary>The actions of the user by the low word of the message.</summary>
    private static readonly Dictionary<WindowsMessages, NotificationIconEventKind> Kinds = new()
    {
        [WindowsMessages.NIN_SELECT] = NotificationIconEventKind.Select,
        [WindowsMessages.NIN_KEYSELECT] = NotificationIconEventKind.KeySelect,
        [WindowsMessages.WM_LBUTTONDBLCLK] = NotificationIconEventKind.DoubleClick,
        [WindowsMessages.WM_MBUTTONUP] = NotificationIconEventKind.MiddleClick,
        [WindowsMessages.WM_CONTEXTMENU] = NotificationIconEventKind.ContextMenu,
        [WindowsMessages.NIN_POPUPOPEN] = NotificationIconEventKind.PopupOpen,
        [WindowsMessages.NIN_POPUPCLOSE] = NotificationIconEventKind.PopupClose,
        [WindowsMessages.NIN_BALLOONSHOW] = NotificationIconEventKind.BalloonShown,
        [WindowsMessages.NIN_BALLOONHIDE] = NotificationIconEventKind.BalloonHidden,
        [WindowsMessages.NIN_BALLOONTIMEOUT] = NotificationIconEventKind.BalloonTimedOut,
        [WindowsMessages.NIN_BALLOONUSERCLICK] = NotificationIconEventKind.BalloonClicked,
    };

    /// <summary>The number of the last icon.</summary>
    private static int _lastId;

    /// <summary>
    /// Synchronizes the state and the calls to the taskbar. The shared window calls <see cref="UpdateWindow"/> under its own locks, so
    /// nothing subscribes, unsubscribes or calls an observer under this lock. The thread of the window does not call the taskbar itself:
    /// a busy taskbar would stop all streams of the window, and a thread with a window can receive messages while it waits for an answer.
    /// </summary>
    private readonly Lock _gate = new();

    /// <summary>The stream of the actions of the user.</summary>
    private readonly NotificationIconStream<NotificationIconEvent> _events = new();

    /// <summary>The stream of the chosen menu items.</summary>
    private readonly NotificationIconStream<NotificationMenuItem> _menuSelections = new();

    /// <summary>Reports that <see cref="IsShown"/> can have a new value.</summary>
    private readonly NotificationIconStream<RxVoid> _shownChanges = new();

    /// <summary>The native operations.</summary>
    private readonly NotificationIconOperations _operations;

    /// <summary>The GUID that identifies the icon, or <see cref="Guid.Empty"/>.</summary>
    private readonly Guid _identity;

    /// <summary>The number of the icon, which has 16 bits because the messages have no room for more.</summary>
    private readonly uint _id;

    /// <summary>The message that Explorer sends when it created the taskbar.</summary>
    private readonly uint _taskbarCreatedMessage = TaskbarCreatedMessage.GetIdentifier();

    /// <summary>The message that Explorer sends for an action of the user.</summary>
    private readonly uint _callbackMessage;

    /// <summary>The copy of the icon.</summary>
    private SafeIconHandle _icon;

    /// <summary>The copy of the custom icon of the last balloon.</summary>
    private SafeIconHandle _balloonIcon = new();

    /// <summary>The balloon that waits until the taskbar has the icon, or null.</summary>
    private NotificationBalloon? _balloon;

    /// <summary>The tooltip.</summary>
    private string _toolTip = string.Empty;

    /// <summary>The items of the menu, which are none without a menu.</summary>
    private NotificationMenuItem[] _menu = [];

    /// <summary>The connection to the shared window while the icon should be shown, or null.</summary>
    private Connection? _connection;

    /// <summary>The handle of the shared window, or zero while it does not exist.</summary>
    private IntPtr _window;

    /// <summary>Whether the taskbar has the icon.</summary>
    private bool _isShown;

    /// <summary>Whether the menu is open.</summary>
    private bool _isMenuOpen;

    /// <summary>Whether the icon was disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="NotificationIcon"/> class that Windows identifies by its window and a number.</summary>
    /// <param name="icon">The icon to show. The instance keeps a copy, so the caller can close it.</param>
    /// <exception cref="ArgumentNullException">The icon is null.</exception>
    /// <exception cref="ArgumentException">Windows cannot copy the icon.</exception>
    public NotificationIcon(SafeIconHandle icon)
        : this(icon, Guid.Empty, GetNextId(), NotificationIconOperations.Native)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationIcon"/> class that Windows identifies by a GUID. Windows then keeps the
    /// choice of the user whether the icon is always visible.
    /// </summary>
    /// <param name="icon">The icon to show. The instance keeps a copy, so the caller can close it.</param>
    /// <param name="identity">
    /// The GUID of this icon. Windows ties it to the path of the executable and refuses the icon after the file was moved, unless both
    /// files have an Authenticode signature of the same company. Use the GUID for one icon at a time, also across processes. A second icon
    /// with the same GUID can remove the first one.
    /// </param>
    /// <exception cref="ArgumentNullException">The icon is null.</exception>
    /// <exception cref="ArgumentException">Windows cannot copy the icon, or the GUID is empty.</exception>
    public NotificationIcon(SafeIconHandle icon, Guid identity)
        : this(icon, RequireIdentity(identity), GetNextId(), NotificationIconOperations.Native)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NotificationIcon"/> class with the native operations.</summary>
    /// <param name="icon">The icon to copy.</param>
    /// <param name="identity">The GUID that identifies the icon, or <see cref="Guid.Empty"/>.</param>
    /// <param name="id">The number of the icon, which has 16 bits.</param>
    /// <param name="operations">The native operations.</param>
    internal NotificationIcon(SafeIconHandle icon, Guid identity, uint id, NotificationIconOperations operations)
    {
        _icon = Copy(icon, nameof(icon));
        _identity = identity;
        _id = id;
        _operations = operations;
        _callbackMessage = WindowsMessage.RegisterWindowsMessage(identity == Guid.Empty ? CallbackMessageName : $"{CallbackMessageName}.{identity}");
    }

    /// <summary>
    /// Gets a value indicating whether the taskbar has the icon now. It is usually still <see langword="false"/> when <see cref="Show"/>
    /// returns, and it is also <see langword="true"/> while the taskbar hides the icon in its overflow area.
    /// </summary>
    public bool IsShown => Volatile.Read(ref _isShown);

    /// <summary>Asks the taskbar to show the icon, now and whenever the taskbar starts again. It does nothing when the icon is already requested.</summary>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void Show()
    {
        Connection connection;
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            if (_connection is not null)
            {
                return;
            }

            connection = new(this);
            _connection = connection;
        }

        connection.Open();
    }

    /// <summary>Removes the icon and its balloon from the taskbar until the next call of <see cref="Show"/>.</summary>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void Hide()
    {
        Throw.IfDisposed(Volatile.Read(ref _isDisposed), this);
        Remove();
    }

    /// <summary>Changes the icon.</summary>
    /// <param name="icon">The icon to show. The instance keeps a copy, so the caller can close it.</param>
    /// <exception cref="ArgumentNullException">The icon is null.</exception>
    /// <exception cref="ArgumentException">Windows cannot copy the icon.</exception>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void SetIcon(SafeIconHandle icon)
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            var previous = _icon;
            _icon = Copy(icon, nameof(icon));
            UpdateShownIcon(false);
            previous.Dispose();
        }
    }

    /// <summary>Changes the text that Windows shows when the pointer rests on the icon. A text that is too long is cut.</summary>
    /// <param name="toolTip">
    /// The text, or an empty string when the application shows its own window for <see cref="NotificationIconEventKind.PopupOpen"/>.
    /// The first tooltip is empty.
    /// </param>
    /// <exception cref="ArgumentNullException">The text is null.</exception>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void SetToolTip(string toolTip)
    {
        Throw.IfNull(toolTip, nameof(toolTip));
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            _toolTip = toolTip;
            UpdateShownIcon(false);
        }
    }

    /// <summary>
    /// Sets a simple menu that opens at the icon when the user asks for the context menu. The menu runs on the thread of the shared window
    /// with its own message loop, so it needs no window and no message loop of the application. While it is open, the shared window still
    /// receives messages, and only the observers that are called after this icon wait for the message that opened the menu. The menu closes
    /// when the icon is hidden or disposed. An application with Windows Forms or WPF can show its own menu for
    /// <see cref="ObserveContextMenuRequests"/> on its own thread instead, and then does not call this method.
    /// </summary>
    /// <param name="items">
    /// The items from top to bottom, or an empty list for no menu. The list is copied. The properties of the items are read when the menu
    /// opens, so a later change of an item is visible the next time.
    /// </param>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    /// <exception cref="ArgumentException">An item is null.</exception>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void SetMenu(IReadOnlyList<NotificationMenuItem> items)
    {
        Throw.IfNull(items, nameof(items));
        NotificationMenuItem[] menu = [.. items];
        if (Array.IndexOf(menu, null) >= 0)
        {
            throw new ArgumentException("An item of the menu is null.", nameof(items));
        }

        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            _menu = menu;
        }
    }

    /// <summary>
    /// Shows a balloon, which Windows 10 and later show as a banner. While the taskbar does not have the icon, the last balloon waits for it.
    /// A real-time balloon does not wait and is dropped.
    /// </summary>
    /// <param name="balloon">The balloon to show.</param>
    /// <exception cref="ArgumentNullException">The balloon is null.</exception>
    /// <exception cref="ArgumentException">Windows cannot copy the custom icon.</exception>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void ShowBalloon(NotificationBalloon balloon)
    {
        Throw.IfNull(balloon, nameof(balloon));
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            if (!_isShown && balloon.IsRealTime)
            {
                return;
            }

            var previous = _balloonIcon;
            _balloonIcon = balloon is { Icon: NotificationBalloonIcon.Custom, CustomIcon: { } customIcon } ? Copy(customIcon, nameof(balloon)) : new();
            _balloon = balloon;
            UpdateShownIcon(true);
            previous.Dispose();
        }
    }

    /// <summary>Removes the balloon of the icon, also one that waits for the icon.</summary>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public void HideBalloon()
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            _balloon = null;
            UpdateShownIcon(true);
        }
    }

    /// <summary>Gets the position of the icon on the screen, for example to open a window next to it.</summary>
    /// <param name="bounds">The bounds in screen coordinates, or an empty rectangle.</param>
    /// <returns><see langword="true"/> when Windows knows the position.</returns>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public bool TryGetBounds(out NativeRect bounds)
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            (var status, bounds) = _operations.GetBounds(new() { WindowHandle = _window, Id = _id, Identity = _identity });
            if (status >= 0)
            {
                return true;
            }

            bounds = NativeRect.Empty;
            return false;
        }
    }

    /// <summary>
    /// Returns the keyboard focus to the taskbar. Call it after the user cancelled a window or a menu that the icon opened, so that keyboard
    /// users can continue there.
    /// </summary>
    /// <returns><see langword="true"/> when the taskbar accepted the focus.</returns>
    /// <exception cref="ObjectDisposedException">The icon was disposed.</exception>
    public bool ReturnFocus()
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            return Notify(NotificationIconNative.SetFocus, false);
        }
    }

    /// <summary>
    /// Observes <see cref="IsShown"/>. Later values arrive on a thread pool thread, on the thread that hides the icon, or on the thread of the
    /// shared window when that window ends.
    /// </summary>
    /// <returns>The current value and each change. The stream completes when the icon is disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<bool> ObserveShown() => StateSignal.Create(_shownChanges, () => IsShown, EqualityComparer<bool>.Default);

    /// <summary>Observes everything that the user does with the icon and its balloons. Subscribing does not show the icon.</summary>
    /// <returns>
    /// The actions from now on, on the thread of the shared window. The stream completes when the icon is disposed, and it ends with a
    /// <see cref="Win32Exception"/> when Windows cannot create the shared window. <see cref="Show"/> then tries it again.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<NotificationIconEvent> ObserveEvents() => _events;

    /// <summary>
    /// Observes the selections of the icon by mouse or keyboard, which open the main user interface of the application. A double-click also
    /// selects the icon, so use either this stream or <see cref="NotificationIconEventKind.DoubleClick"/>.
    /// </summary>
    /// <returns>The selections from now on. The stream ends like <see cref="ObserveEvents"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<NotificationIconEvent> ObserveSelections() =>
        _events.Where(static action => action.Kind is NotificationIconEventKind.Select or NotificationIconEventKind.KeySelect);

    /// <summary>
    /// Observes the requests for a context menu by mouse or keyboard. An application with its own menu shows it at the position of the event.
    /// The menu of <see cref="SetMenu"/> opens after the observers returned, so they can still change its items.
    /// </summary>
    /// <returns>The requests from now on. The stream ends like <see cref="ObserveEvents"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<NotificationIconEvent> ObserveContextMenuRequests() =>
        _events.Where(static action => action.Kind is NotificationIconEventKind.ContextMenu);

    /// <summary>Observes the items that the user chooses in the menu of <see cref="SetMenu"/>.</summary>
    /// <returns>The chosen items from now on, on the thread of the shared window. The stream ends like <see cref="ObserveEvents"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<NotificationMenuItem> ObserveMenuSelections() => _menuSelections;

    /// <summary>Removes the icon from the taskbar and completes the streams. Further calls do nothing.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
        }

        Remove();
        _icon.Dispose();
        _balloonIcon.Dispose();
        _events.Close();
        _menuSelections.Close();
        _shownChanges.Close();
    }

    /// <summary>Gets the number for the next icon, from 1 to 65535. It starts again at 1 after that.</summary>
    /// <returns>The number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint GetNextId() => (unchecked((uint)Interlocked.Increment(ref _lastId)) % ushort.MaxValue) + 1;

    /// <summary>Checks the GUID of an icon.</summary>
    /// <param name="identity">The GUID.</param>
    /// <returns>The same GUID.</returns>
    /// <exception cref="ArgumentException">The GUID is empty.</exception>
    private static Guid RequireIdentity(Guid identity) =>
        identity != Guid.Empty ? identity : throw new ArgumentException("The GUID of a notification icon must not be empty.", nameof(identity));

    /// <summary>Copies an icon.</summary>
    /// <param name="icon">The icon.</param>
    /// <param name="parameterName">The name of the parameter that contains the icon.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentException">Windows cannot copy the icon.</exception>
    private static SafeIconHandle Copy(SafeIconHandle icon, string parameterName)
    {
        Throw.IfNull(icon, parameterName);
        var copy = NativeIconMethods.CopyIcon(icon);
        return copy.IsInvalid ? throw new ArgumentException("Windows cannot copy the icon.", parameterName) : copy;
    }

    /// <summary>Removes the icon, first from the taskbar while its window exists, and then releases the window.</summary>
    private void Remove()
    {
        Connection? connection;
        lock (_gate)
        {
            _balloon = null;
            connection = _connection;
            if (connection is null)
            {
                return;
            }

            if (_window != IntPtr.Zero)
            {
                _ = Notify(NotificationIconNative.Delete, false);
                CloseMenu();
            }

            Disconnect();
        }

        connection.Dispose();
        _shownChanges.Publish(RxVoid.Default);
    }

    /// <summary>Closes the menu of a removed icon. Only the thread of the menu can do that, and its window does it for this message.</summary>
    private void CloseMenu()
    {
        if (_isMenuOpen)
        {
            _operations.PostMessage(_window, (uint)WindowsMessages.WM_CANCELMODE);
        }
    }

    /// <summary>Forgets the connection. The caller holds the lock and disposes the connection after it released the lock.</summary>
    private void Disconnect()
    {
        _connection = null;
        _window = IntPtr.Zero;
        Volatile.Write(ref _isShown, false);
    }

    /// <summary>Releases the shared window after it reported its end, and passes an error to the observers.</summary>
    /// <param name="connection">The connection that ended.</param>
    /// <param name="error">The error, or null when the window was closed.</param>
    private void EndConnection(Connection connection, Exception? error)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_connection, connection))
            {
                return;
            }

            Disconnect();
        }

        connection.Dispose();
        _shownChanges.Publish(RxVoid.Default);
        if (error is null)
        {
            return;
        }

        _events.Fail(error);
        _menuSelections.Fail(error);
    }

    /// <summary>
    /// Stores the handle of the shared window, and adds the icon on another thread. The caller holds locks of the shared window, so this
    /// neither calls an observer nor waits for the taskbar.
    /// </summary>
    /// <param name="connection">The connection that reports the handle.</param>
    /// <param name="window">The handle, or zero when there is no window.</param>
    private void UpdateWindow(Connection connection, IntPtr window)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_connection, connection))
            {
                return;
            }

            _window = window;
            Volatile.Write(ref _isShown, false);
            if (window == IntPtr.Zero)
            {
                return;
            }

            _ = _operations.AllowMessage(window, _taskbarCreatedMessage);
            _ = _operations.AllowMessage(window, _callbackMessage);
        }

        _operations.Queue(() => Add(connection));
    }

    /// <summary>Handles a message of the shared window on its thread.</summary>
    /// <param name="connection">The connection that received the message.</param>
    /// <param name="message">The message.</param>
    private void Receive(Connection connection, WindowMessage message)
    {
        var number = (uint)message.Msg;
        if (number == _taskbarCreatedMessage)
        {
            _operations.Queue(() => Add(connection));
        }
        else if (number == _callbackMessage && IsOwnMessage(message.LParam) && Kinds.TryGetValue((WindowsMessages)unchecked((ushort)message.LParam), out var kind))
        {
            Report(new(kind, new(unchecked((short)message.WParam), unchecked((short)(message.WParam >> HighWordShift)))));
        }
    }

    /// <summary>Reports an action of the user, and then opens the menu when the user asked for it.</summary>
    /// <param name="action">The action.</param>
    private void Report(NotificationIconEvent action)
    {
        _events.Publish(action);
        if (action.Kind is NotificationIconEventKind.ContextMenu)
        {
            OpenMenu(action.Position);
        }
    }

    /// <summary>
    /// Shows the menu and reports the choice. The menu has its own message loop on this thread, so the other messages of the window are
    /// still delivered while it is open. An observer of the raw messages that subscribed after this icon gets the message that opened the
    /// menu when the menu is closed.
    /// </summary>
    /// <param name="position">The position on the screen.</param>
    private void OpenMenu(NativePoint position)
    {
        NotificationMenuItem[] items;
        IntPtr window;
        lock (_gate)
        {
            items = _menu;
            window = _window;
            if (items.Length == 0 || window == IntPtr.Zero || _isMenuOpen)
            {
                return;
            }

            _isMenuOpen = true;
        }

        var alignment = NotificationMenuConverter.GetAlignment(User32Api.GetSystemMetrics(SystemMetric.SM_MENUDROPALIGNMENT));
        var choice = _operations.ShowMenu(window, NotificationMenuConverter.ToLines(items), alignment, position);
        lock (_gate)
        {
            _isMenuOpen = false;
        }

        if (choice > 0)
        {
            _menuSelections.Publish(items[choice - 1]);
        }
        else if (_operations.IsEscapePressed())
        {
            // After a click outside the menu, the focus belongs to the window that the user clicked.
            _operations.Queue(ReturnFocusAfterMenu);
        }
    }

    /// <summary>Returns the focus to the taskbar, unless the icon was hidden meanwhile.</summary>
    private void ReturnFocusAfterMenu()
    {
        lock (_gate)
        {
            _ = _window != IntPtr.Zero && Notify(NotificationIconNative.SetFocus, false);
        }
    }

    /// <summary>Decides whether the callback message is for this icon. The one of an icon with a GUID belongs to that icon only.</summary>
    /// <param name="longParam">The long parameter, which has the number of the icon in its high word.</param>
    /// <returns><see langword="true"/> when the message is for this icon.</returns>
    private bool IsOwnMessage(long longParam) => _identity != Guid.Empty || unchecked((ushort)(longParam >> HighWordShift)) == _id;

    /// <summary>
    /// Adds the icon to a new window or a new taskbar. Windows also sends the message for a new taskbar when the DPI of the primary display
    /// changed. The taskbar then still has the icon, so it is removed first.
    /// </summary>
    /// <param name="connection">The connection that received the message.</param>
    private void Add(Connection connection)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_connection, connection) || _window == IntPtr.Zero)
            {
                return;
            }

            _ = Notify(NotificationIconNative.Delete, false);

            // A busy taskbar can add the icon although the call failed. Only an icon that exists can be changed.
            Volatile.Write(ref _isShown, Notify(NotificationIconNative.Add, false) || Notify(NotificationIconNative.Modify, false));
            if (_isShown)
            {
                _ = Notify(NotificationIconNative.SetVersion, false);
            }

            if (_balloon is not null)
            {
                UpdateShownIcon(true);
            }
        }

        _shownChanges.Publish(RxVoid.Default);
    }

    /// <summary>Sends the current state to the taskbar when it has the icon. The caller holds the lock.</summary>
    /// <param name="changesBalloon">Whether to show the waiting balloon, or to remove the balloon when there is none.</param>
    private void UpdateShownIcon(bool changesBalloon)
    {
        if (!_isShown)
        {
            return;
        }

        _ = Notify(NotificationIconNative.Modify, changesBalloon);
        _balloon = null;
    }

    /// <summary>Sends a request with the complete state. The caller holds the lock.</summary>
    /// <param name="operation">The NIM operation.</param>
    /// <param name="changesBalloon">Whether the request shows the waiting balloon, or removes the balloon when there is none.</param>
    /// <returns><see langword="true"/> when the taskbar accepted the request.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool Notify(uint operation, bool changesBalloon) =>
        _icon.UseNativeHandle(icon => _balloonIcon.UseNativeHandle(balloonIcon => _operations.Notify(
            operation,
            new()
            {
                WindowHandle = _window,
                Id = _id,
                Identity = _identity,
                CallbackMessage = _callbackMessage,
                IconHandle = icon,
                ToolTip = _toolTip,
                ChangesBalloon = changesBalloon,
                Balloon = changesBalloon ? _balloon : null,
                BalloonIconHandle = balloonIcon,
            })));

    /// <summary>Receives the messages and the handle of the shared window while the icon should be shown.</summary>
    /// <param name="owner">The icon.</param>
    private sealed class Connection(NotificationIcon owner) : IObserver<WindowMessage>, IDisposable
    {
        /// <summary>The subscription to the messages, which keeps the window open.</summary>
        private readonly AssignmentSlot _messages = new();

        /// <summary>The subscription to the handle.</summary>
        private readonly AssignmentSlot _handles = new();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(WindowMessage value) => owner.Receive(this, value);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => owner.EndConnection(this, error);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => owner.EndConnection(this, null);

        /// <inheritdoc />
        public void Dispose()
        {
            _handles.Dispose();
            _messages.Dispose();
        }

        /// <summary>
        /// Opens the window. The messages come first, so that no message of the icon is lost that <see cref="UpdateWindow"/> adds.
        /// The caller does not hold the lock of the icon.
        /// </summary>
        internal void Open()
        {
            try
            {
                _messages.Create(SharedMessageWindow.ObserveWindowMessages().Subscribe(this));
                _handles.Create(SharedMessageWindow.ObserveHandleChanges().Subscribe(handle => owner.UpdateWindow(this, (IntPtr)handle)));
            }
            catch
            {
                OnCompleted();
                throw;
            }
        }
    }
}
