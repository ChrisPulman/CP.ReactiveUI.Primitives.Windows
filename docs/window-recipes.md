<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Window management and display recipes

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Desktop Windows](#desktop-windows)
- [Store App Visibility](#store-app-visibility)
- [Display And DPI](#display-and-dpi)
- [Appearance And Accessibility](#appearance-and-accessibility)
- [Desktop Composition](#desktop-composition)
- [Shell Dialog, Window, And UI Framework Extensions](#shell-dialog-window-and-ui-framework-extensions)

## Desktop Windows

Find, read, change, and observe the windows of any application. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Windows`

An `IInteropWindow` holds a window handle and the values that you read from the window. It does not own the window, so there is nothing to dispose.

| API | Purpose |
| --- | --- |
| `InteropWindowFactory.CreateFor(...)` | Wrap a native `HWND` as an `InteropWindow`. |
| `InteropWindowQueryExtensions.GetForegroundWindow()`, `GetDesktopWindow()` | Get the active window or the desktop window. |
| `InteropWindowQueryExtensions.GetTopLevelWindows()` | Visible windows with a caption, without tool windows, minimized windows, and known system windows. |
| `InteropWindowQueryExtensions.GetTopWindows()`, `GetWindowsForProcess(processId)` | All top windows in their display order, or the windows of one process. `GetWindowsForProcess` throws an `ArgumentException` when the process does not exist. |
| `Fill()`, `GetCaption()`, `GetText()`, `GetClassname()`, `GetInfo()`, `GetPlacement()`, `GetProcessId()`, `GetParentWindow()`, `GetChildren()` | Read a window. Each value is cached in the window object. Pass `forceUpdate: true` to read it again. `GetText()` returns `null` when the window has no text or does not answer within one second. |
| `GetRegion()` | Get the region of a window with a special shape, or null. Dispose the region. |
| `Exists()`, `IsVisible()`, `IsMinimized()`, `IsMaximized()`, `IsTopLevel()` | Test a window. `IsVisible()` is false for a cloaked window. |
| `MoveTo(...)`, `Maximize()`, `Minimize()`, `Restore()`, `SetPlacement(...)`, `SetStyle(...)`, `SetExtendedStyle(...)` | Change a window. Each method returns the window, so calls can be chained. |
| `ToForegroundAsync()` | Restore the window if it is minimized and ask Windows to activate it. |
| `RestorePlacement(placement)`, `ObservePlacementChanges()` | Restore a saved placement where the user can reach the window, also after a display was removed. Observe the placement to save it. |
| `IsTopmost()`, `SetTopmost(isTopmost)` | Ask or change whether the window stays above all normal windows. The result is `false` when Windows ignored the change, for example for a window that was never shown. |
| `PrintWindow()`, `PrintWindow(flags)` | Copy the window, with its borders, to a new `Bitmap`, or return null. Dispose the bitmap. The flag `PW_RENDERFULLCONTENT` includes the content that the graphics card draws. |
| `IsExcludedFromCapture()`, `SetExcludedFromCapture(isExcluded)` | Hide a window of your process from screenshots and screen sharing. |
| `TryIsOnCurrentVirtualDesktop(...)`, `TryGetVirtualDesktopId(...)`, `TryMoveToVirtualDesktop(...)`, `ObserveCloakedChanges()` | Find the virtual desktop of a window, move a window of your process to another one, and observe whether Windows hides the window. |
| `ObserveCaptionChanges()`, `ObserveBoundsChanges()` | Observe one window. The current value is not reported first. |
| `WindowsEnumerator.EnumerateWindowHandles(...)`, `EnumerateWindows(...)` | List top-level windows, or all descendants of a parent window, with an optional filter. |
| `WindowsEnumerator.ObserveWindowHandles(...)`, `ObserveWindows(...)` | Enumerate the windows on a thread-pool thread as `IObservable<T>`. The stream completes after the last window. |
| `WinEventHook.ObserveWinEvents(...)`, `ObserveWindowTitleChanges()`, `ObserveWindowLifecycleEvents()` | Observe WinEvents of all processes, or of one process or thread. |
| `WinEventHook.ObserveForegroundWindow()` | Observe the window that the user works with. The stream starts with the current one. |
| `EnvironmentMonitor.EnvironmentChangeEvents` | Observe `WM_SETTINGCHANGE`: environment variables and system parameters. |
| `EnvironmentMonitor.ObserveSystemTimeChanges()`, `ObserveRegionChanges()` | Observe changes of the clock, the time zone, and the regional formats. .NET has the new values when your observer runs. |
| `GetWindowScroller(...)` | Get a `WindowScroller` for the window, or null when it has nothing to scroll. |
| `WindowsExtensions`, `FormsExtensions` | Use WPF windows and Windows Forms forms with this API. See [UI framework extensions](#shell-dialog-window-and-ui-framework-extensions). |

`GetTopLevelWindows()` also returns the windows of your own application. It reads the titles without a message to the windows, so a busy window cannot stop it, and `GetCaption()` then returns that title. In other cases, and with `forceUpdate: true`, `GetCaption()` waits without a limit when the window belongs to another thread of your application, so that thread must process its messages. `User32Api.GetTextFromWindow(window.Handle)` waits at most one second for each of its two messages.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

foreach (IInteropWindow window in InteropWindowQueryExtensions.GetTopLevelWindows())
{
    Console.WriteLine($"{window.Handle}: {window.GetCaption()} ({window.GetClassname()})");
}

IInteropWindow foreground = InteropWindowQueryExtensions.GetForegroundWindow();
Console.WriteLine(foreground.GetInfo().Bounds);
Console.WriteLine(foreground.GetPlacement().ShowCmd);

foreground.Restore().MoveTo(new(100, 100));
await foreground.ToForegroundAsync();
```

Find a window and copy it to a file:

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

IInteropWindow notepad = WindowsEnumerator
    .EnumerateWindows(null, static window => window.GetClassname() == "Notepad" && window.IsVisible())
    .FirstOrDefault();

using Bitmap picture = notepad?.PrintWindow();
picture?.Save("notepad.png");
```

WinEvents need a message loop. Subscribe on the UI thread, or on another thread that runs a message loop, and dispose the subscription there. The stream ends with a `Win32Exception` when Windows does not install the hook.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows.Enums;
using ReactiveUI.Primitives;

IDisposable titleChanges = WinEventHook.ObserveWindowTitleChanges().Subscribe(info =>
{
    Console.WriteLine($"New title: {info.Window.GetCaption()}");
});

IDisposable activations = WinEventHook.ObserveWinEvents(WinEvents.EVENT_SYSTEM_FOREGROUND).Subscribe(
    info => Console.WriteLine($"Active window: {info.Window.Handle}"),
    error => Console.WriteLine(error.Message));

IInteropWindow foreground = InteropWindowQueryExtensions.GetForegroundWindow();
IDisposable bounds = foreground.ObserveBoundsChanges().Subscribe(
    rectangle => Console.WriteLine($"The window is at {rectangle}"));

IDisposable environment = EnvironmentMonitor.EnvironmentChangeEvents.Subscribe(change =>
{
    Console.WriteLine($"{change.Area}: {change.SystemParametersInfoAction}");
});
```

`WindowScroller` scrolls a window with scroll messages, the mouse wheel, or the page keys. `ScrollMode` selects the way. The methods return false when the request could not be sent. A result of true does not mean that the window scrolled, because it can ignore the request. So test `IsAtEnd` and limit the number of steps:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

WindowScroller scroller = InteropWindowQueryExtensions.GetForegroundWindow().GetWindowScroller();

if (scroller is not null && scroller.Start())
{
    for (int page = 1; page <= 50 && !scroller.IsAtEnd && scroller.Next(); page++)
    {
        Console.WriteLine($"Page {page}");
    }

    // Back to the position that the window had before.
    scroller.Reset();
}
```

The [windows guide](appearance-and-windows.md) describes the foreground window, the placement, virtual desktops, topmost windows, and screen captures. The [lifecycle guide](application-lifecycle.md#react-to-time-and-region-changes) describes the changes of the time and the region.

## Store App Visibility

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Apps`

`AppQueryExtensions` identifies Windows Store app host windows and launcher windows.

| API | Purpose |
| --- | --- |
| `AppQueryExtensions.WindowsStoreApps` | The windows of Store apps. The sequence is empty when Windows does not provide app visibility. |
| `AppQueryExtensions.IsLauncherVisible` | Whether the app launcher is open. |
| `AppQueryExtensions.GetAppLauncher()` | The launcher window, whether it is open or not. Null when Windows has no launcher window. |
| `window.IsApp()`, `IsWin10App()`, `IsBackgroundWin10App()`, `IsAppLauncher()` | Classify an `IInteropWindow`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Apps;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

foreach (IInteropWindow appWindow in AppQueryExtensions.WindowsStoreApps)
{
    Console.WriteLine(appWindow.GetCaption());
}

bool launcherVisible = AppQueryExtensions.IsLauncherVisible;
IInteropWindow launcher = AppQueryExtensions.GetAppLauncher();

bool activeWindowIsApp = InteropWindowQueryExtensions.GetForegroundWindow().IsApp();
```

## Display And DPI

Read the monitors, follow display changes, and scale to the DPI of a window or monitor.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Display`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Wpf`

| API | Purpose |
| --- | --- |
| `DisplayTopology.ScreenBounds` | Virtual desktop bounds. |
| `DisplayTopology.GetSnapshot()` | Current monitor snapshot. |
| `DisplayTopology.GetPaths()` | Active source-to-monitor paths with adapter and target IDs, monitor names, exact refresh ratios, rotation, and connector technology. Mirrored monitors appear as separate paths. Throws `Win32Exception` when Windows cannot read the paths. |
| `DisplayTopology.GetBounds(NativePoint)` | Bounds of the monitor that contains the point. When no monitor contains it, the bounds of the primary monitor. |
| `DisplayTopology.ObserveChanges()` | The current monitor snapshot first, then a new snapshot after each display change. |
| `NativeDpiMethods.IsDpiAware`, `EnableDpiAware()` | Read or set the DPI awareness of the process. `EnableDpiAware()` returns false when Windows refuses, for example because the application manifest already sets it. |
| `NativeDpiMethods.GetDpi(IntPtr)`, `GetDpi(NativePoint)` | DPI of a window or of the monitor at a point. |
| `NativeDpiMethods.ScopedThreadDpiAwarenessContext(...)` | Change the DPI awareness of the current thread until you dispose the scope. |
| `DpiApi` | System metrics, system parameters, and window sizes for a DPI. `AdjustWindowRect(...)` returns null when Windows reports an error. |
| `DpiCalculator` | Pure scale/unscale helpers. |
| `DpiHandler` | The DPI of one window: `CurrentDpi`, `ObserveDpiChanges()`, `ScaleWithCurrentDpi(...)`, `UnscaleWithCurrentDpi(...)`. Get it from an `AttachDpiHandler()` method, or pass the messages of your own window procedure to `HandleWindowMessages(...)`. |
| `BitmapScaleHandler` | Load bitmaps for the current DPI and assign them again when the DPI changes. |
| `FormsDpiExtensions` | `AttachDpiHandler()` for a `Form` or a `ContextMenuStrip`, `AttachDpiAwareBehavior()`, and `AttachDpiUnawareBehavior()`. |
| `WindowDpiExtensions` | `AttachDpiHandler()` for a WPF `Window`. WPF scales itself, so use it only to observe the DPI. The content gets a layout transform only when WPF does not follow the DPI, for example before Windows 10 version 1607. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Display;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using ReactiveUI.Primitives;

NativeRect virtualDesktop = DisplayTopology.ScreenBounds;
NativeRect monitor = DisplayTopology.GetBounds(new NativePoint(10, 10));

foreach (DisplayPath path in DisplayTopology.GetPaths())
{
    // The denominator is 0 when Windows does not report a refresh rate.
    double refreshRate = path.RefreshRateDenominator == 0
        ? 0
        : (double)path.RefreshRateNumerator / path.RefreshRateDenominator;
    Console.WriteLine($"{path.TargetFriendlyName} on {path.SourceDeviceName}: {refreshRate:F2} Hz");
}

IDisposable displayChanges = DisplayTopology.ObserveChanges().Subscribe(displays =>
{
    foreach (var display in displays)
    {
        Console.WriteLine($"{display.DeviceName}: {display.Bounds}");
    }
});
```

Attach a `DpiHandler` to a Windows Forms form on the UI thread. `CurrentDpi` is 0 until Windows reports the DPI of the form. Until then the scale methods use 96. The handler follows the form when its handle is recreated, and its stream completes when the form is disposed. A handler that you create with `new` reports nothing until you [pass messages to it](#dpi-in-your-own-window-procedure).

`AttachDpiHandler()` creates the handle at once when the form, menu, or WPF window has none. WPF raises `SourceInitialized` during the call, so set `AllowsTransparency` and subscribe to `SourceInitialized` before it. A closed WPF window throws an `InvalidOperationException`. `ObserveDpiChanges()` starts with the last change when the DPI is already known. When the handler has ended, it completes at once without a change.

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using ReactiveUI.Primitives;

// "myForm" is your form.
DpiHandler dpi = myForm.AttachDpiHandler();

IDisposable dpiChanges = dpi.ObserveDpiChanges().Subscribe(change =>
{
    // PreviousDpi is 0 in the first report.
    Console.WriteLine($"DPI changed from {change.PreviousDpi} to {change.NewDpi}");
    NativeSize toolbar = dpi.ScaleWithCurrentDpi(new NativeSize(200, 24));
    Console.WriteLine($"Toolbar size: {toolbar}");
});

// The handler caches the bitmaps and disposes them, so return a new bitmap from each call.
BitmapScaleHandler<string, Bitmap> images = BitmapScaleHandler.Create<string, Bitmap>(
    dpi,
    static (name, currentDpi) => new Bitmap(currentDpi > 96 ? $"{name}@2x.png" : $"{name}.png"));
images.AddApplyAction(bitmap => myForm.BackgroundImage = bitmap, "background");

// Dispose the three objects together with the form.
myForm.Disposed += (_, _) =>
{
    images.Dispose();
    dpiChanges.Dispose();
    dpi.Dispose();
};
```

For a form that scales its title bar and borders per monitor, call `AttachDpiAwareBehavior()` before the form has a handle, for example at the end of its constructor. The call creates the handle. It returns a `DpiAwareFormBehavior`, whose `DpiHandler` property gives you the handler. Dispose the behavior together with the form.

Read physical pixels in an application that is not DPI aware. Dispose the scope on the thread that created it. The scope changes nothing before Windows 10 version 1607.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

IInteropWindow window = InteropWindowQueryExtensions.GetForegroundWindow();

using (NativeDpiMethods.ScopedThreadDpiAwarenessContext(
    DpiAwarenessContext.PerMonitorAwareV2,
    DpiAwarenessContext.PerMonitorAware))
{
    int dpi = NativeDpiMethods.GetDpi(window.Handle);
    int iconSize = DpiCalculator.ScaleWithDpi(16, dpi);
    Console.WriteLine($"{window.GetInfo().Bounds}, DPI {dpi}, icon size {iconSize}");
}
```

### DPI in your own window procedure

Create a `DpiHandler` with `new` when you have a window procedure of your own, and pass every message of the window to `HandleWindowMessages`:

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;

internal sealed class OverlayWindow : NativeWindow
{
    private readonly DpiHandler _dpi;

    private OverlayWindow(DpiHandler dpi)
    {
        _dpi = dpi;
        CreateHandle(new CreateParams { Caption = "Overlay", Width = 300, Height = 200 });
    }

    // The window gets WM_DPICHANGED because it is constructed in a per-monitor DPI awareness context.
    public static OverlayWindow Create(DpiHandler dpi)
    {
        OverlayWindow overlay = null;
        dpi.CreatePerMonitorWindow(() => overlay = new OverlayWindow(dpi));
        return overlay;
    }

    protected override void WndProc(ref Message m)
    {
        WindowMessageInfo message = WindowMessageInfo.Create(m.HWnd.ToInt64(), m.Msg, m.WParam.ToInt64(), m.LParam.ToInt64());
        if (_dpi.HandleWindowMessages(message))
        {
            m.Result = IntPtr.Zero;
            return;
        }

        base.WndProc(ref m);
    }
}
```

- `HandleWindowMessages` returns `true` only for `WM_DPICHANGED`. The window then has its new position and size, and your window procedure returns zero. Pass every other message to the default window procedure. Windows does not create the window when `WM_NCCREATE` returns zero.
- `CreatePerMonitorWindow` changes the DPI awareness of the thread only during the call. The constructors do not change it.
- Construct the `NativeWindow` or control inside `CreatePerMonitorWindow`, not only its handle. Windows Forms on .NET creates the handle in the DPI awareness context that the thread had when the object was constructed.
- `WM_DESTROY` completes `ObserveDpiChanges()` and disposes the handler. After that the handler ignores all messages, and a new subscription completes at once. Create a new handler for a new window.
- Another overload is an `HwndSourceHook`. Set it as `HwndSourceParameters.HwndSourceHook`, or call `source.AddHook(dpi.HandleWindowMessages)`. WPF then does not scale the content of the `HwndSource` itself, so scale it when `ObserveDpiChanges()` reports a change.
- For the window procedure of a context menu, use `HandleContextMenuMessages`, and pass every message to the default window procedure.

## Appearance And Accessibility

Follow the colors and the accessibility settings of the user. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Appearance`

| API | Purpose |
| --- | --- |
| `ThemeMonitor.GetSnapshot()`, `ObserveChanges()` | Read or observe a `ThemeSnapshot`: the light or dark mode, the accent color with its shades, transparency, and contrast themes. |
| `AccessibilityMonitor.GetSnapshot()`, `ObserveChanges()` | Read or observe an `AccessibilitySnapshot`: animations, text size, contrast theme, screen reader, focus border, caret, and how long a message stays visible. |

Both streams start with the current values. They need no window and no message loop.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
using ReactiveUI.Primitives;

IntPtr window = myForm.Handle;

IDisposable theme = ThemeMonitor.ObserveChanges().Subscribe(
    colors =>
    {
        bool isDark = colors.AppMode == WindowsColorMode.Dark && !colors.IsHighContrast;
        DwmApi.SetImmersiveDarkMode(window, isDark);
        Console.WriteLine($"Dark: {isDark}, accent color: {colors.Accent.Accent}");
    },
    error => Console.Error.WriteLine(error.Message));

IDisposable accessibility = AccessibilityMonitor.ObserveChanges().Subscribe(
    settings => Console.WriteLine($"Animations: {settings.AreAnimationsEnabled}, text size: {settings.TextScaleFactor:P0}"),
    error => Console.Error.WriteLine(error.Message));
```

The [appearance guide](appearance-and-windows.md) describes all values, a complete form that follows the theme, the title bar and its materials, and the members for the placement, the virtual desktop, and the capture of a window.

## Desktop Composition

`DwmApi` wraps Desktop Window Manager (DWM) calls for the title bar, the material behind a window, thumbnails, window attributes, blur, and corner preferences. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Composition`

| API | Purpose |
| --- | --- |
| `DwmApi.SetWindowCornerPreference(...)`, `GetWindowCornerPreference(...)` | Rounded or square window corners. `SetWindowCornerPreference(...)` returns false before Windows 11. |
| `DwmApi.SetImmersiveDarkMode(...)`, `SetCaptionColor(...)`, `SetCaptionTextColor(...)`, `SetBorderColor(...)` | Dark title bar, and your own colors for the title bar and the border. They return false before Windows 11. |
| `DwmApi.SetSystemBackdrop(...)`, `GetSystemBackdrop(...)`, `ExtendFrameIntoClientArea(...)` | Mica or acrylic behind the window, and how far it reaches into the client area. The material needs Windows 11 version 22H2. |
| `DwmApi.GetExtendedFrameBounds(...)` | Visible bounds of a window, without its invisible resize borders. Returns false when DWM cannot read them. |
| `DwmApi.IsWindowCloaked(...)` | Whether a window is hidden by DWM, such as a window on another virtual desktop. |
| `DwmApi.ColorizationColor`, `ColorizationDrawingColor` | Accent color of the window frames as a WPF or `System.Drawing` color. |
| `DwmApi.DwmRegisterThumbnail(...)`, `DwmUpdateThumbnailProperties(...)`, `DwmQueryThumbnailSourceSize(...)`, `DwmUnregisterThumbnail(...)` | Show a live thumbnail of a window in your window. |
| `DwmApi.DwmGetWindowAttribute(...)`, `DwmSetWindowAttribute(...)` | Read or set any `DwmWindowAttributes` value. |
| `DwmApi.DwmEnableBlurBehindWindow(...)` | Blur behind a window, described by a `DwmBlurBehind` value. |

The methods whose names start with `Dwm` return an `HResult` and do not throw. Call `Succeeded()`, `Failed()`, or `ThrowOnFailure()` on it.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums;

// "myForm" is your form.
bool applied = DwmApi.SetWindowCornerPreference(
    myForm.Handle,
    DwmWindowCornerPreference.Round);
```

The [appearance guide](appearance-and-windows.md#title-bar-border-and-material) shows a window with Mica and its own colors.

Show a live thumbnail of another window. Both windows must be top-level windows. The destination rectangle uses the client coordinates of your window.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.Extensions;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;

IInteropWindow source = InteropWindowQueryExtensions.GetTopLevelWindows().First();

if (DwmApi.DwmRegisterThumbnail(myForm.Handle, source.Handle, out IntPtr thumbnail).Succeeded())
{
    DwmThumbnailProperties properties = new()
    {
        Destination = new NativeRect(left: 10, top: 10, width: 320, height: 180),
        Visible = true
    };
    DwmApi.DwmUpdateThumbnailProperties(thumbnail, ref properties).ThrowOnFailure();

    // Remove the thumbnail when the form closes.
    myForm.FormClosed += (_, _) => DwmApi.DwmUnregisterThumbnail(thumbnail);
}
```

## Shell Dialog, Window, And UI Framework Extensions

Use your own Windows Forms forms and WPF windows with the window API. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Windows`

`FormsExtensions` and `WindowsExtensions` have the same methods. Call them on the UI thread. They throw `ArgumentNullException` for a null form or window. For a WPF window, call `AsInteropWindow()`, `RetrievePlacement()`, and `ApplyPlacement(...)` when the native window exists, for example in the `SourceInitialized` event.

| API | Purpose |
| --- | --- |
| `AsInteropWindow()` | Get an `IInteropWindow` for the form or WPF window. |
| `RetrievePlacement()`, `ApplyPlacement(WindowPlacement)` | Save and restore the position, the size, and the minimized or maximized state. |
| `RestorePlacement(WindowPlacement)` | The same as `ApplyPlacement`, but the window always opens where the user can reach it. Use it for a placement that you saved earlier. |
| `BlockMove(...)`, `BlockMoveAndResize(...)` | Stop the user from moving or resizing the window while a subscription is active. |
| `window.Handle` | Native handle of a WPF window. It is zero until the native window exists. |
| `bitmap.ToBitmapSource()` | Convert a `Bitmap` or `Image` to a WPF `BitmapSource`. |

Other features add methods to a form or a window: [`DockToEdge(...)`](desktop-recipes.md#notifications-and-app-bars), [`CreateTaskbarButton()`](desktop-recipes.md#taskbar-and-jump-lists), and in Windows Forms [`ObservePointerInput()` and `ObserveAppCommands()`](input-recipes.md#hot-keys-touch-pen-and-controllers).

WinForms:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;

IInteropWindow interop = myForm.AsInteropWindow();
WindowPlacement placement = myForm.RetrievePlacement();
myForm.ApplyPlacement(placement);
```

WPF:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;

IInteropWindow interop = myWindow.AsInteropWindow();
WindowPlacement placement = myWindow.RetrievePlacement();
myWindow.ApplyPlacement(placement);
```

`WindowPlacementTypeConverter` converts a placement to text for a settings file, and back. It throws `NotSupportedException` when the text is not a placement.

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.TypeConverters;

WindowPlacementTypeConverter converter = new();

string text = converter.ConvertToInvariantString(myForm.RetrievePlacement());
File.WriteAllText("window.txt", text);

var saved = (WindowPlacement)converter.ConvertFromInvariantString(File.ReadAllText("window.txt"));
myForm.ApplyPlacement(saved);
```

`BlockMove()` and `BlockMoveAndResize()` do nothing until you subscribe. Dispose the subscription to let the user move the window again. An optional function returns true when the operation is allowed. It runs for each attempt.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI.Primitives;

bool locked = true;

IDisposable fixedForm = myForm.BlockMoveAndResize(() => !locked).Subscribe();
IDisposable fixedWindow = myWindow.BlockMove().Subscribe();
```
