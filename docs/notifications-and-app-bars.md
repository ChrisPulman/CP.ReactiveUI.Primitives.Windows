<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Notifications, window attention and app bars

This guide shows how your application reports to the user: with an icon in the notification area, with a balloon, with a flashing window, or with a window at an edge of the screen. The notifications are in the namespace `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications`. Window attention and app bars are in `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Package and application setup](#package-and-application-setup)
- [Notification icon](#notification-icon)
- [Events of the icon](#events-of-the-icon)
- [Balloons](#balloons)
- [A menu for the icon](#a-menu-for-the-icon)
- [Your own menu](#your-own-menu)
- [Can the user see a notification?](#can-the-user-see-a-notification)
- [Ask for attention](#ask-for-attention)
- [Dock a window to a screen edge](#dock-a-window-to-a-screen-edge)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

[Taskbar and jump lists](taskbar-and-jump-lists.md) describes the progress, the small icon, and the thumbnail buttons on the taskbar button of a window.


## Package and application setup

Install the desktop package in your application:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

Use a Windows target framework supported by the package. Enable `<UseWindowsForms>true</UseWindowsForms>` for the form examples, or `<UseWPF>true</UseWPF>` for the WPF examples. The C# examples use implicit `System` usings and modern C# syntax. Supply your own image files where an example loads an icon.

For an application using System.Reactive, install `CP.ReactiveUI.Primitives.Windows.Reactive` instead. Replace the desktop namespace prefix with `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop` and use `System.Reactive.Linq` for observable operators and `Subscribe` overloads. Native types such as `SafeIconHandle` retain the `CP.ReactiveUI.Primitives.Windows.Native` namespace.

Choose `NotificationIcon` for an application that stays available in the notification area, `WindowAttention` to draw attention to an existing window, or `DockToEdge(...)` for a persistent desktop panel. Keep the icon or subscription alive for as long as that feature is needed, and dispose it when the application or window closes.

## Notification icon

`NotificationIcon` shows an icon in the notification area of the taskbar, with a tooltip, balloons, and a menu. It needs no window, no STA thread, and no message loop, so it also works in a console application and with Native AOT.

| API | Purpose |
| --- | --- |
| `new NotificationIcon(icon)` | Create the icon. It is not visible yet. |
| `new NotificationIcon(icon, guid)` | Create an icon with an identity, so that Windows remembers whether the user always shows it. |
| `Show()`, `Hide()` | Ask the taskbar to show the icon, or remove it. |
| `IsShown`, `ObserveShown()` | Whether the taskbar has the icon. The stream starts with the current value. |
| `SetIcon(icon)` | Change the picture. |
| `SetToolTip(text)` | Change the text that appears when the pointer rests on the icon. |
| `ObserveSelections()`, `ObserveContextMenuRequests()`, `ObserveEvents()` | Observe what the user does. See [Events of the icon](#events-of-the-icon). |
| `ShowBalloon(balloon)`, `HideBalloon()` | Show or remove a balloon. See [Balloons](#balloons). |
| `SetMenu(items)`, `ObserveMenuSelections()` | Set a menu, and observe the choices. See [A menu for the icon](#a-menu-for-the-icon). |
| `TryGetBounds(out bounds)` | Get the position of the icon on the screen, for example to open a window next to it. False when Windows does not know the position. |
| `ReturnFocus()` | Give the keyboard focus back to the taskbar. True when the taskbar accepted it. |
| `Dispose()` | Remove the icon and complete its streams. |

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;

using Bitmap picture = new("mail.png"); // 32 x 32 pixels
using SafeIconHandle mailIcon = new(picture);
using NotificationIcon icon = new(mailIcon);

icon.SetToolTip("Mail: 3 unread");
using IDisposable selections = icon.ObserveSelections().Subscribe(
    selection => Console.WriteLine($"Open the main window near {selection.Position}."),
    error => Console.Error.WriteLine(error.Message));
using IDisposable shown = icon.ObserveShown().Subscribe(
    isShown => Console.WriteLine(isShown ? "The taskbar has the icon." : "The icon is not on the taskbar."),
    error => Console.Error.WriteLine(error.Message));

icon.Show();
Console.ReadLine(); // The icon stays until it is disposed.
```

