// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Wpf;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Uses the local Core, Windows, and Reactive assemblies to implement laboratory operations.</summary>
internal sealed class WindowsLabService : IWindowsLabService
{
    /// <summary>The interval at which mouse events are sampled, in milliseconds.</summary>
    private const int MouseSampleMilliseconds = 140;

    /// <summary>The largest number of top-level windows inspected.</summary>
    private const int MaximumWindowCount = 160;

    /// <summary>The divisor that centers a window in the free space.</summary>
    private const int CenteringDivisor = 2;

    /// <summary>The name of the application icon in the resources of the assembly.</summary>
    private const string IconResourceName = "icon.ico";

    /// <summary>The global hot key that brings the laboratory window to the front.</summary>
    private static readonly HotKey ShowHotKey = new(HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKeyCode.F6);

    /// <summary>The laboratory window.</summary>
    private readonly Window _owner;

    /// <summary>The remembered placement, if one was saved.</summary>
    private WindowPlacement? _savedPlacement;

    /// <summary>Initializes a new instance of the <see cref="WindowsLabService"/> class.</summary>
    /// <param name="owner">The laboratory window.</param>
    /// <exception cref="ArgumentNullException">The window is null.</exception>
    internal WindowsLabService(Window owner) => _owner = owner ?? throw new ArgumentNullException(nameof(owner));

    /// <inheritdoc />
    public string HotKeyName => ShowHotKey.ToDisplayText();

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<LabEvent> ObserveLocalWindowEvents() =>
        _owner.ObserveWindowMessages()
            .Where(static message =>
                message.Message == WindowsMessages.WM_ACTIVATE
                || message.Message == WindowsMessages.WM_MOVE
                || message.Message == WindowsMessages.WM_SIZE
                || message.Message == WindowsMessages.WM_WINDOWPOSCHANGED
                || message.Message == WindowsMessages.WM_DISPLAYCHANGE
                || message.Message == WindowsMessages.WM_DPICHANGED)
            .Select(static message => new LabEvent("Window message", $"{message.Message} · HWND 0x{message.Handle:X}"));

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<LabEvent> ObserveDpiChanges() => Observable.Create<LabEvent>(observer =>
    {
        var handler = _owner.AttachDpiHandler();
        var subscription = handler.ObserveDpiChanges().Subscribe(
            change => observer.OnNext(new("DPI", $"{change.PreviousDpi} → {change.NewDpi} dpi")),
            observer.OnError,
            observer.OnCompleted);
        return new CompositeDisposable(subscription, handler);
    });

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<LabEvent> ObserveDisplayChanges() =>
        DisplayTopology.ObserveChanges()
            .Skip(1)
            .Select(static displays => new LabEvent(
                "Display topology",
                $"{displays.Count} display(s) · virtual desktop {FormatRect(DisplayTopology.ScreenBounds)}"));

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<LabEvent> ObserveWindowEvents() =>
        WinEventHook.ObserveWindowLifecycleEvents()
            .Merge(WinEventHook.ObserveWindowTitleChanges())
            .Select(static info => new LabEvent("WinEvent", DescribeWinEvent(info)));

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<LabEvent> ObserveKeyboardEvents() =>
        KeyboardHook.KeyboardHookEvents
            .Where(static args => args.IsKeyDown)
            .Select(static args => new LabEvent("Keyboard", args.ToString()));

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<LabEvent> ObserveMouseEvents() =>
        MouseHook.MouseHookEvents
            .Sample(TimeSpan.FromMilliseconds(MouseSampleMilliseconds))
            .Select(static args => new LabEvent("Mouse", $"{args.WindowsMessage} at {args.Point.X}, {args.Point.Y}"));

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<ThemeSnapshot> ObserveTheme() => ThemeMonitor.ObserveChanges();

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<WindowRequest> ObserveNotificationIcon() => Observable.Create<WindowRequest>(static observer =>
    {
        NotificationMenuItem exit = new("E&xit");
        using var picture = LoadApplicationIcon();
        NotificationIcon icon = new(picture);
        icon.SetToolTip("Windows Interaction Laboratory");
        icon.SetMenu([new("&Open"), NotificationMenuItem.Separator, exit]);
        var requests = icon.ObserveEvents()
            .Where(static action => action.Kind is NotificationIconEventKind.Select or NotificationIconEventKind.KeySelect or NotificationIconEventKind.BalloonClicked)
            .Select(static _ => WindowRequest.Show)
            .Merge(icon.ObserveMenuSelections().Select(item => item == exit ? WindowRequest.Close : WindowRequest.Show))
            .Subscribe(observer);
        icon.Show();
        icon.ShowBalloon(new("Windows Interaction Laboratory", "The laboratory is running. Select this icon to bring its window to the front.") { Icon = NotificationBalloonIcon.Information });
        return new CompositeDisposable(requests, icon);
    });

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public IObservable<WindowRequest> ObserveHotKey() => HotKeys.Observe(ShowHotKey).Select(static _ => WindowRequest.Show);

