<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Notification area and taskbar recipes

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Notifications And App Bars](#notifications-and-app-bars)
- [Taskbar And Jump Lists](#taskbar-and-jump-lists)

## Notifications And App Bars

Show an icon with a menu and balloons in the notification area, ask for attention, and dock a window to an edge of the screen.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar` for window attention and app bars

| API | Purpose |
| --- | --- |
| `NotificationIcon` | An icon in the notification area with a tooltip, balloons, and a menu. It needs no window and no message loop. |
| `ObserveSelections()`, `ObserveMenuSelections()`, `ObserveEvents()` of the icon | Observe what the user does with the icon, its menu, and its balloon. |
| `UserNotificationMonitor.GetState()`, `ObserveState()` | Whether the user can see a notification at the moment, for example not during a presentation. |
| `WindowAttention.Request(handle)`, `Flash(...)`, `Stop(handle)` | Flash the window and its taskbar button. |
| `form.DockToEdge(edge, thickness)`, `window.DockToEdge(edge, thickness)` | Keep an edge of the screen for a window, like the taskbar does. |

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;

using Bitmap picture = new("mail.png"); // 32 x 32 pixels
using SafeIconHandle mailIcon = new(picture);
using NotificationIcon icon = new(mailIcon);

NotificationMenuItem open = new("Open");
NotificationMenuItem exit = new("Exit");
icon.SetToolTip("Mail: 3 unread");
icon.SetMenu([open, NotificationMenuItem.Separator, exit]);

using ManualResetEventSlim done = new();
using IDisposable menu = icon.ObserveMenuSelections().Subscribe(
    item =>
    {
        Console.WriteLine(item.Text);
        if (item == exit)
        {
            done.Set();
        }
    },
    error => Console.Error.WriteLine(error.Message));

icon.Show();
icon.ShowBalloon(new("Mail", "You have a new message.") { Icon = NotificationBalloonIcon.Information });
done.Wait(); // The icon stays until it is disposed.
```

Subscribe to `DockToEdge(...)` on the UI thread to dock a window. Windows then moves the maximized windows out of the way. Dispose the subscription to give the area back:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using ReactiveUI.Primitives;

IDisposable docked = myForm.DockToEdge(AppBarEdges.Top, thickness: 40).Subscribe(
    placement => Console.WriteLine($"{placement.Bounds}, full screen: {placement.IsFullScreenAppOpen}"),
    error => Console.Error.WriteLine(error.Message));

// Flash the taskbar button until the user activates the window.
IDisposable attention = WindowAttention.Request(myForm.Handle);
```

The [notification guide](notifications-and-app-bars.md) describes all events of the icon, your own menu, the content of a balloon, and app bars with Windows Forms and WPF.

## Taskbar And Jump Lists

Use the taskbar button of a window, follow the taskbar, and fill the jump list. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar`

| API | Purpose |
| --- | --- |
| `form.CreateTaskbarButton()`, `window.CreateTaskbarButton()` | Create a `TaskbarButton` for a form or a WPF window. |
| `SetProgress(...)`, `SetOverlayIcon(...)`, `SetThumbnailButtons(...)`, `ObserveThumbnailButtonClicks()` of the button | Show progress, a small icon, and up to seven buttons below the thumbnail of the window. In an elevated process, the window then accepts `WM_COMMAND` from every process on the desktop, so ask the user before a dangerous command. |
| `source.ShowOnTaskbar(button)`, `ShowActivityOnTaskbar(button)` | Show the progress of a stream until it ends. |
| `TaskbarMonitor.GetSnapshot()`, `ObserveChanges()`, `ObserveCreated()` | Read or observe the position of the taskbar and whether it hides itself, or observe each new start of Explorer. |
| `JumpList.Update(content)`, `Delete(id)`, `AddRecentDocument(path)` | Set the tasks, categories, and documents of the jump list. |
| `AppUserModelId.SetForProcess(id)`, `SetForWindow(...)` | Set the identity by which the taskbar groups windows. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;

// Call this at the start of the application, before its first window.
AppUserModelId.SetForProcess("Contoso.Studio.Desktop");

JumpListContent content = new() { Documents = JumpListDocuments.Recent };
content.Tasks.Add(new("New window", "/new"));
JumpList.Update(content);

// Create the button on the UI thread. You can change it on every thread.
TaskbarButton button = myForm.CreateTaskbarButton();
button.SetProgress(0.4);
button.SetProgress(TaskbarProgressState.Error, 1);

// Dispose the button on the UI thread, before the window closes.
button.Dispose();
```

The [taskbar guide](taskbar-and-jump-lists.md) describes thumbnail buttons, the progress of a stream, the identity of windows and processes, and your own categories of the jump list.