Rules:

- You can call every member on every thread.
- `Show()` is a request. The icon appears when a taskbar accepts it, and again after Explorer restarted. `IsShown` is usually still false when `Show()` returns.
- Dispose the icon before the process ends. Otherwise its picture stays until the pointer moves over it.
- The instance copies each icon that you pass, so you can dispose yours immediately.
- New icons are in the overflow area of the taskbar. `IsShown` is also true there. Only the user can move the icon out of this area.
- With a GUID, Windows remembers the choice of the user. Use one GUID for one icon at a time, also across processes. A second icon with the same GUID can remove the first one. Windows ties the GUID to the path of the program, and refuses the icon after the file was moved, unless both files are signed by the same company.
- Windows shows the first 127 characters of a tooltip. A longer text is cut. `NotificationIcon.MaximumToolTipLength` has this number.
- Call `ReturnFocus()` when the user cancelled a window or a menu that the icon opened. A user of the keyboard can then continue on the taskbar.

## Events of the icon

`ObserveEvents()` reports everything that the user does with the icon and its balloons. Each `NotificationIconEvent` has a `Kind` and a `Position` on the screen. The position has no meaning for balloons.

| `NotificationIconEventKind` | Meaning |
| --- | --- |
| `Select` | The user selected the icon with the mouse. |
| `KeySelect` | The user selected the icon with the SPACE or ENTER key. |
| `DoubleClick` | The user double-clicked the icon with the primary mouse button. `Select` comes first. |
| `MiddleClick` | The user clicked the icon with the middle mouse button. |
| `ContextMenu` | The user asked for the context menu with the mouse or the keyboard. |
| `PopupOpen`, `PopupClose` | The pointer rests on an icon without a tooltip, or left it. |
| `BalloonShown` | Windows shows the balloon. |
| `BalloonClicked` | The user clicked the balloon. |
| `BalloonTimedOut` | The balloon disappeared because its time was over. |
| `BalloonHidden` | The balloon disappeared for another reason, for example because you removed it, or Windows did not show it during quiet time. |

`ObserveSelections()` has the events `Select` and `KeySelect`. `ObserveContextMenuRequests()` has the event `ContextMenu`.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using ReactiveUI.Primitives;

public static class PopupSample
{
    // Shows your own window in place of the tooltip.
    public static IDisposable Attach(NotificationIcon icon, Action<int, int> open, Action close)
    {
        icon.SetToolTip(string.Empty);
        return icon.ObserveEvents().Subscribe(
            action =>
            {
                if (action.Kind == NotificationIconEventKind.PopupOpen)
                {
                    open(action.Position.X, action.Position.Y);
                }
                else if (action.Kind == NotificationIconEventKind.PopupClose)
                {
                    close();
                }
            },
            error => Console.Error.WriteLine(error.Message));
    }
}
```

Rules:

- Subscribing does not show the icon. You get the events from the subscription on.
- The events arrive on [another thread](#threads) than the one of your user interface.
- A double-click also selects the icon. So do not use both for different actions.
- `PopupOpen` and `PopupClose` need an empty tooltip. This is also the first state of an icon.

## Balloons

A balloon is a short message at the notification icon. Windows 10 and later show it as a banner.

| API | Purpose |
| --- | --- |
| `icon.ShowBalloon(balloon)`, `icon.HideBalloon()` | Show a balloon, or remove it. |
| `new NotificationBalloon(title, text)` | Describe a balloon with its `Title` and its `Text`. |
| `Icon` | The `NotificationBalloonIcon`: `None`, `Information`, `Warning`, `Error`, or `Custom`. |
| `CustomIcon` | The icon for `Custom`. Without it, the balloon shows the notification icon. |
| `IsLargeIcon` | Show the large size of the icon. |
| `IsSilent` | Show the balloon without a sound. |
| `IsRealTime` | Drop the balloon when Windows cannot show it immediately. Use it for information that is soon out of date. |
| `RespectsQuietTime` | Do not show the balloon during quiet time, which is the first hour after a user signed in for the first time or after an upgrade of Windows. The initial value is true. |

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;

using Bitmap picture = new("mail.png");
using SafeIconHandle mailIcon = new(picture);
using NotificationIcon icon = new(mailIcon);

using IDisposable balloonClicks = icon.ObserveEvents()
    .Where(action => action.Kind == NotificationIconEventKind.BalloonClicked)
    .Subscribe(
        _ => Console.WriteLine("Open the message."),
        error => Console.Error.WriteLine(error.Message));

icon.Show();
icon.ShowBalloon(new("Mail", "You have a new message.") { Icon = NotificationBalloonIcon.Information });
Console.ReadLine();
```

