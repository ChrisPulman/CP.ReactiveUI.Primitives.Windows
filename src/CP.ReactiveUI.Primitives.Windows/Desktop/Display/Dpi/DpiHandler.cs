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
/// A handler that changed the DPI-awareness context of its thread must be disposed on that thread and outside of a window procedure
/// that was called after its creation, because Windows gives the thread its earlier context back when a window procedure returns.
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

    /// <summary>The last DPI change, or null while no message has reported the DPI and after disposal.</summary>
    private DpiChangeInfo _lastDpiChange;

    /// <summary>Restores the thread DPI-awareness context, or null when there is nothing left to restore.</summary>
    private IDisposable _threadDpiAwarenessScope;

    /// <summary>Stores whether the handler is running via a listener workaround.</summary>
    private bool _needsListenerWorkaround;

    /// <summary>
    /// Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler" /> class.
    /// The handler is not connected to a window, so it reports no DPI. Use an <c>AttachDpiHandler</c> method to follow a window.
    /// The calling thread uses a per-monitor DPI-awareness context until the handler is disposed.
    /// </summary>
    public DpiHandler()
        : this(needsListenerWorkaround: false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler" /> class.
    /// The handler is not connected to a window, so it reports no DPI. Use an <c>AttachDpiHandler</c> method to follow a window.
    /// The calling thread uses a per-monitor DPI-awareness context until the handler is disposed.
    /// </summary>
    /// <param name="needsListenerWorkaround">A value indicating whether the listener workaround should be used.</param>
    public DpiHandler(bool needsListenerWorkaround)
        : this(needsListenerWorkaround, changesThreadContext: true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler" /> class.</summary>
    /// <param name="needsListenerWorkaround">A value indicating whether the listener workaround should be used.</param>
    /// <param name="changesThreadContext">
    /// A value indicating whether the calling thread uses a per-monitor DPI-awareness context until the first message arrives.
    /// </param>
    internal DpiHandler(bool needsListenerWorkaround, bool changesThreadContext)
    {
        _needsListenerWorkaround = needsListenerWorkaround;
        if (!changesThreadContext)
        {
            return;
        }

        _threadDpiAwarenessScope = NativeDpiMethods.DefaultScopedThreadDpiAwarenessContext();
    }

    /// <summary>Gets the current DPI for the UI element related to this handler, or zero while no message has reported it.</summary>
    public int CurrentDpi { get; private set; }

    /// <summary>Gets the DPI to scale with, which is the default screen DPI while the current DPI is not known.</summary>
    internal int EffectiveDpi => CurrentDpi > 0 ? CurrentDpi : DpiCalculator.DefaultScreenDpi;

    /// <summary>Gets or sets the message handler that must be disposed with this instance.</summary>
    internal IDisposable MessageHandler { get; set; }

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
    /// DPI of a window that was created before they subscribed.
    /// </returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<DpiChangeInfo> ObserveDpiChanges() => ReactiveSignal.Create<DpiChangeInfo>(observer =>
    {
        if (_lastDpiChange is not null)
        {
            observer.OnNext(_lastDpiChange);
        }

        return _onDpiChanged.Subscribe(observer);
    });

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
        RestoreThreadDpiAwareness();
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
        _onDpiChanged.OnCompleted();
        Dispose();
    }

    /// <summary>
    /// Creates the window of this handler. The calling thread uses a per-monitor DPI-awareness context during this call only, because a
    /// context that is restored by a window procedure changes back when the procedure returns.
    /// </summary>
    /// <param name="createWindow">Creates the window. The handler is disposed when this fails.</param>
    internal void CreatePerMonitorWindow(Action createWindow)
    {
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

    /// <summary>Handles WPF and WinForms window DPI messages.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="msg">The Windows message.</param>
    /// <param name="wordParameter">The word parameter.</param>
    /// <param name="longParameter">The long parameter.</param>
    /// <param name="handled">A value indicating whether the message was handled.</param>
    /// <returns>Zero.</returns>
    internal IntPtr HandleWindowMessages(IntPtr windowHandle, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled)
    {
        if (HandleWindowMessages(WindowMessageInfo.Create(windowHandle.ToInt64(), msg, wordParameter.ToInt64(), longParameter.ToInt64())))
        {
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>Handles DPI-aware window messages.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns><see langword="true" /> when the message was handled.</returns>
    internal bool HandleWindowMessages(WindowMessageInfo windowMessageInfo)
    {
        RestoreThreadDpiAwareness();
        var result = ProcessWindowMessage(windowMessageInfo);
        return ApplyDpiChange(result.DpiChanged, result.CurrentDpi, result.Handled);
    }

    /// <summary>Handles DPI-aware context-menu messages.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>Zero.</returns>
    internal IntPtr HandleContextMenuMessages(WindowMessageInfo windowMessageInfo)
    {
        RestoreThreadDpiAwareness();
        var result = ProcessContextMenuMessage(windowMessageInfo);
        _ = ApplyDpiChange(result.DpiChanged, result.CurrentDpi, handled: false);
        return IntPtr.Zero;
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

    /// <summary>Processes a DPI changed message.</summary>
    /// <param name="windowMessageInfo">The window message information.</param>
    /// <returns>The DPI change result.</returns>
    private static DpiMessageResult ProcessWindowDpiChanged(WindowMessageInfo windowMessageInfo)
    {
        var windowHandle = (nint)windowMessageInfo.Handle;
        Log.DpiMessageHandled(windowMessageInfo.Message, windowHandle);
        var advisedRectangle = Marshal.PtrToStructure<NativeRect>((nint)windowMessageInfo.LongParam);
        _ = _setWindowPosition(
            windowHandle,
            IntPtr.Zero,
            advisedRectangle.Left,
            advisedRectangle.Top,
            advisedRectangle.Width,
            advisedRectangle.Height,
            WindowPos.SWP_NOACTIVATE | WindowPos.SWP_NOOWNERZORDER | WindowPos.SWP_NOZORDER);
        checked
        {
            var currentDpi = (int)unchecked((nint)windowMessageInfo.WordParam) & LowWordMask;
            return new(DpiChanged: true, currentDpi, Handled: true);
        }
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

    /// <summary>Restores the DPI-awareness context that the thread had before this handler changed it.</summary>
    private void RestoreThreadDpiAwareness()
    {
        var threadDpiAwarenessScope = _threadDpiAwarenessScope;
        _threadDpiAwarenessScope = null;
        threadDpiAwarenessScope?.Dispose();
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

        if (CurrentDpi != currentDpi)
        {
            PublishDpiChange(currentDpi);
        }
        else
        {
            Log.DpiUnchanged(currentDpi);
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
        _onDpiChanged.OnNext(_lastDpiChange);
    }

    /// <summary>The DPI message processing result.</summary>
    /// <param name="DpiChanged">A value indicating whether DPI data was found.</param>
    /// <param name="CurrentDpi">The current DPI value.</param>
    /// <param name="Handled">A value indicating whether the native message was handled.</param>
    private readonly record struct DpiMessageResult(bool DpiChanged, int CurrentDpi, bool Handled);
}
