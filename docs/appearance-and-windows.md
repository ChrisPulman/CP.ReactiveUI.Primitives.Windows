<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Appearance, accessibility and windows

This guide shows how your windows follow the colors and the accessibility settings of the user, and how you control and observe windows. It uses the namespaces `Appearance`, `Composition`, and `Windows` below `CP.ReactiveUI.Primitives.Windows.Desktop`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Theme and accent color](#theme-and-accent-color)
- [Accessibility settings](#accessibility-settings)
- [Title bar, border and material](#title-bar-border-and-material)
- [Window queries and change notifications](#window-queries-and-change-notifications)
- [Foreground window](#foreground-window)
- [Restore the placement of a window](#restore-the-placement-of-a-window)
- [Virtual desktops](#virtual-desktops)
- [Topmost windows](#topmost-windows)
- [Screen captures and pictures of a window](#screen-captures-and-pictures-of-a-window)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

The examples use implicit usings and `ReactiveUI.Primitives` for delegate subscriptions. For `CP.ReactiveUI.Primitives.Windows.Reactive`, replace the namespace prefix with `CP.ReactiveUI.Primitives.Windows.Reactive` and import `System.Reactive.Linq` for operators.

The linked guide describes the other members for windows in [Desktop Windows](window-recipes.md#desktop-windows) and [Desktop Composition](window-recipes.md#desktop-composition).

## Theme and accent color

`ThemeMonitor` tells whether the user selected the light or the dark mode, and which accent color. Use it to give your windows the same colors as Windows, and to change them while the application runs.

| API | Purpose |
| --- | --- |
| `ThemeMonitor.GetSnapshot()` | Read the current colors as a `ThemeSnapshot`. |
| `ThemeMonitor.ObserveChanges()` | Observe the colors. The stream starts with the current ones. |
| `ThemeSnapshot.AppMode` | The `WindowsColorMode` of apps: `Light` or `Dark`. Use it for your windows. |
| `ThemeSnapshot.SystemMode` | The `WindowsColorMode` of the taskbar and the Start menu. Use it for the color of a [notification icon](notifications-and-app-bars.md#notification-icon). |
| `ThemeSnapshot.Accent` | The `AccentPalette` with the color `Accent`, the lighter shades `Light1`, `Light2`, and `Light3`, and the darker shades `Dark1`, `Dark2`, and `Dark3`. `Light3` is the lightest one, and `Dark3` is the darkest one. |
| `ThemeSnapshot.IsTransparencyEnabled` | Whether windows and surfaces can be translucent. |
| `ThemeSnapshot.IsHighContrast` | Whether a contrast theme is active. |

```csharp
using System.Drawing;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
using ReactiveUI.Primitives;

public sealed class ThemedForm : Form
{
    private readonly Label _title = new() { Text = "Welcome", AutoSize = true };
    private IDisposable? _theme;

    public ThemedForm() => Controls.Add(_title);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _theme = ThemeMonitor.ObserveChanges().Subscribe(
            theme => BeginInvoke(new Action(() => Apply(theme))),
            error => Console.Error.WriteLine(error.Message));
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        _theme?.Dispose();
        base.OnHandleDestroyed(e);
    }

    private void Apply(ThemeSnapshot theme)
    {
        bool isDark = theme.AppMode == WindowsColorMode.Dark && !theme.IsHighContrast;
        DwmApi.SetImmersiveDarkMode(Handle, isDark);
        BackColor = isDark ? Color.FromArgb(32, 32, 32) : SystemColors.Window;
        ForeColor = isDark ? Color.White : SystemColors.WindowText;
        _title.ForeColor = theme.IsHighContrast ? SystemColors.WindowText
            : isDark ? theme.Accent.Light2 : theme.Accent.Dark1;
    }
}
```

Rules:

- While `IsHighContrast` is true, use the system colors and not your own ones.
- Only different values follow the first one. One action of the user can give several values, because Windows writes the settings one after the other.
- You need no window and no message loop. Change controls through `BeginInvoke` or `ObserveOn`, because later values arrive on [another thread](#threads).
- The accent shades need Windows 10. Before, and when Windows does not return them, all shades are the color of the Desktop Window Manager.
- When Windows has no setting for a mode, `AppMode` is `Light`. `SystemMode` is then `Light` from Windows 10 version 1903 on, and `Dark` before.
- Microsoft does not document where Windows stores the transparency setting. `IsTransparencyEnabled` is true when the value is missing.

## Accessibility settings

`AccessibilityMonitor` reads the settings that a user needs to see and operate an application. Use it to stop animations, to enlarge text, and to keep a message visible for the selected time.

| API | Purpose |
| --- | --- |
| `AccessibilityMonitor.GetSnapshot()` | Read the current settings as an `AccessibilitySnapshot`. |
| `AccessibilityMonitor.ObserveChanges()` | Observe the settings. The stream starts with the current ones. |
| `AreAnimationsEnabled` | Whether animations inside windows are allowed. |
| `IsHighContrast`, `HighContrastScheme` | Whether a contrast theme is active, and its name. The name is null when none is active. |
| `TextScaleFactor` | The factor from 1 to 2.25 by which the user enlarges text. It does not include the scale of the display. |
| `MessageDuration` | How long a message that disappears by itself stays visible. |
| `IsScreenReaderPresent` | Whether a screen reader announced itself to Windows. |
| `IsKeyboardPreferred`, `AreAccessKeysUnderlined` | Whether the user prefers the keyboard to the mouse, and whether access keys are always underlined. |
| `FocusBorderWidth`, `FocusBorderHeight` | The width of the left and right edges of the focus rectangle, and the height of its top and bottom edges, in pixels. |
| `CaretWidth`, `CaretBlinkInterval` | The width of the caret in pixels, and the time between two changes of the caret. The interval is null when the caret does not blink. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
using ReactiveUI.Primitives;

public static class AccessibilitySample
{
    public static void Run()
    {
        using IDisposable changes = AccessibilityMonitor.ObserveChanges().Subscribe(
            settings => Console.WriteLine(
                $"Animations: {settings.AreAnimationsEnabled}, text: {settings.TextScaleFactor:P0}, contrast theme: {settings.HighContrastScheme ?? "none"}"),
            error => Console.Error.WriteLine(error.Message));

        TimeSpan duration = AccessibilityMonitor.GetSnapshot().MessageDuration;
        Console.WriteLine($"Keep a message visible for {duration.TotalSeconds} seconds.");
        Console.ReadLine();
    }
}
```

Rules:

- Only different values follow the first one. You need no window and no message loop.
- Do not let your own caret blink when `CaretBlinkInterval` is null.
- `IsScreenReaderPresent` is false for Narrator, because Narrator does not announce itself. Do not turn accessibility features off when it is false.
- `TextScaleFactor` is 1 before Windows 10.
- A setting that Windows does not return has the default of Windows.

## Title bar, border and material

`DwmApi` changes how Windows draws the title bar, the border, and the background of a window. Use it to give a window a dark title bar, your own colors, or the Mica material of Windows 11.

| API | Purpose |
| --- | --- |
| `DwmApi.SetImmersiveDarkMode(handle, isDark)` | Allow dark colors for the title bar and the border. |
| `DwmApi.SetCaptionColor(handle, color)`, `SetCaptionTextColor(handle, color)` | Set the color of the title bar and of its text. Null gives the color back to Windows. |
| `DwmApi.SetBorderColor(handle, color)` | Set the color of the border. Null gives the color back to Windows, and a color with alpha zero removes the border. |
| `DwmApi.SetSystemBackdrop(handle, type)` | Select the material that Windows draws behind the window. |
| `DwmApi.GetWindowCornerPreference(handle)`, `SetWindowCornerPreference(handle, preference)` | Read or request `Default`, `DoNotRound`, `Round`, or `RoundSmall` corners on Windows 11. |
| `DwmApi.GetExtendedFrameBounds(handle, out rectangle)` | Read the visible frame bounds. |
| `DwmApi.IsDwmEnabled`, `ColorizationDrawingColor` | Read composition availability and the DWM colorization color. |
| `DwmApi.GetSystemBackdrop(handle)` | Read the material. The result is `Auto` when Windows cannot read it. |
| `DwmSystemBackdropType` | `MainWindow` is Mica, for a window that lives long. `TabbedWindow` is Mica Alt, for a window with tabs in its title bar. `TransientWindow` is Desktop Acrylic, for a window that is open for a short time. `None` draws no material. With `Auto`, Windows decides. |
| `DwmApi.ExtendFrameIntoClientArea(handle, margins)` | Extend the frame, and with it the material, into the client area. |
| `DwmMargins` | The distances `Left`, `Right`, `Top`, and `Bottom` in pixels by which the frame reaches into the client area. `DwmMargins.WholeWindow` covers the complete client area. |

The lower-level `DwmApi` also exposes blur-behind, window attributes, and live thumbnails through `DwmEnableBlurBehindWindow`, `DwmGetWindowAttribute`, `DwmSetWindowAttribute`, `DwmRegisterThumbnail`, `DwmQueryThumbnailSourceSize`, `DwmUpdateThumbnailProperties`, and `DwmUnregisterThumbnail`. Release every registered thumbnail with `DwmUnregisterThumbnail` when the preview closes. These APIs return native results; check them before using output values.

This WPF window shows the Mica material in its title bar and in its client area:

```csharp
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs;

public class MicaWindow : Window
{
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = (HwndSource)PresentationSource.FromVisual(this);
        DwmApi.SetImmersiveDarkMode(source.Handle, true);

        if (!DwmApi.SetSystemBackdrop(source.Handle, DwmSystemBackdropType.MainWindow))
        {
            return; // This Windows version has no materials. Keep the normal background.
        }

        DwmApi.ExtendFrameIntoClientArea(source.Handle, DwmMargins.WholeWindow);
        Background = Brushes.Transparent;
        source.CompositionTarget.BackgroundColor = Colors.Transparent;
    }
}
```

This form has a colored title bar, and a colored border while it is active:

```csharp
using System.Drawing;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;

public class ColoredForm : Form
{
    private static readonly Color Brand = Color.FromArgb(0, 90, 158);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DwmApi.SetCaptionColor(Handle, Brand);
        DwmApi.SetCaptionTextColor(Handle, Color.White);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        DwmApi.SetBorderColor(Handle, Brand);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        DwmApi.SetBorderColor(Handle, null);
    }
}
```

Rules:

- Pass the handle of a top-level window. In WPF, call the methods after `SourceInitialized`. In Windows Forms, call them in `OnHandleCreated`, because a form can create its handle again and the settings are lost then.
- The `Set...` methods and `ExtendFrameIntoClientArea(...)` return false when Windows does not accept the setting. You need no version check. The dark mode and the colors need Windows 11. The material needs Windows 11 version 22H2.
- The material is visible in the title bar. It is visible in the client area only where you extended the frame and the window draws transparent pixels.
- The alpha value of a color is ignored. Only `SetBorderColor(...)` gives alpha zero a meaning.
- Windows does not change your border color when the window becomes active or inactive. Change it yourself, as the form above does.

## Window queries and change notifications

Use `InteropWindowFactory.CreateFor(handle)` for an existing native handle, or `form.AsInteropWindow()` / `window.AsInteropWindow()` for a Windows Forms or WPF window. The wrapper identifies the native window; it does not keep the window alive. Check `Exists()` when acting on a window that another application can close.

| API | Purpose |
| --- | --- |
| `InteropWindowQueryExtensions.GetTopLevelWindows()`, `GetTopWindows()` | Enumerate desktop windows. |
| `GetCaption()`, `GetClassname()`, `GetProcessId()` | Identify a window. |
| `GetInfo()`, `GetPlacement()`, `GetChildren()`, `GetParentWindow()` | Read geometry, placement and hierarchy. Pass `forceUpdate: true` on queries that support it to refresh cached values. |
| `IsVisible()`, `IsMinimized()`, `IsMaximized()` | Read the window state. |
| `Maximize()`, `Minimize()`, `Restore()`, `MoveTo(location)`, `SetPlacement(placement)` | Change state or placement. |
| `ToForegroundAsync()` | Request foreground activation, subject to Windows activation rules. |
| `ObserveCaptionChanges()`, `ObserveBoundsChanges()` | Observe later caption or bounds changes without an initial snapshot. |
| `WinEventHook.ObserveWindowTitleChanges()`, `ObserveWindowLifecycleEvents()` | Observe desktop title or lifecycle events as `WinEventInfo`. |
| `WinEventHook.ObserveWinEvents(...)`, `window.ObserveEvents(events)` | Select native event ranges, optionally by process/thread, and filter a stream to one window. |
| `CaptionOperation()`, `MaximizeOperation()`, `MinimizeOperation()`, `RestoreOperation()`, `MoveToOperation(location)` | Build deferred window queries and commands for composition with `WindowsOperation`. |

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI.Primitives;

public static class WindowTitles
{
    // Call after the form has a handle, on its UI thread. Dispose on that thread.
    public static IDisposable Follow(Form form)
    {
        IInteropWindow window = form.AsInteropWindow();
        Console.WriteLine(window.GetCaption(forceUpdate: true));
        return window.ObserveCaptionChanges().Subscribe(
            caption => Console.WriteLine(caption),
            error => Console.Error.WriteLine(error.Message));
    }
}
```

Native event hooks need a running message loop on the subscribing thread. Subscribe and dispose there, and keep callbacks short. Reading captions or sending commands to another window can wait for that window's thread; do those operations outside hook callbacks. Observation of caption changes reads the title Windows stores without sending a message to the target.

## Foreground window

`WinEventHook.ObserveForegroundWindow()` gives the current foreground window, and then each window that comes to the foreground. Use it for time tracking, for profiles that depend on the application, or to paste into the last window.

| API | Purpose |
| --- | --- |
| `WinEventHook.ObserveForegroundWindow()` | Observe the window that the user works with, as an `IInteropWindow`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI.Primitives;

public static class ForegroundSample
{
    // Call this on a thread with a message loop, for example the UI thread.
    public static IDisposable Start() =>
        WinEventHook.ObserveForegroundWindow().Subscribe(
            window => Console.WriteLine($"{window.GetCaption()} (process {window.GetProcessId()})"),
            error => Console.Error.WriteLine(error.Message));
}
```

Rules:

- Subscribe and dispose on the same thread. This thread must run a message loop.
- A moment without a foreground window gives no value. The same window twice in a row gives one value.
- The window can already be closed when your observer runs.
- Each call of the method installs its own hook. Subscriptions to the same result share one hook.
- The stream ends with a `Win32Exception` when Windows does not install the hook.

## Restore the placement of a window

`RestorePlacement(...)` opens a window where the user left it. It moves the window when the display of the last session is missing, so the user can always reach the title bar.

| API | Purpose |
| --- | --- |
| `form.RestorePlacement(placement)`, `window.RestorePlacement(placement)` | Apply a saved `WindowPlacement` to a form or a WPF window. The members are in `FormsExtensions` and `WindowsExtensions`. |
| `RestorePlacement(placement)` of an `IInteropWindow` | Do the same for any window. The member is in `InteropWindowPlacementExtensions`, and it returns the window. |
| `ObservePlacementChanges()` of an `IInteropWindow` | Observe the placement after the window was moved, resized, minimized, maximized, or restored. The current value is not reported first. |

[`RetrievePlacement()`](window-recipes.md#shell-dialog-window-and-ui-framework-extensions) reads the placement of a form or a WPF window, and `WindowPlacementTypeConverter` converts it to text and back.

```csharp
using System.IO;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.TypeConverters;

public static class SavedPlacement
{
    private static readonly WindowPlacementTypeConverter Converter = new();

    // Call this before the form is shown.
    public static void Attach(Form form, string file)
    {
        form.Load += (_, _) =>
        {
            if (File.Exists(file) && Converter.ConvertFromInvariantString(File.ReadAllText(file)) is WindowPlacement placement)
            {
                form.RestorePlacement(placement);
            }
        };
        form.FormClosing += (_, _) => File.WriteAllText(file, Converter.ConvertToInvariantString(form.RetrievePlacement()));
    }
}
```

Rules:

- In Windows Forms, call `RestorePlacement(...)` in `Load`. In WPF, call it after `SourceInitialized`.
- A window that was closed minimized opens normal, or maximized when it was maximized before.
- A window stays where it was when at least 100 x 16 pixels of its title bar are in the working area of one display. Otherwise it goes to the display that shows most of it, or to the primary display. It gets smaller only when it does not fit.
- A maximized window opens maximized. The rule above then applies to the position that it gets when the user restores it.
- An empty placement, for example that of a window that is already closed, changes nothing.
- `ObservePlacementChanges()` needs a thread with a message loop. Subscribe and dispose on this thread. It gives no value for a window that is already closed.
- The stream gives many values while the user drags the window. Limit them before you save them:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI.Primitives;

// "myForm" is your form. Throttle waits until the window rests for a second. It calls your observer on a thread pool thread.
IDisposable placements = myForm.AsInteropWindow().ObservePlacementChanges()
    .Throttle(TimeSpan.FromSeconds(1))
    .Subscribe(
        placement => Console.WriteLine($"Save {placement.NormalPosition}"),
        error => Console.Error.WriteLine(error.Message));
```

## Virtual desktops

These methods relate a window to the virtual desktops of Windows 10 and later. Use them to open a second window on the desktop of the first one. They are members of an `IInteropWindow` in `VirtualDesktopExtensions`.

| API | Purpose |
| --- | --- |
| `TryIsOnCurrentVirtualDesktop(out isOnCurrentDesktop)` | Ask whether the window is on the virtual desktop that the user sees. |
| `TryGetVirtualDesktopId(out desktopId)` | Get the identifier of the virtual desktop of the window. |
| `TryMoveToVirtualDesktop(desktopId)` | Move a window of your own process to a virtual desktop. |
| `ObserveCloakedChanges()` | Observe whether Windows hides the window, for example because the user goes to another virtual desktop. True means that the user cannot see the window. |

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

public static class VirtualDesktopSample
{
    public static void ShowTools(Form main, Form tools)
    {
        tools.Show();
        if (main.AsInteropWindow().TryGetVirtualDesktopId(out Guid desktop))
        {
            tools.AsInteropWindow().TryMoveToVirtualDesktop(desktop);
        }
    }
}
```

Rules:

- Each `Try...` method returns false when Windows has no answer: for a window without a virtual desktop, for a closed window, and when Explorer does not run. The out value is then the default value.
- Before Windows 10, `TryIsOnCurrentVirtualDesktop(...)` returns true, and its result is true. The other two methods return false.
- `TryMoveToVirtualDesktop(...)` returns false for a window of another process.
- The `Try...` methods call another process. Do not call them in the observer of a `WinEventHook` stream.
- `ObserveCloakedChanges()` needs a thread with a message loop. Subscribe and dispose on this thread. It does not report the current value first. Read `DwmApi.IsWindowCloaked(handle)` for it.
- Windows also hides windows in this way for other reasons, for example a suspended Store app.

## Topmost windows

Keep a window above all normal windows. It can also be a window of another application. The methods are members of an `IInteropWindow` in `InteropWindowStateExtensions`. For your own window, `Form.TopMost` and `Window.Topmost` are simpler.

| API | Purpose |
| --- | --- |
| `IsTopmost()` | Ask whether the window stays above all normal windows. |
| `SetTopmost(isTopmost)` | Keep the window above all normal windows, or end that. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

public static class TopmostSample
{
    // Changes the window that the user works with, for example after a hot key.
    public static void Toggle()
    {
        IInteropWindow window = InteropWindowQueryExtensions.GetForegroundWindow();
        if (!window.SetTopmost(!window.IsTopmost()))
        {
            Console.WriteLine("Windows did not change the window.");
        }
    }
}
```

Rules:

- `SetTopmost(...)` does not activate the window, and it changes neither its position nor its size.
- Call it when the window is visible, because Windows can ignore it for a window that was never shown.
- It returns false when Windows ignored the change, and for a window of a process with higher rights.

## Screen captures and pictures of a window

Hide the content of your window from screen captures, or copy any window with the content that the graphics card draws. The members are in `InteropWindowStateExtensions` and `InteropWindowExtensions`.

| API | Purpose |
| --- | --- |
| `IsExcludedFromCapture()` | Ask whether captures show no content of the window. |
| `SetExcludedFromCapture(isExcluded)` | Hide a window of your own process from screenshots, recordings, and screen sharing, or show it again. |
| `PrintWindow(flags)` | Copy the window to a new `Bitmap`, or return null. Dispose the bitmap. |
| `PrintWindowFlags` | `PW_COMPLETE` copies the complete window, as `PrintWindow()` does. `PW_CLIENTONLY` leaves out the title bar and the border. `PW_RENDERFULLCONTENT` includes the content that the graphics card draws, for example in WPF windows and browsers. |

```csharp
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

public static class CaptureSample
{
    // Saves a picture of the form, and then hides the form from screen captures.
    public static void Protect(Form form, string file)
    {
        InteropWindow window = form.AsInteropWindow();
        using (Bitmap? picture = window.PrintWindow(PrintWindowFlags.PW_RENDERFULLCONTENT))
        {
            picture?.Save(file, ImageFormat.Png);
        }

        window.SetExcludedFromCapture(true);
    }
}
```

Rules:

- `SetExcludedFromCapture(...)` works only for a top-level window of your own process, and returns false for others. From Windows 10 version 2004 on, a capture does not show the window. Before, the window is black in the capture.
- The exclusion is not a security function. A user can still take a photograph of the display.
- `PrintWindow(...)` waits for the thread of the window. It returns null when the window is empty or the copy fails.
- `PW_RENDERFULLCONTENT` needs Windows 8.1. Microsoft does not describe it, nor a combination of both flags, on the page of `PrintWindow`.

## Threads

| Source | Thread of the observer |
| --- | --- |
| `ThemeMonitor.ObserveChanges()`, `AccessibilityMonitor.ObserveChanges()` | The first value arrives on the thread that subscribes. Later values arrive on the background thread of the shared message window. |
| `WinEventHook.ObserveForegroundWindow()` | The thread of the first subscriber, which must run a message loop. The current window arrives while `Subscribe` runs. |
| `ObservePlacementChanges()`, `ObserveCloakedChanges()` | The thread of the first subscriber, which must run a message loop. |

- When the shared message window does not exist yet, `ThemeMonitor` and `AccessibilityMonitor` can deliver one more value on a thread pool thread. This happens when the settings changed before the window was ready.
- Return quickly from an observer on the thread of the shared message window, because all streams that use this window wait for you.
- [Threads](observables.md#threads) shows how `ObserveOn` moves the values to the UI thread.

## Errors

| Member | On a failure |
| --- | --- |
| `ThemeMonitor.GetSnapshot()` | Throws a `SecurityException` when the process must not read the settings in the registry. `ObserveChanges()` then ends with this exception. |
| `ThemeMonitor.ObserveChanges()`, `AccessibilityMonitor.ObserveChanges()` | End with a `Win32Exception` when Windows cannot create the shared message window. |
| `ObserveForegroundWindow()`, `ObservePlacementChanges()`, `ObserveCloakedChanges()` | End with a `Win32Exception` when Windows does not install the hook. |
| `DwmApi` setters, `ExtendFrameIntoClientArea(...)`, `SetTopmost(...)`, `SetExcludedFromCapture(...)`, and the `Try...` methods | Return false. |
| `PrintWindow(...)` | Returns null, and writes the reason to the [log](#log-events) when Windows refused the copy. |
| `RestorePlacement(...)` | Does not report that Windows refused the placement. |
| `WindowPlacementTypeConverter` | Throws a `NotSupportedException` when the text is not a placement. |

A null window, form, or `IInteropWindow` throws an `ArgumentNullException`.

When your observer throws, your subscription ends, and the exception is [logged](#log-events). `ThemeMonitor` and `AccessibilityMonitor` also pass it to your `OnError` handler. The three hook streams contain operators, so your `OnError` handler does not always get it. See [Exceptions in your observer](observables.md#exceptions-in-your-observer).

## Log events

[Logging](observables.md#logging) shows how you receive these entries.

| Event id | Level | Meaning |
| --- | --- | --- |
| 2001 | Error | `PrintWindow(...)` returned null, because Windows refused the copy. The entry has the exception of Windows. |
| 2300 | Error | An observer of one of these streams threw an exception, or did not handle an error of its stream. |

## Limits

| Feature | Needs | Before that version |
| --- | --- | --- |
| `PW_RENDERFULLCONTENT` | Windows 8.1 | Windows does not know the flag. |
| Shades of the accent color | Windows 10 | All shades are one color. |
| `TextScaleFactor` | Windows 10 | The factor is 1. |
| Virtual desktops | Windows 10 | See [the rules](#virtual-desktops). |
| A capture without the excluded window | Windows 10 version 2004 | The window is black in the capture. |
| Dark title bar, colors of the title bar and the border | Windows 11 | The methods return false. |
| Material behind a window | Windows 11 version 22H2 | `SetSystemBackdrop(...)` returns false. |

- Windows has no documented function to list or to switch virtual desktops, so this library has none.
- Windows does not report that Narrator runs.
- In a service, `ThemeMonitor` and `AccessibilityMonitor` read the settings of the service account, and no changes arrive.
