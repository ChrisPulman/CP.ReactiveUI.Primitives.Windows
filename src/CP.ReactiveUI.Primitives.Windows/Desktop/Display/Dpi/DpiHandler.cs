// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
#endif
/// <summary>
/// Handles DPI changes. See
/// <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/dn469266.aspx">Writing DPI-Aware Desktop and Win32 Applications</a>.
/// </summary>
/// <remarks>
/// A handler follows one window. Get a connected handler from an <c>AttachDpiHandler</c> method for a Form, a ContextMenuStrip, or a
/// WPF Window. For a window procedure of your own, create the handler with a constructor and pass each message of the window to
/// <see cref="HandleWindowMessages(WindowMessageInfo)" />. The handler ends when it gets WM_DESTROY or when it is disposed. A handler that
/// ended ignores all messages.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("DPI = {CurrentDpi}")]
public sealed class DpiHandler : IDisposable
{
    /// <summary>The low-word mask used to extract the X-axis DPI from WM_DPICHANGED.</summary>
    private const int LowWordMask = 65_535;

    /// <summary>The logger for DPI handling.</summary>
    private static readonly HostLogger Log = new(typeof(DpiHandler));

    /// <summary>Gets whether Windows 10 DPI APIs are available.</summary>
    private static Func<bool> _isWindows10OrLater = static () => WindowsVersion.IsWindows10OrLater;

    /// <summary>Positions a window after a DPI change.</summary>
    private static SetWindowPositionOperation _setWindowPosition = User32Api.SetWindowPos;

    /// <summary>The DPI change signal.</summary>
    private readonly Signal<DpiChangeInfo> _onDpiChanged = new();

    /// <summary>The last DPI change, or null while no message has reported the DPI and after the handler ended.</summary>
    private DpiChangeInfo _lastDpiChange;

    /// <summary>The DPI of the newest WM_DPICHANGED message.</summary>
    private int _announcedDpi;

    /// <summary>Stores whether the handler is running via a listener workaround.</summary>
    private bool _needsListenerWorkaround;

    /// <summary>
    /// Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler" /> class.
    /// The handler is not connected to a window yet, so it reports no DPI. Use an <c>AttachDpiHandler</c> method instead for a Form, a
    /// ContextMenuStrip, or a WPF Window. For a window procedure of your own, pass each message of the window to
    /// <see cref="HandleWindowMessages(WindowMessageInfo)" />, and create the window with <see cref="CreatePerMonitorWindow" />.
    /// </summary>
    public DpiHandler()
        : this(needsListenerWorkaround: false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler" /> class.
    /// The handler is not connected to a window yet, so it reports no DPI. Use an <c>AttachDpiHandler</c> method instead for a Form, a
    /// ContextMenuStrip, or a WPF Window. For a window procedure of your own, pass each message of the window to
    /// <see cref="HandleWindowMessages(WindowMessageInfo)" />, and create the window with <see cref="CreatePerMonitorWindow" />.
    /// </summary>
    /// <param name="needsListenerWorkaround">
    /// A value indicating whether the handler also reads the DPI at the first WM_SETICON message. Use <see langword="true" /> when the
    /// messages reach the handler only after WM_CREATE. Otherwise such a handler reports the DPI at the first WM_PAINT message.
    /// </param>
    public DpiHandler(bool needsListenerWorkaround) => _needsListenerWorkaround = needsListenerWorkaround;

    /// <summary>Gets the current DPI for the UI element related to this handler, or zero while no message has reported it.</summary>
    public int CurrentDpi { get; private set; }

    /// <summary>Gets the DPI to scale with, which is the default screen DPI while the current DPI is not known.</summary>
    internal int EffectiveDpi => CurrentDpi > 0 ? CurrentDpi : DpiCalculator.DefaultScreenDpi;

    /// <summary>
    /// Gets or sets the message handler that must be disposed with this instance. When the handler has already ended, a new message handler
    /// is disposed at once.
    /// </summary>
    internal IDisposable MessageHandler
    {
        get;
        set
        {
            if (_onDpiChanged.IsDisposed)
            {
                value?.Dispose();
                return;
            }

            field = value;
        }
    }

    /// <summary>Enables non-client DPI scaling when the operating system supports it.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <returns><see langword="true" /> when non-client DPI scaling was enabled.</returns>
    public static bool TryEnableNonClientDpiScaling(IntPtr windowHandle)
    {
        if (!_isWindows10OrLater())
        {
            return false;
        }

        if (NativeDpiMethods.EnableNonClientDpiScaling(windowHandle).Succeeded())
        {
            return true;
        }

        var error = Win32.GetLastErrorCode();
        Log.NonClientScalingFailed(windowHandle, error);
        return false;
    }

    /// <summary>Observes DPI changes for the related UI element.</summary>
    /// <returns>
    /// An observable sequence of DPI changes. It starts with the last change when the DPI is already known, so observers also get the
    /// DPI of a window that was created before they subscribed. A subscription after the handler ended completes at once without a change.
    /// </returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<DpiChangeInfo> ObserveDpiChanges() => ReactiveSignal.Create<DpiChangeInfo>(observer =>
    {
        // The observer can change the DPI while it gets the last change, for example when it moves the window to another screen.
        DpiChangeInfo reportedChange = null;
        while (_lastDpiChange is { } lastChange && !ReferenceEquals(lastChange, reportedChange))
        {
            reportedChange = lastChange;
            observer.OnNext(lastChange);
        }

        // The observer can also end this handler while it gets the last change.
        if (_onDpiChanged.IsDisposed)
        {
            observer.OnCompleted();
            return EmptyDisposable.Instance;
        }

        return _onDpiChanged.Subscribe(observer);
    });