Rules:

- The text is required. The title can be empty, but Windows then shows no icon in the balloon.
- Windows shows the first 63 characters of a title and the first 255 characters of a text. A longer text is cut. `NotificationBalloon.MaximumTitleLength` and `MaximumTextLength` have these numbers.
- Windows shows one balloon at a time and queues the others.
- When the taskbar does not have the icon yet, the last balloon waits for it. A balloon with `IsRealTime` does not wait. `Hide()` and `HideBalloon()` also drop a balloon that waits.
- A custom icon has the size of a small icon of Windows, or of a normal one when `IsLargeIcon` is true. On a display without scaling, these are 16 x 16 and 32 x 32 pixels.

## A menu for the icon

`SetMenu(...)` gives the icon a simple menu that needs no window and no user interface framework. An application with Windows Forms or WPF can show [its own menu](#your-own-menu) in its place.

| API | Purpose |
| --- | --- |
| `icon.SetMenu(items)` | Set the items from top to bottom. An empty list removes the menu. |
| `icon.ObserveMenuSelections()` | Observe the items that the user chooses. |
| `new NotificationMenuItem(text)` | Create an item with its `Text`. An ampersand marks the access key, and two ampersands show one. |
| `IsEnabled`, `IsChecked` | Whether the user can choose the item, which is true at first, and whether it has a check mark. |
| `NotificationMenuItem.Separator` | A line between groups of items. You can use it more than once. |

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;

using Bitmap picture = new("sync.png");
using SafeIconHandle syncIcon = new(picture);
using NotificationIcon icon = new(syncIcon);
using ManualResetEventSlim exitRequested = new();

NotificationMenuItem paused = new("&Pause");
NotificationMenuItem exit = new("E&xit");
icon.SetMenu([paused, NotificationMenuItem.Separator, exit]);
using IDisposable choices = icon.ObserveMenuSelections().Subscribe(
    item =>
    {
        if (item == exit)
        {
            exitRequested.Set();
        }
        else
        {
            item.IsChecked = !item.IsChecked; // Visible when the menu opens again.
        }
    },
    error => Console.Error.WriteLine(error.Message));

icon.Show();
exitRequested.Wait();
```

Rules:

- The list is copied. The properties of the items are read when the menu opens. So you can change `IsEnabled` and `IsChecked` in an observer of `ObserveContextMenuRequests()`, which runs before the menu opens.
- The menu runs on the background thread of the shared message window, with its own message loop. While it is open, all other streams of the library still deliver their events. Only the message that opened the menu waits. An observer of `SharedMessageWindow.ObserveWindowMessages()` that subscribed after the icon can get this message after the menu closed.
- A request for the menu while it is open is reported, but opens no second menu.
- `Hide()` and `Dispose()` also close an open menu.
- When the user closes the menu with ESC, the taskbar gets the focus back. After a click on another window, that window keeps the focus.

## Your own menu

An application with a user interface framework can open a menu of this framework at the icon.

| API | Purpose |
| --- | --- |
| `icon.ObserveContextMenuRequests()` | Observe when the user asks for the menu with the mouse or the keyboard. |
| `NotificationIconEvent.Position` | The place on the screen for the menu, in physical pixels. |

Subscribe to the requests, go to the thread of your user interface, and open your menu there. Do not call `SetMenu(...)` then. This form shows a `ContextMenuStrip`:

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;

internal sealed class MainForm : Form
{
    private readonly NotificationIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private IDisposable? _menuRequests;

    public MainForm(NotificationIcon icon)
    {
        _icon = icon;
        _menu.Items.Add("&Open", null, (_, _) => Activate());
        _menu.Items.Add("E&xit", null, (_, _) => Close());
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        SynchronizationContextSequencer uiThread = new(SynchronizationContext.Current!);
        _menuRequests = _icon.ObserveContextMenuRequests().ObserveOn(uiThread).Subscribe(
            request =>
            {
                User32Api.SetForegroundWindow(_menu.Handle); // Otherwise a click outside does not close the menu.
                _menu.Show(request.Position.X, request.Position.Y);
            },
            error => MessageBox.Show(error.Message));
        _icon.Show();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _menuRequests?.Dispose();
        base.OnFormClosed(e);
    }
}
```

Rules:

- Your menu runs on your thread, and nothing of the library waits for it.
- With WPF, call `User32Api.SetForegroundWindow(...)` with the handle of one of your windows in the same place. Then set `IsOpen` of a `ContextMenu` with the placement `MousePoint`.

## Can the user see a notification?

`UserNotificationMonitor` reports the Windows notification availability state. Treat it as a hint when deciding when to notify; it does not guarantee delivery or visibility. Use it to wait with a balloon while a presentation or a full-screen game runs, or while the computer is locked.

| API | Purpose |
| --- | --- |
| `UserNotificationMonitor.GetState()` | Read the current `UserNotificationState`. |
| `UserNotificationMonitor.ObserveState()`, `ObserveState(interval)` | Observe the state. The stream starts with the current one. |
| `UserNotificationMonitor.DefaultInterval` | The time between two readings of `ObserveState()`, which is five seconds. |

| `UserNotificationState` | Meaning |
| --- | --- |
| `AcceptsNotifications` | The user accepts notifications. |
| `NotPresent` | A screen saver runs, the computer is locked, or another user is active. |
| `Busy` | A full-screen application runs, or the presentation settings are on. |
| `FullScreenDirect3D` | A full-screen Direct3D application runs in exclusive mode. |
| `PresentationMode` | The user turned on the presentation settings, which block notifications. |
| `QuietTime` | It is the first hour after a user signed in for the first time or after an upgrade of Windows. Show only critical notifications. |
| `AppInForeground` | An application from the Microsoft Store runs. |
| `Unknown` | Windows did not report a state. |

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;

using Bitmap picture = new("build.png");
using SafeIconHandle buildIcon = new(picture);
using NotificationIcon icon = new(buildIcon);
icon.Show();

using IDisposable states = UserNotificationMonitor.ObserveState().Subscribe(
    state => Console.WriteLine($"The user state is {state}."),
    error => Console.Error.WriteLine(error.Message));

while (Console.ReadLine() is { Length: > 0 } message)
{
    if (UserNotificationMonitor.GetState() == UserNotificationState.AcceptsNotifications)
    {
        icon.ShowBalloon(new("Build", message));
    }
}
```

Rules:

- You need no window, no STA thread, and no message loop.
- Only changes follow the first state. Windows reports a locked session and the presentation settings at once. It does not report a full-screen application. So the state is also read after each interval.
- The interval is at least one millisecond and at most about 49 days.
- Do Not Disturb and Focus Assist are not part of the state. Windows itself decides whether it then shows your balloon.

## Ask for attention

`WindowAttention` flashes the taskbar button and the title bar of a window, for example when a long task ended. It does not activate the window, so the user can finish the current work first.

| API | Purpose |
| --- | --- |
| `WindowAttention.Request(handle)`, `Request(handle, parts)` | Flash until the user activates the window. Dispose the result to stop earlier. |
| `WindowAttention.Flash(handle, parts, count, interval)` | Flash a number of times. `TimeSpan.Zero` as the interval uses the blink rate of the cursor. |
| `WindowAttention.Stop(handle)` | Stop all flashing of the window, and remove the highlight of its taskbar button. |
| `WindowFlashParts` | What flashes: `Caption`, `TaskbarButton`, or `All`, which is both. `Request(handle)` uses `All`. `None` is not valid. |

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;

internal sealed class BuildForm : Form
{
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        IntPtr window = Handle; // The Handle property throws an exception after the form was closed.

        await Task.Delay(TimeSpan.FromSeconds(10)); // The first step.
        WindowAttention.Flash(window, WindowFlashParts.TaskbarButton, count: 3, TimeSpan.Zero);

        await Task.Delay(TimeSpan.FromSeconds(30)); // The long task.
        if (!ContainsFocus)
        {
            WindowAttention.Request(window);
        }
    }
}
```

Rules:

- Pass the handle of a top-level window. For a WPF window, it is `new WindowInteropHelper(window).Handle`, which exists after the window was shown.
- You do not have to dispose the result of `Request(...)`. Dispose it when the reason is gone before the user activated the window.
- After `Flash(...)`, the taskbar button can stay highlighted until the user activates the window or you call `Stop(...)`.
- You can call the methods on every thread. They need no message loop.
- Windows reports no errors, so a wrong handle has no effect.

## Dock a window to a screen edge

`DockToEdge(...)` makes a form or a WPF window an app bar, such as a status bar or a launcher. Windows reserves its area like the area of the taskbar, so maximized windows do not cover it. The members are in `AppBarExtensions`.

| API | Purpose |
| --- | --- |
| `form.DockToEdge(edge, thickness)`, `window.DockToEdge(edge, thickness)` | Dock the window while there is a subscription, and observe its placement. |
| `AppBarEdges` | The screen edge: `Left`, `Top`, `Right`, or `Bottom`. The type is in `CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums`. |
| `AppBarPlacement.Bounds` | The bounds of the window in physical pixels. |
| `AppBarPlacement.IsFullScreenAppOpen` | Whether another application uses the complete display, so that the window is behind it. |

A form at the top edge:

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using ReactiveUI.Primitives;

internal sealed class StatusBarForm : Form
{
    private const int HeightAt100Percent = 32;
    private IDisposable? _docking;

    public StatusBarForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _docking = this.DockToEdge(AppBarEdges.Top, LogicalToDeviceUnits(HeightAt100Percent)).Subscribe(
            placement => Text = $"{placement.Bounds}, full screen: {placement.IsFullScreenAppOpen}",
            error => MessageBox.Show(error.Message));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _docking?.Dispose();
        base.OnFormClosed(e);
    }
}
```

A WPF window at the left edge:

```csharp
using System.Windows;
using System.Windows.Media;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using ReactiveUI.Primitives;