    /// <inheritdoc />
    public IObservable<Unit> CreateWindowGuard(WindowGuardMode mode)
    {
        if (mode == WindowGuardMode.None)
        {
            return Observable.Never<Unit>();
        }

        var blockMode = mode == WindowGuardMode.Move
            ? WindowsMoveBlockMode.MoveOnly
            : WindowsMoveBlockMode.MoveAndResize;
        return new WindowsMove(static () => false, blockMode);
    }

    /// <inheritdoc />
    public EnvironmentSnapshot GetEnvironment()
    {
        var handle = GetOwnerHandle();
        var dpi = handle == IntPtr.Zero ? checked((int)NativeDpiMethods.GetDpiForSystem()) : NativeDpiMethods.GetDpi(handle);
        List<DisplaySnapshot> displays = new();
        foreach (var display in User32Api.EnumDisplays())
        {
            displays.Add(new(
                string.IsNullOrWhiteSpace(display.DeviceName) ? "Display" : display.DeviceName,
                $"{FormatRect(display.Bounds)} · work {FormatRect(display.WorkingArea)}",
                display.IsPrimary ? "PRIMARY" : "SECONDARY"));
        }

        var placement = handle == IntPtr.Zero
            ? default(WindowPlacement?)
            : InteropWindowFactory.CreateFor(handle).GetPlacement(forceUpdate: true);

        return new EnvironmentSnapshot
        {
            WindowSummary = handle == IntPtr.Zero
                ? "HWND is created when the window source initializes."
                : $"HWND 0x{handle.ToInt64():X} · {dpi} dpi · {FormatRect(placement.Value.NormalPosition)} · {placement.Value.ShowCmd}",
            DisplaySummary = $"{displays.Count} display(s) · virtual desktop {FormatRect(DisplayTopology.ScreenBounds)}",
            ForegroundSummary = DescribeWindow(GetForegroundWindow()),
            Displays = displays,
        };
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WindowSnapshot>> DiscoverWindowsAsync()
    {
        // WPF objects may only be read on the UI thread, so read them before moving to the background.
        var ownerHandle = GetOwnerHandle();
        var ownerTitle = _owner.Title;
        return Task.Run<IReadOnlyList<WindowSnapshot>>(() => DiscoverWindows(ownerHandle, ownerTitle));
    }

    /// <inheritdoc />
    public WindowSnapshot GetForegroundWindow()
    {
        var handle = User32Api.GetForegroundWindow();
        return handle == IntPtr.Zero ? null : CreateSnapshot(InteropWindowFactory.CreateFor(handle), GetOwnerHandle(), _owner.Title);
    }

    /// <inheritdoc />
    public CursorSnapshot CaptureCursor()
    {
        if (!CursorHelper.TryGetCurrentCursor(out var cursor))
        {
            return new CursorSnapshot { Description = "Windows did not expose a cursor image." };
        }

        using (cursor)
        {
            var layer = cursor.ColorLayer ?? cursor.MaskLayer;
            if (layer is null)
            {
                return new CursorSnapshot { Description = "The cursor has no drawable layer." };
            }

            var bitmapHandle = layer.GetHbitmap();
            try
            {
                var source = Imaging.CreateBitmapSourceFromHBitmap(
                    bitmapHandle,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                var description = $"Cursor {cursor.Size.Width}×{cursor.Size.Height} · hot spot {cursor.HotSpot.X}, {cursor.HotSpot.Y}";
                return new CursorSnapshot { Image = source, Description = description };
            }
            finally
            {
                _ = Gdi32Api.DeleteObject(bitmapHandle);
            }
        }
    }

    /// <inheritdoc />
    public void SavePlacement()
    {
        var handle = GetOwnerHandle();
        if (handle != IntPtr.Zero)
        {
            _savedPlacement = InteropWindowFactory.CreateFor(handle).GetPlacement(forceUpdate: true);
        }
    }

    /// <inheritdoc />
    public bool RestorePlacement()
    {
        var handle = GetOwnerHandle();
        if (handle == IntPtr.Zero || !_savedPlacement.HasValue)
        {
            return false;
        }

        _ = InteropWindowFactory.CreateFor(handle).SetPlacement(_savedPlacement.Value);
        return true;
    }

    /// <inheritdoc />
    public void CenterWindow()
    {
        var workArea = SystemParameters.WorkArea;
        _owner.Left = workArea.Left + Math.Max(0, (workArea.Width - _owner.ActualWidth) / CenteringDivisor);
        _owner.Top = workArea.Top + Math.Max(0, (workArea.Height - _owner.ActualHeight) / CenteringDivisor);
    }

    /// <inheritdoc />
    public void ShowLaboratory()
    {
        if (_owner.WindowState == WindowState.Minimized)
        {
            _ = _owner.AsInteropWindow().Restore();
        }

        _ = _owner.Activate();
    }

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void CloseLaboratory() => _owner.Close();

    /// <inheritdoc />
    public async Task BringToForegroundAsync(WindowSnapshot window)
    {
        if (window is null)
        {
            return;
        }

        await InteropWindowFactory.CreateFor(window.Handle).ToForegroundAsync();
    }

    /// <summary>Loads the application icon in the size of the notification area.</summary>
    /// <returns>The icon, which the caller disposes.</returns>
    private static SafeIconHandle LoadApplicationIcon()
    {
        using var stream = typeof(WindowsLabService).Assembly.GetManifestResourceStream(IconResourceName);
        using Icon icon = new(stream, IconHelper.GetSmallIconWidth(), IconHelper.GetSmallIconHeight());
        return NativeIconMethods.CopyIcon(icon.Handle);
    }

    /// <summary>Inspects the top-level windows.</summary>
    /// <param name="ownerHandle">The laboratory window handle.</param>
    /// <param name="ownerTitle">The laboratory window title.</param>
    /// <returns>The window snapshots.</returns>
    private static List<WindowSnapshot> DiscoverWindows(IntPtr ownerHandle, string ownerTitle)
    {
        List<WindowSnapshot> snapshots = new();
        var inspected = 0;
        foreach (var window in InteropWindowQueryExtensions.GetTopLevelWindows(ignoreKnownClasses: true))
        {
            if (inspected == MaximumWindowCount)
            {
                break;
            }

            inspected++;
            try
            {
                snapshots.Add(CreateSnapshot(window, ownerHandle, ownerTitle));
            }
            catch (Exception error) when (error is ExternalException or InvalidOperationException or ArgumentException)
            {
                // A foreign window can disappear between enumeration and inspection.
            }
        }

        return snapshots;
    }

    /// <summary>Copies the details of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="ownerHandle">The laboratory window handle.</param>
    /// <param name="ownerTitle">The laboratory window title, used in place of a native caption read.</param>
    /// <returns>The snapshot.</returns>
    private static WindowSnapshot CreateSnapshot(IInteropWindow window, IntPtr ownerHandle, string ownerTitle)
    {
        var caption = window.Handle == ownerHandle ? ownerTitle : window.GetCaption(forceUpdate: true);
        var info = window.GetInfo(forceUpdate: true);
        return new(
            window.Handle,
            string.IsNullOrWhiteSpace(caption) ? "(untitled)" : caption,
            window.GetClassname(forceUpdate: true),
            window.GetProcessId(forceUpdate: true),
            FormatRect(info.Bounds));
    }

    /// <summary>Describes a window in one line.</summary>
    /// <param name="window">The window, or null.</param>
    /// <returns>The description.</returns>
    private static string DescribeWindow(WindowSnapshot window) => window is null
        ? "No foreground window was reported."
        : $"{window.Caption} · PID {window.ProcessId} · {window.HandleText}";

    /// <summary>Describes a window event.</summary>
    /// <param name="info">The event.</param>
    /// <returns>The description.</returns>
    private static string DescribeWinEvent(WinEventInfo info)
    {
        var handle = info.Window?.Handle ?? IntPtr.Zero;
        string caption;
        try
        {
            caption = handle == IntPtr.Zero ? "(no window)" : info.Window.GetCaption(forceUpdate: true);
        }
        catch (Exception)
        {
            caption = "(window closed)";
        }

        return $"{info.WinEvent} · 0x{handle.ToInt64():X} · {caption}";
    }

    /// <summary>Formats a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The size and position.</returns>
    private static string FormatRect(NativeRect rect) => $"{rect.Width}×{rect.Height} @ {rect.Left},{rect.Top}";

    /// <summary>Gets the native handle of the laboratory window.</summary>
    /// <returns>The handle, or zero before it exists.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private IntPtr GetOwnerHandle() => new WindowInteropHelper(_owner).Handle;
}