    /// <summary>
    /// Creates the window of this handler. The calling thread uses a per-monitor DPI-awareness context during this call only, so Windows
    /// sends WM_DPICHANGED to the window. The context of the thread has no effect on a window that already exists.
    /// </summary>
    /// <param name="createWindow">
    /// Creates the window. Its window procedure passes the messages to this handler. The handler is disposed when this fails, and the
    /// exception reaches the caller.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="createWindow" /> is <see langword="null" />.</exception>
    /// <exception cref="ObjectDisposedException">The handler was disposed, or its window was destroyed.</exception>
    /// <remarks>
    /// Windows Forms on .NET creates a handle in the context that the thread had when the object was constructed. So also construct your
    /// <see cref="System.Windows.Forms.NativeWindow" />, form, or control in <paramref name="createWindow" />, not only its handle.
    /// </remarks>
    public void CreatePerMonitorWindow(Action createWindow)
    {
        Throw.IfNull(createWindow);
        Throw.IfDisposed(_onDpiChanged.IsDisposed, this);
        try
        {
            using var scope = NativeDpiMethods.DefaultScopedThreadDpiAwarenessContext();
            createWindow();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>
    /// Handles the DPI messages of a window. This member is a <see cref="System.Windows.Interop.HwndSourceHook" />, so you can pass it to
    /// <see cref="System.Windows.Interop.HwndSource.AddHook" />. Assign it to
    /// <see cref="System.Windows.Interop.HwndSourceParameters.HwndSourceHook" /> to get the messages of the creation as well.
    /// </summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="msg">The Windows message.</param>
    /// <param name="wordParameter">The word parameter.</param>
    /// <param name="longParameter">The long parameter.</param>
    /// <param name="handled">
    /// Set to <see langword="true" /> for WM_DPICHANGED. It keeps its value for every other message and after the handler ended.
    /// </param>
    /// <returns>
    /// Zero, which is the result of the window procedure when <paramref name="handled" /> is <see langword="true" />. Otherwise pass the
    /// message to the default window procedure and return its result.
    /// </returns>
    /// <remarks>
    /// WPF does not get a message that a hook handled, so it does not scale the content of the HwndSource after WM_DPICHANGED. Scale it
    /// yourself with the change that <see cref="ObserveDpiChanges" /> reports. For a WPF Window, use <c>AttachDpiHandler</c>, which leaves the
    /// message to WPF.
    /// </remarks>
    public IntPtr HandleWindowMessages(IntPtr windowHandle, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled)
    {
        if (HandleWindowMessages(WindowMessageInfo.Create(windowHandle.ToInt64(), msg, wordParameter.ToInt64(), longParameter.ToInt64())))
        {
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Handles the DPI messages of a window. Call it from your window procedure for each message of the window, on the thread of the window
    /// and before you return, because WM_DPICHANGED points to a rectangle that Windows releases afterwards.
    /// </summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>
    /// <see langword="true" /> for WM_DPICHANGED: the window has its new position and size, and your window procedure must return zero.
    /// <see langword="false" /> for every other message, and always after the handler ended: pass the message to the default window procedure
    /// and return its result. This is important for WM_NCCREATE, because Windows does not create the window when the result is zero.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="windowMessageInfo" /> is <see langword="null" />.</exception>
    /// <remarks>
    /// WM_NCCREATE enables the scaling of the title bar and the borders. WM_CREATE and WM_DPICHANGED report the DPI. WM_DESTROY completes
    /// <see cref="ObserveDpiChanges" /> and disposes the handler. An exception that an observer throws reaches your window procedure.
    /// </remarks>
    public bool HandleWindowMessages(WindowMessageInfo windowMessageInfo)
    {
        Throw.IfNull(windowMessageInfo);
        if (_onDpiChanged.IsDisposed)
        {
            return false;
        }

        var result = ProcessWindowMessage(windowMessageInfo);
        return ApplyDpiChange(result.DpiChanged, result.CurrentDpi, result.Handled);
    }

    /// <summary>
    /// Handles the DPI messages of a context menu. Call it from your window procedure for each message of the menu window. WM_SHOWWINDOW reports
    /// the DPI. WM_DESTROY completes <see cref="ObserveDpiChanges" /> and disposes the handler.
    /// </summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>
    /// Always zero. This is not a result for Windows: pass every message to the default window procedure and return its result.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="windowMessageInfo" /> is <see langword="null" />.</exception>
    public IntPtr HandleContextMenuMessages(WindowMessageInfo windowMessageInfo)
    {
        Throw.IfNull(windowMessageInfo);
        if (!_onDpiChanged.IsDisposed)
        {
            var result = ProcessContextMenuMessage(windowMessageInfo);
            _ = ApplyDpiChange(result.DpiChanged, result.CurrentDpi, handled: false);
        }

        return IntPtr.Zero;
    }

    /// <summary>Scales the supplied number to the current DPI.</summary>
    /// <param name="someNumber">The number to scale.</param>
    /// <returns>The scaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public double ScaleWithCurrentDpi(double someNumber) => ScaleWithCurrentDpi(someNumber, null);

    /// <summary>Scales the supplied number to the current DPI.</summary>
    /// <param name="someNumber">The number to scale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The scaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public double ScaleWithCurrentDpi(double someNumber, Func<float, float> scaleModifier) => DpiCalculator.ScaleWithDpi(someNumber, EffectiveDpi, scaleModifier);

    /// <summary>Scales the supplied number to the current DPI.</summary>
    /// <param name="someNumber">The number to scale.</param>
    /// <returns>The scaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int ScaleWithCurrentDpi(int someNumber) => ScaleWithCurrentDpi(someNumber, null);

    /// <summary>Scales the supplied number to the current DPI.</summary>
    /// <param name="someNumber">The number to scale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The scaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int ScaleWithCurrentDpi(int someNumber, Func<float, float> scaleModifier) => DpiCalculator.ScaleWithDpi(someNumber, EffectiveDpi, scaleModifier);

    /// <summary>Scales the supplied size to the current DPI.</summary>
    /// <param name="size">The size to scale.</param>
    /// <returns>The scaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSize ScaleWithCurrentDpi(NativeSize size) => ScaleWithCurrentDpi(size, null);

    /// <summary>Scales the supplied size to the current DPI.</summary>
    /// <param name="size">The size to scale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The scaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSize ScaleWithCurrentDpi(NativeSize size, Func<float, float> scaleModifier) => DpiCalculator.ScaleWithDpi(size, EffectiveDpi, scaleModifier);

    /// <summary>Scales the supplied floating-point size to the current DPI.</summary>
    /// <param name="size">The size to scale.</param>
    /// <returns>The scaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSizeFloat ScaleWithCurrentDpi(NativeSizeFloat size) => ScaleWithCurrentDpi(size, null);

    /// <summary>Scales the supplied floating-point size to the current DPI.</summary>
    /// <param name="size">The size to scale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The scaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSizeFloat ScaleWithCurrentDpi(NativeSizeFloat size, Func<float, float> scaleModifier) => DpiCalculator.ScaleWithDpi(size, EffectiveDpi, scaleModifier);

    /// <summary>Scales the supplied point to the current DPI.</summary>
    /// <param name="point">The point to scale.</param>
    /// <returns>The scaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePoint ScaleWithCurrentDpi(NativePoint point) => ScaleWithCurrentDpi(point, null);

    /// <summary>Scales the supplied point to the current DPI.</summary>
    /// <param name="point">The point to scale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The scaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePoint ScaleWithCurrentDpi(NativePoint point, Func<float, float> scaleModifier) => DpiCalculator.ScaleWithDpi(point, EffectiveDpi, scaleModifier);

    /// <summary>Scales the supplied floating-point coordinates to the current DPI.</summary>
    /// <param name="point">The point to scale.</param>
    /// <returns>The scaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePointFloat ScaleWithCurrentDpi(NativePointFloat point) => ScaleWithCurrentDpi(point, null);

    /// <summary>Scales the supplied floating-point coordinates to the current DPI.</summary>
    /// <param name="point">The point to scale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The scaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePointFloat ScaleWithCurrentDpi(NativePointFloat point, Func<float, float> scaleModifier) => DpiCalculator.ScaleWithDpi(point, EffectiveDpi, scaleModifier);

    /// <summary>Unscales the supplied number from the current DPI.</summary>
    /// <param name="someNumber">The number to unscale.</param>
    /// <returns>The unscaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public double UnscaleWithCurrentDpi(double someNumber) => UnscaleWithCurrentDpi(someNumber, null);

    /// <summary>Unscales the supplied number from the current DPI.</summary>
    /// <param name="someNumber">The number to unscale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The unscaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public double UnscaleWithCurrentDpi(double someNumber, Func<float, float> scaleModifier) => DpiCalculator.UnscaleWithDpi(someNumber, EffectiveDpi, scaleModifier);

    /// <summary>Unscales the supplied number from the current DPI.</summary>
    /// <param name="someNumber">The number to unscale.</param>
    /// <returns>The unscaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int UnscaleWithCurrentDpi(int someNumber) => UnscaleWithCurrentDpi(someNumber, null);

    /// <summary>Unscales the supplied number from the current DPI.</summary>
    /// <param name="someNumber">The number to unscale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The unscaled number.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int UnscaleWithCurrentDpi(int someNumber, Func<float, float> scaleModifier) => DpiCalculator.UnscaleWithDpi(someNumber, EffectiveDpi, scaleModifier);

    /// <summary>Unscales the supplied size from the current DPI.</summary>
    /// <param name="size">The size to unscale.</param>
    /// <returns>The unscaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSize UnscaleWithCurrentDpi(NativeSize size) => UnscaleWithCurrentDpi(size, null);

    /// <summary>Unscales the supplied size from the current DPI.</summary>
    /// <param name="size">The size to unscale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The unscaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSize UnscaleWithCurrentDpi(NativeSize size, Func<float, float> scaleModifier) => DpiCalculator.UnscaleWithDpi(size, EffectiveDpi, scaleModifier);

    /// <summary>Unscales the supplied floating-point size from the current DPI.</summary>
    /// <param name="size">The size to unscale.</param>
    /// <returns>The unscaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSizeFloat UnscaleWithCurrentDpi(NativeSizeFloat size) => UnscaleWithCurrentDpi(size, null);

    /// <summary>Unscales the supplied floating-point size from the current DPI.</summary>
    /// <param name="size">The size to unscale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The unscaled size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativeSizeFloat UnscaleWithCurrentDpi(NativeSizeFloat size, Func<float, float> scaleModifier) => DpiCalculator.UnscaleWithDpi(size, EffectiveDpi, scaleModifier);

    /// <summary>Unscales the supplied point from the current DPI.</summary>
    /// <param name="point">The point to unscale.</param>
    /// <returns>The unscaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePoint UnscaleWithCurrentDpi(NativePoint point) => UnscaleWithCurrentDpi(point, null);

    /// <summary>Unscales the supplied point from the current DPI.</summary>
    /// <param name="point">The point to unscale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The unscaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePoint UnscaleWithCurrentDpi(NativePoint point, Func<float, float> scaleModifier) => DpiCalculator.UnscaleWithDpi(point, EffectiveDpi, scaleModifier);

    /// <summary>Unscales the supplied floating-point coordinates from the current DPI.</summary>
    /// <param name="point">The point to unscale.</param>
    /// <returns>The unscaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePointFloat UnscaleWithCurrentDpi(NativePointFloat point) => UnscaleWithCurrentDpi(point, null);

    /// <summary>Unscales the supplied floating-point coordinates from the current DPI.</summary>
    /// <param name="point">The point to unscale.</param>
    /// <param name="scaleModifier">A function that can modify the scale factor.</param>
    /// <returns>The unscaled point.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public NativePointFloat UnscaleWithCurrentDpi(NativePointFloat point, Func<float, float> scaleModifier) => DpiCalculator.UnscaleWithDpi(point, EffectiveDpi, scaleModifier);

    /// <inheritdoc />
    public void Dispose()
    {
        MessageHandler?.Dispose();
        MessageHandler = null;
        _lastDpiChange = null;
        _onDpiChanged.Dispose();
    }

    /// <summary>Exchanges the Windows 10 availability check for deterministic tests.</summary>
    /// <param name="isWindows10OrLater">The replacement availability check.</param>
    /// <returns>The previous availability check.</returns>
    internal static Func<bool> ExchangeWindows10Availability(Func<bool> isWindows10OrLater)
    {
        Throw.IfNull(isWindows10OrLater);
        var previousIsWindows10OrLater = _isWindows10OrLater;
        _isWindows10OrLater = isWindows10OrLater;
        return previousIsWindows10OrLater;
    }

    /// <summary>Exchanges the DPI window-position operation for deterministic tests.</summary>
    /// <param name="setWindowPosition">The replacement window-position operation.</param>
    /// <returns>The previous window-position operation.</returns>
    internal static SetWindowPositionOperation ExchangeWindowPositionOperation(
        SetWindowPositionOperation setWindowPosition)
    {
        Throw.IfNull(setWindowPosition);
        var previousSetWindowPosition = _setWindowPosition;
        _setWindowPosition = setWindowPosition;
        return previousSetWindowPosition;
    }

    /// <summary>Completes the DPI changes and disposes the handler.</summary>
    internal void Complete()
    {
        // An observer can subscribe again while it completes, and the handler has no DPI to report any more.
        _lastDpiChange = null;
        try
        {
            _onDpiChanged.OnCompleted();
        }
        finally
        {
            Dispose();
        }
    }

    /// <summary>Processes a non-client create message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private static DpiMessageResult ProcessNonClientCreate(WindowMessageInfo windowMessageInfo)
    {
        var windowHandle = (nint)windowMessageInfo.Handle;
        Log.DpiMessageHandled(windowMessageInfo.Message, windowHandle);
        _ = TryEnableNonClientDpiScaling(windowHandle);
        return default;
    }

    /// <summary>Processes a parent DPI notification message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <param name="position">The parent notification position.</param>
    /// <returns>The DPI change result.</returns>
    private static DpiMessageResult ProcessParentDpiMessage(WindowMessageInfo windowMessageInfo, string position)
    {
        Log.ParentDpiChanged((nint)windowMessageInfo.Handle, position);
        return default;
    }

    /// <summary>Reads the DPI of the window that received a create or show message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private static DpiMessageResult ReadWindowDpi(WindowMessageInfo windowMessageInfo)
    {
        var windowHandle = (nint)windowMessageInfo.Handle;
        Log.DpiMessageHandled(windowMessageInfo.Message, windowHandle);
        return new(DpiChanged: true, NativeDpiMethods.GetDpi(windowHandle), Handled: false);
    }

    /// <summary>Processes a window message into a DPI change result.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessWindowMessage(WindowMessageInfo windowMessageInfo) => windowMessageInfo.Message switch
    {
        WindowsMessages.WM_NCCREATE => ProcessNonClientCreate(windowMessageInfo),
        WindowsMessages.WM_CREATE => ReadWindowDpi(windowMessageInfo),
        WindowsMessages.WM_DPICHANGED => ProcessWindowDpiChanged(windowMessageInfo),
        WindowsMessages.WM_PAINT => ProcessWindowPaint(windowMessageInfo),
        WindowsMessages.WM_SETICON => ProcessWindowSetIcon(windowMessageInfo),
        WindowsMessages.WM_DPICHANGED_BEFOREPARENT => ProcessParentDpiMessage(windowMessageInfo, "before"),
        WindowsMessages.WM_DPICHANGED_AFTERPARENT => ProcessParentDpiMessage(windowMessageInfo, "after"),
        WindowsMessages.WM_DESTROY => ProcessWindowDestroy(windowMessageInfo),
        _ => default(DpiMessageResult),
    };

    /// <summary>Processes a context-menu message into a DPI change result.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessContextMenuMessage(WindowMessageInfo windowMessageInfo) => windowMessageInfo.Message switch
    {
        WindowsMessages.WM_SHOWWINDOW => ReadWindowDpi(windowMessageInfo),
        WindowsMessages.WM_DESTROY => ProcessContextMenuDestroy(),
        _ => default(DpiMessageResult),
    };

    /// <summary>Processes a DPI changed message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessWindowDpiChanged(WindowMessageInfo windowMessageInfo)
    {
        var windowHandle = (nint)windowMessageInfo.Handle;
        Log.DpiMessageHandled(windowMessageInfo.Message, windowHandle);
        var advisedRectangle = Marshal.PtrToStructure<NativeRect>((nint)windowMessageInfo.LongParam);
        checked
        {
            _announcedDpi = (int)unchecked((nint)windowMessageInfo.WordParam) & LowWordMask;
        }

        _ = _setWindowPosition(
            windowHandle,
            IntPtr.Zero,
            advisedRectangle.Left,
            advisedRectangle.Top,
            advisedRectangle.Width,
            advisedRectangle.Height,
            WindowPos.SWP_NOACTIVATE | WindowPos.SWP_NOOWNERZORDER | WindowPos.SWP_NOZORDER);

        // The new position can cause another WM_DPICHANGED during the call, and the window then has the DPI of that message.
        return new(DpiChanged: true, _announcedDpi, Handled: true);
    }

    /// <summary>Processes a paint message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessWindowPaint(WindowMessageInfo windowMessageInfo) =>
        CurrentDpi != 0
            ? default
            : new(DpiChanged: true, NativeDpiMethods.GetDpi((nint)windowMessageInfo.Handle), Handled: false);

    /// <summary>Processes a set-icon message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessWindowSetIcon(WindowMessageInfo windowMessageInfo)
    {
        if (!_needsListenerWorkaround)
        {
            return default;
        }

        _needsListenerWorkaround = false;
        return new(DpiChanged: true, NativeDpiMethods.GetDpi((nint)windowMessageInfo.Handle), Handled: false);
    }

    /// <summary>Processes a window destroy message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessWindowDestroy(WindowMessageInfo windowMessageInfo)
    {
        Log.DpiCompleted((nint)windowMessageInfo.Handle);
        Complete();
        return default;
    }

    /// <summary>Processes a context-menu destroy message.</summary>
    /// <returns>The DPI change result.</returns>
    private DpiMessageResult ProcessContextMenuDestroy()
    {
        Complete();
        return default;
    }

    /// <summary>Applies a DPI change to the current handler state.</summary>
    /// <param name="isDpiMessage">A value indicating whether the message carries DPI data.</param>
    /// <param name="currentDpi">The current DPI.</param>
    /// <param name="handled">A value indicating whether the original message was handled.</param>
    /// <returns><paramref name="handled" /> when the message carries DPI data; otherwise, <see langword="false" />.</returns>
    private bool ApplyDpiChange(bool isDpiMessage, int currentDpi, bool handled)
    {
        if (!isDpiMessage)
        {
            return false;
        }

        if (CurrentDpi == currentDpi)
        {
            Log.DpiUnchanged(currentDpi);
        }
        else if (!_onDpiChanged.IsDisposed)
        {
            // The new position of the window sends messages to it, and one of them can dispose this handler.
            PublishDpiChange(currentDpi);
        }

        return handled;
    }

    /// <summary>Publishes a changed DPI value.</summary>
    /// <param name="currentDpi">The current DPI.</param>
    private void PublishDpiChange(int currentDpi)
    {
        var beforeDpi = CurrentDpi;
        Log.DpiChanged(beforeDpi, currentDpi);
        CurrentDpi = currentDpi;
        _lastDpiChange = new(beforeDpi, currentDpi);
        try
        {
            _onDpiChanged.OnNext(_lastDpiChange);
        }
        catch (ObjectDisposedException) when (_onDpiChanged.IsDisposed)
        {
            // The signal throws after it notified its observers when one of them disposed this handler.
        }
    }

    /// <summary>The DPI message processing result.</summary>
    /// <param name="DpiChanged">A value indicating whether DPI data was found.</param>
    /// <param name="CurrentDpi">The current DPI value.</param>
    /// <param name="Handled">A value indicating whether the native message was handled.</param>
    private readonly record struct DpiMessageResult(bool DpiChanged, int CurrentDpi, bool Handled);
}