internal sealed class LauncherWindow : Window
{
    private const double WidthAt100Percent = 72;
    private IDisposable? _docking;

    public LauncherWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        int width = (int)Math.Round(WidthAt100Percent * VisualTreeHelper.GetDpi(this).DpiScaleX);
        _docking = this.DockToEdge(AppBarEdges.Left, width).Subscribe(
            placement => Title = $"{placement.Bounds}",
            error => MessageBox.Show(error.Message));
    }

    protected override void OnClosed(EventArgs e)
    {
        _docking?.Dispose();
        base.OnClosed(e);
    }
}
```

Rules:

- Subscribe and dispose on the thread of the window, which needs a message loop. For a WPF window, subscribe in the event `SourceInitialized` or later.
- The subscription registers the window, moves it to the edge of its display, and sends the placement at once.
- Disposing the subscription or closing the window gives the area back. The window then keeps its last bounds. Do one of the two before the process ends. Otherwise the area can stay reserved without a window.
- The thickness is the height at the top or bottom edge, and the width at the left or right edge, in physical pixels. After a change of the DPI, dispose the subscription and subscribe again with a new thickness.
- The stream sends a new placement when the taskbar, another app bar, or the display changed, when Explorer restarted, and when a full-screen application opens or closes. The window goes behind a full-screen application and comes back afterwards.
- Set `TopMost` of the form or `Topmost` of the WPF window. Windows can otherwise leave the window behind the windows that overlap it after the full-screen application closed.
- You can dock a window once. A second subscription ends with an `InvalidOperationException`.
- The stream completes when the handle of the window is destroyed. A form that creates its handle again needs a new subscription.

## Threads

| Source | Thread of the observer |
| --- | --- |
| `ObserveEvents()`, `ObserveSelections()`, `ObserveContextMenuRequests()`, `ObserveMenuSelections()` | The background thread of the shared message window. |
| `NotificationIcon.ObserveShown()` | The first value arrives on the thread that subscribes. Later values arrive on a thread pool thread, or on the thread that calls `Hide()` or `Dispose()`. When the shared message window ends, the value arrives on the thread of this window. |
| `UserNotificationMonitor.ObserveState()` | The first state arrives on the thread that subscribes. Later states arrive one at a time on a thread pool thread or on the background thread of the shared message window. |
| `DockToEdge(...)` | The UI thread of the window. The first placement arrives while `Subscribe` runs. |

- Return quickly from an observer on the thread of the shared message window, because all streams that use this window wait for you.
- [Threads](observables.md#threads) shows how `ObserveOn` moves the values to the UI thread.

## Errors

| Member | On a failure |
| --- | --- |
| `new NotificationIcon(...)`, `SetIcon(...)`, `ShowBalloon(...)` | Throw an `ArgumentException` when Windows cannot copy the icon. The constructor also throws it for an empty GUID. |
| `SetMenu(...)` | Throws an `ArgumentException` when an item is null. |
| Methods of a disposed `NotificationIcon` | Throw an `ObjectDisposedException`. The streams complete. |
| `ObserveEvents()`, `ObserveSelections()`, `ObserveContextMenuRequests()`, `ObserveMenuSelections()` | End with a `Win32Exception` when Windows cannot create the shared message window. Subscribe again and call `Show()` to try it once more. |
| `new NotificationBalloon(...)`, `new NotificationMenuItem(...)` | Throw an `ArgumentException` when the text is empty. |
| `UserNotificationMonitor.GetState()` | Returns `Unknown`. It does not throw. |
| `UserNotificationMonitor.ObserveState(...)` | Throws an `ArgumentOutOfRangeException` for an interval that is not valid. The stream ends with a `Win32Exception` when Windows cannot create the shared message window. |
| `WindowAttention.Request(...)`, `Flash(...)` | Throw an `ArgumentOutOfRangeException` without a valid part. `Flash(...)` also throws it for a count below one, and for an interval that is negative or longer than 4294967295 milliseconds. |
| `DockToEdge(...)` | Throws an `ArgumentOutOfRangeException` for an unknown edge or a thickness below one. The stream ends with an `InvalidOperationException` when the window is docked already, when there is no taskbar, or when a WPF window has no handle yet. |

A null argument throws an `ArgumentNullException`.

A taskbar that does not accept the icon is not an error. `IsShown` stays false, and the icon waits for the next start of the taskbar.

When your observer throws, your subscription ends, and the exception is [logged](#log-events) and passed to your `OnError` handler. `ObserveSelections()` and `ObserveContextMenuRequests()` contain an operator, so your `OnError` handler does not always get it. An exception in the observer of `DockToEdge(...)` also gives the area back. See [Exceptions in your observer](observables.md#exceptions-in-your-observer).

## Log events

[Logging](observables.md#logging) shows how you receive this entry.

| Event id | Level | Meaning |
| --- | --- | --- |
| 2300 | Error | An observer of one of these streams threw an exception, or did not handle an error of its stream. |

## Limits

- A Windows service has no taskbar. The icon is then never shown, and nothing throws for this reason. `DockToEdge(...)` ends with an `InvalidOperationException`.
- An application cannot decide that its icon is always visible. Only the user can.
- `AppInForeground` needs Windows 8 or later.
