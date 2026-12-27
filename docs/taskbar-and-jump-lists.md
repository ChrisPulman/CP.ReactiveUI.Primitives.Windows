<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Taskbar and jump lists

This guide shows how you use the taskbar button of a window, follow the taskbar, group windows, and fill the jump list. Everything is in the namespace `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Package and application setup](#package-and-application-setup)
- [Taskbar button of a window](#taskbar-button-of-a-window)
- [Thumbnail buttons](#thumbnail-buttons)
- [Progress of a stream](#progress-of-a-stream)
- [Position of the taskbar](#position-of-the-taskbar)
- [Application identity](#application-identity)
- [Jump list](#jump-list)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

[Notifications, window attention and app bars](notifications-and-app-bars.md) describes the notification icon, a flashing taskbar button, and a window that is docked like the taskbar.


## Package and application setup

Install the desktop package in your application:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

Use a Windows target framework supported by the package. Enable `<UseWindowsForms>true</UseWindowsForms>` for the form examples, or `<UseWPF>true</UseWPF>` for the WPF examples. The C# examples use implicit `System` usings and modern C# syntax. Supply your own image files where an example loads an icon.

For an application using System.Reactive, install `CP.ReactiveUI.Primitives.Windows.Reactive` instead. Replace the desktop namespace prefix with `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop` and use `System.Reactive.Linq` for observable operators and `Subscribe` overloads. Native types such as `SafeIconHandle` retain the `CP.ReactiveUI.Primitives.Windows.Native` namespace.

## Taskbar button of a window

`TaskbarButton` shows the state of a window on its taskbar button. Use it for a long operation, for a state such as "recording", and for commands such as "play" that the user needs while the window is not visible.

| API | Purpose |
| --- | --- |
| `form.CreateTaskbarButton()`, `window.CreateTaskbarButton()` | Create the controller for a form or a WPF window. The members are in `TaskbarButtonFormsExtensions` and `TaskbarButtonWindowsExtensions`. |
| `TaskbarButton.Create(handle, messages)` | Create the controller for a window of another framework. |
| `SetProgress(value)`, `SetProgress(state, value)`, `ClearProgress()` | Show a completed part from 0 to 1, or remove the progress. |
| `TaskbarProgressState` | `Normal` is a green bar. `Paused` is a yellow bar, because the work waits. `Error` is a red bar, because the work failed. `Indeterminate` is an animation without a value. `None` shows no progress. |
| `SetOverlayIcon(icon, description)`, `ClearOverlayIcon()` | Show a small icon over the taskbar button, or remove it. The description is for screen readers. |
| `SetThumbnailButtons(buttons)`, `ObserveThumbnailButtonClicks()` | Show buttons below the thumbnail, and observe the clicks. See [Thumbnail buttons](#thumbnail-buttons). |
| `SetThumbnailToolTip(text)` | Set the tooltip of the thumbnail. Null shows the title of the window. |
| `SetThumbnailClip(clip)`, `ClearThumbnailClip()` | Show only a part of the window in the thumbnail, or the whole window again. The part is in client coordinates. |
| `Dispose()` | Remove everything that you set, and complete the clicks. |

```csharp
using System.Drawing;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

public sealed class BackupForm : Form
{
    private readonly TaskbarButton _taskbar;

    public BackupForm() => _taskbar = this.CreateTaskbarButton();

    public void Report(int finished, int total, bool isWaiting)
    {
        if (total <= 0)
        {
            _taskbar.SetProgress(TaskbarProgressState.Indeterminate, 0);
            _taskbar.SetThumbnailToolTip("Preparing the backup");
            return;
        }

        _taskbar.SetProgress(isWaiting ? TaskbarProgressState.Paused : TaskbarProgressState.Normal, (double)finished / total);
        _taskbar.SetThumbnailToolTip($"{finished} of {total} files");
    }

    public void ReportFailure(string iconFile)
    {
        using Bitmap picture = new(iconFile); // 16 x 16 pixels
        using SafeIconHandle icon = new(picture);
        _taskbar.SetProgress(TaskbarProgressState.Error, 1);
        _taskbar.SetOverlayIcon(icon, "The backup failed");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _taskbar.Dispose();
        }

        base.Dispose(disposing);
    }
}
```

Rules:

- Create one controller for each window. You can do it before the window has a handle.
- Create and dispose the controller on the thread of the window. Dispose it before the window closes. You can call the other methods on every thread.
- The controller keeps your settings. It sends them again when Windows creates the taskbar button, when Explorer starts again, and when a form creates its handle again.
- The methods return false when Windows did not accept the setting yet. This is normal before the window is visible. You do not need to repeat the call.
- A value outside the range from 0 to 1 is limited, and `double.NaN` counts as 0. The value has no meaning for `None` and `Indeterminate`.
- The controller copies each icon, so you can dispose yours immediately. On a display without scaling, the small icon has 16 x 16 pixels.
- The window must be a top-level window of your process, and it needs a message loop. The window of a console belongs to another process, so a console application cannot use the class.
- `TaskbarButton.Create(handle, messages)` needs the messages of your window procedure as `IObservable<WindowMessageInfo>`. The handle can be zero while the window does not exist. The controller then takes the window from the first message. The end of the stream means that the window is gone.
- When the taskbar groups windows, it shows one progress: an error first, then a pause, then normal progress, then an animation. It shows the small icon that was set last.

## Thumbnail buttons

Windows shows a thumbnail of the window when the pointer rests on the taskbar button. You can put up to seven buttons below it.

| API | Purpose |
| --- | --- |
| `SetThumbnailButtons(buttons)` | Set the buttons from left to right. An empty list hides them all. |
| `ObserveThumbnailButtonClicks()` | Observe the position of each button that the user clicks. The first button has the position zero. |
| `new ThumbnailButton(icon, toolTip)` | Describe a button with its `Icon` and its `ToolTip`, which screen readers read too. |
| `IsEnabled` | Whether the user can click the button. The initial value is true. |
| `IsHidden` | Whether the button is hidden. |
| `ClosesThumbnail` | Whether a click closes the thumbnail. |
| `HasNoBackground` | Whether Windows draws only the icon, without a border. |
| `TaskbarButton.MaximumThumbnailButtons`, `ThumbnailButton.MaximumToolTipLength` | The limits: 7 buttons, and 259 characters for a tooltip. A longer tooltip is cut. |

```csharp
using System.Drawing;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;

public sealed class PlayerForm : Form
{
    private readonly TaskbarButton _taskbar;
    private readonly IDisposable _clicks;

    public PlayerForm(string playingIcon, string pauseIcon, string nextIcon)
    {
        _taskbar = this.CreateTaskbarButton();
        using SafeIconHandle playing = LoadIcon(playingIcon, 16);
        using SafeIconHandle pause = LoadIcon(pauseIcon, 32);
        using SafeIconHandle next = LoadIcon(nextIcon, 32);
        _taskbar.SetOverlayIcon(playing, "Playing");
        _taskbar.SetThumbnailButtons([new(pause, "Pause") { ClosesThumbnail = true }, new(next, "Next")]);
        _clicks = _taskbar.ObserveThumbnailButtonClicks().Subscribe(
            position => Text = position == 0 ? "Pause" : "Next",
            error => Console.Error.WriteLine(error.Message));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clicks.Dispose();
            _taskbar.Dispose();
        }

        base.Dispose(disposing);
    }

    private static SafeIconHandle LoadIcon(string file, int size)
    {
        using Icon icon = new(file, size, size);
        return NativeIconMethods.CopyIcon(icon.Handle);
    }
}
```

Rules:

- A later call of `SetThumbnailButtons(...)` can change the number and the order of the buttons.
- The controller copies the icons. On a display without scaling, they have 32 x 32 pixels.
- Windows shows fewer buttons when there is no space.
- Do not use `TaskbarItemInfo` of WPF for the same window, because Windows accepts the thumbnail buttons of only one of them.
- In an elevated process, the window then accepts `WM_COMMAND` from every process on the desktop, because Explorer sends the clicks this way. Such a process can also start the menu items and native buttons of this window, so ask the user before a dangerous command. The window accepts the message until it closes, also after the disposal of the controller.

## Progress of a stream

These operators show the progress of a stream until it ends. They are in `TaskbarProgressExtensions`.

| API | Purpose |
| --- | --- |
| `source.ShowOnTaskbar(button)` | Show a stream of numbers from 0 to 1 as progress. |
| `source.ShowActivityOnTaskbar(button)` | Show an animation for a stream of any type, for work without a known length. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

public static class CopySample
{
    public static IDisposable Copy(IReadOnlyList<string> files, string folder, TaskbarButton button)
    {
        Signal<double> progress = new();
        IDisposable subscription = progress.ShowOnTaskbar(button).Subscribe(
            part => Console.WriteLine($"{part:P0}"),
            error => Console.Error.WriteLine(error.Message));
        _ = Task.Run(() =>
        {
            try
            {
                for (int index = 0; index < files.Count; index++)
                {
                    File.Copy(files[index], Path.Combine(folder, Path.GetFileName(files[index])), overwrite: true);
                    progress.OnNext((index + 1.0) / files.Count);
                }

                progress.OnCompleted();
            }
            catch (Exception exception)
            {
                progress.OnError(exception);
            }
        });
        return subscription;
    }
}
```

Rules:

- The values, the error, and the completion go to your observer unchanged, on the thread of the source. You need no `ObserveOn` for the taskbar.
- The progress starts at zero with the subscription. Each subscription starts the source once.
- The progress disappears when the stream completes or you dispose the subscription.
- After an error, a red bar stays until the next progress or `ClearProgress()`, so the user can see it.
- When two streams use one button, the last value counts.
- The work continues when you dispose the taskbar button.

## Position of the taskbar

`TaskbarMonitor` tells where the taskbar is and whether it hides itself. Use it to place a small window next to the notification area.

| API | Purpose |
| --- | --- |
| `TaskbarMonitor.GetSnapshot()` | Read the current state as a `TaskbarSnapshot`. |
| `TaskbarMonitor.ObserveChanges()` | Observe the state. The stream starts with the current one. |
| `TaskbarMonitor.ObserveCreated()` | Observe each time Explorer creates the taskbar, for example after Explorer started again. |
| `TaskbarSnapshot.IsPresent` | Whether there is a taskbar. |
| `TaskbarSnapshot.Edge`, `Bounds` | The screen edge as an `AppBarEdges` value, and the bounds in physical pixels. Without a taskbar, the bounds are empty and the edge has no meaning. |
| `TaskbarSnapshot.IsAutoHide` | Whether the taskbar hides itself. The bounds are then those of the visible taskbar. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using ReactiveUI.Primitives;

public static class TaskbarSample
{
    public static void Run()
    {
        using IDisposable changes = TaskbarMonitor.ObserveChanges().Subscribe(
            taskbar => Console.WriteLine(taskbar.IsPresent ? $"{taskbar.Edge}, {taskbar.Bounds}, hides itself: {taskbar.IsAutoHide}" : "No taskbar"),
            error => Console.Error.WriteLine(error.Message));
        using IDisposable created = TaskbarMonitor.ObserveCreated().Subscribe(
            _ => Console.WriteLine("Explorer created the taskbar again."),
            error => Console.Error.WriteLine(error.Message));
        Console.ReadLine();
    }
}
```

Rules:

- You need no window and no message loop.
- Only different states follow the first one. `ObserveCreated()` has no first value.
- `IsPresent` is false for a moment while Explorer starts again.
- After `ObserveCreated()`, register app bars again that you registered with `Shell32Api.RegisterAppBar(...)`. `TaskbarButton`, [`NotificationIcon`](notifications-and-app-bars.md#notification-icon), and [`DockToEdge(...)`](notifications-and-app-bars.md#dock-a-window-to-a-screen-edge) do it themselves. Windows can also send this message when the scaling of the primary display changes.
- To place a window next to your own notification icon, use `NotificationIcon.TryGetBounds(...)`.

## Application identity

The Application User Model ID decides which windows the taskbar puts into one group, which jump list they have, and which application the user pins. Use `AppUserModelId` when an application has several processes, or when one process shows several products.

| API | Purpose |
| --- | --- |
| `AppUserModelId.SetForProcess(id)`, `GetForProcess()` | Set or read the ID of your process. The result is null when the process did not set one. Windows then derives the ID from the program file. |
| `AppUserModelId.SetForWindow(handle, identity)` | Give a window its own ID and relaunch information. Dispose the result to remove them. |
| `AppUserModelId.GetForWindow(handle)` | Read the ID of a window. The result is null when the window has none of its own and uses the one of its process. |
| `AppUserModelId.MaximumLength` | The largest number of characters of an ID, which is 128. |
| `new WindowAppIdentity(id)` | Describe the identity of a window with its `ApplicationId`. |
| `RelaunchCommand`, `RelaunchDisplayName` | The command line that a click on the pinned window starts, and the name of the pinned window. The name is text or a resource such as `@C:\App\App.exe,-101`. |
| `RelaunchIcon` | The icon of the pinned window, such as `C:\App\App.exe,-128`. Windows uses it only with a relaunch command. |
| `PreventsPinning` | Whether the user cannot pin the window. Windows then ignores the relaunch information. |

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;

public static class IdentitySample
{
    [STAThread]
    public static void Main()
    {
        AppUserModelId.SetForProcess("Contoso.Studio.Desktop");

        Form player = new() { Text = "Player" };
        IDisposable? identity = null;
        player.HandleCreated += (_, _) => identity = AppUserModelId.SetForWindow(player.Handle, new("Contoso.Studio.Player")
        {
            RelaunchCommand = "\"C:\\Contoso\\Studio.exe\" /player",
            RelaunchDisplayName = "Studio Player",
            RelaunchIcon = "C:\\Contoso\\Studio.exe,-101",
        });
        player.HandleDestroyed += (_, _) => identity?.Dispose();
        Application.Run(player);
    }
}
```

Rules:

- Call `SetForProcess(...)` at the start, before the first window, jump list, and recent document. There is no way back to a process without an ID. Do not call it in a ClickOnce application, because ClickOnce sets its own ID.
- An ID has the form `Company.Product.SubProduct.Version`. It has at most 128 characters and no white space.
- The ID of a window has priority over the ID of the process. Set it before the window appears. Otherwise the taskbar shows the window in the wrong group for a moment.
- Set `RelaunchCommand` and `RelaunchDisplayName` together. Put quotation marks around a path that has spaces.
- Dispose the result of `SetForWindow(...)` before the window closes, because Windows otherwise does not release the memory. The disposal never throws.
- A later call for the same window replaces all values. The disposal of the earlier result then does nothing.
- You can call the methods on every thread.

## Jump list

The jump list opens with a right click on the taskbar button. `JumpList` fills it with tasks such as "New window", with your own categories, and with the documents that Windows collects.

| API | Purpose |
| --- | --- |
| `JumpList.Update(content)` | Replace the whole jump list. Without content, the list is empty. |
| `JumpList.Delete(id)` | Delete the jump list, so that the application has the standard list again. Null means the ID of your process. |
| `JumpList.AddRecentDocument(path)` | Add a file to the recent documents of the user and of your application. |
| `JumpListContent` | The content: `Categories` first, then `Documents`, and `Tasks` at the bottom. `ApplicationId` selects the list of another [identity](#application-identity). Without it, the list belongs to your process. |
| `JumpListDocuments` | The documents that Windows adds: `None`, `Frequent`, or `Recent`. |
| `new JumpListItem(title, arguments)`, `new JumpListItem(title, arguments, applicationPath)` | A command with its `Title`, `Arguments`, and `ApplicationPath`. The first one starts your own program. The arguments are one text, so build it with `CommandLineArguments.Join(...)` when a value can contain spaces. |
| `Description`, `WorkingDirectory` | The tooltip of the item, and the folder in which the program starts. |
| `IconPath`, `IconIndex` | The file with the icon, and the position of the icon in the file. A negative number is the resource identifier of the icon. Without a file, the item has the icon of the program. |
| `JumpListItem.Separator` | A line between groups of tasks. |
| `new JumpListCategory(title, items)` | A category of your own with its `Title` and its `Items`. The user can pin and remove the items. |
| `JumpListUpdate.RemovedItems` | The items of your content that the user removed since the last update. |
| `JumpListUpdate.AreCategoriesShown` | Whether Windows accepted all categories and the documents. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;

public static class JumpListSample
{
    // Returns the projects that are still in the list.
    public static List<string> Show(List<string> projects)
    {
        JumpListContent content = new() { Documents = JumpListDocuments.Recent };
        content.Tasks.Add(new("New window", "/new"));
        content.Tasks.Add(JumpListItem.Separator);
        content.Tasks.Add(new("Compose", "/compose") { Description = "Write a message" });
        content.Categories.Add(new("Projects", projects.ConvertAll(path => new JumpListItem(path, CommandLineArguments.Join("/open", path)))));

        JumpListUpdate update = JumpList.Update(content);
        foreach (JumpListItem removed in update.RemovedItems)
        {
            projects.Remove(removed.Title);
        }

        if (!update.AreCategoriesShown)
        {
            Console.WriteLine("Windows shows only the tasks.");
        }

        return projects;
    }

    // Call this when the user opens a file.
    public static void Remember(string path) => JumpList.AddRecentDocument(path);
}
```

Rules:

- You can call the methods on every thread. They need no window and no message loop. The user sees the list only for an application with a taskbar button or a pinned icon.
- An item starts a program with the arguments. Read the arguments at the start of the program. [Application lifecycle, power and console](application-lifecycle.md) shows how a second start gives them to the running instance.
- An application that runs with `dotnet App.dll` must pass its own program path, because its process is `dotnet`.
- The user can remove the items of your categories, but not the tasks. Windows refuses a category that still has a removed item. So `Update(...)` leaves such items out and returns them once in `RemovedItems`. Forget them until the user opens them again. An item counts as removed when it starts the same program with the same arguments.
- Give each category its own title. Each item of a category needs arguments, because Windows does not support an item without them. The separator is valid only between tasks.
- `AreCategoriesShown` is false when Windows refused a category, for example because the user turned off recent items. The tasks are set all the same. True does not mean that the user sees everything, because Windows shows only as many items as fit, and it does not report that it hides the documents.
- Windows shows a document only when your application is [registered for its file type](files-and-shell.md#register-your-application-for-file-types), and only while the user allows recent documents. `AddRecentDocument(...)` needs a full path, and does not report whether Windows shows the file.
- WPF has classes with similar names in `System.Windows.Shell`. A file that uses both namespaces needs an alias: `using JumpList = CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpList;`.

## Threads

| Source | Thread of the observer |
| --- | --- |
| `TaskbarButton.ObserveThumbnailButtonClicks()` | The UI thread of the window. |
| `ShowOnTaskbar(...)`, `ShowActivityOnTaskbar(...)` | The thread of the source. |
| `TaskbarMonitor.ObserveChanges()` | The first value arrives on the thread that subscribes. Later values and an error arrive on a thread pool thread, so a busy taskbar does not stop the other streams. |
| `TaskbarMonitor.ObserveCreated()` | The background thread of the shared message window. |

- Return quickly from an observer of `ObserveCreated()`, because all streams that use the shared message window wait for you.
- [Threads](observables.md#threads) shows how `ObserveOn` moves the values to the UI thread.

## Errors

| Member | On a failure |
| --- | --- |
| Methods of `TaskbarButton` | Return false when Windows did not accept the setting. They throw an `ObjectDisposedException` after the disposal. |
| `SetOverlayIcon(...)`, `SetThumbnailButtons(...)` | Throw an `ArgumentException` for an icon that Windows cannot copy. `SetThumbnailButtons(...)` also throws it for more than seven buttons and for a null button. |
| `CreateTaskbarButton()` | Throws an `ObjectDisposedException` for a form that was disposed. |
| `ObserveThumbnailButtonClicks()` | Completes when the controller is disposed or the window is gone. It ends with the error of the messages that you passed to `TaskbarButton.Create(...)`. |
| `TaskbarMonitor.GetSnapshot()` | Does not fail. `IsPresent` is false when there is no taskbar. |
| `TaskbarMonitor.ObserveChanges()`, `ObserveCreated()` | End with a `Win32Exception` when Windows cannot create the shared message window. |
| `AppUserModelId.SetForProcess(...)`, `new WindowAppIdentity(...)` | Throw an `ArgumentException` for an ID that is empty, too long, or has white space. `SetForProcess(...)` throws a `Win32Exception` when Windows refuses the ID. |
| `AppUserModelId.SetForWindow(...)`, `GetForWindow(...)` | Throw a `Win32Exception` when the window does not exist or Windows does not allow the access. `SetForWindow(...)` also throws it when Windows refuses a value. The window then has none of the values. It throws an `ArgumentException` when only one of `RelaunchCommand` and `RelaunchDisplayName` is set, and for a relaunch command with a null character. |
| `JumpList.Update(...)` | Throws a `Win32Exception` when Windows refuses the whole list or the tasks. The earlier list stays. Throws an `ArgumentException` for an ID that is not valid and for a null task or category. |
| `JumpList.Delete(...)` | Throws a `Win32Exception` when Windows cannot delete the list, and an `ArgumentException` for an ID that is not valid. A missing list is not an error. |
| `JumpList.AddRecentDocument(...)` | Throws an `ArgumentException` when the path is blank, contains a null character, or is not a full path. |
| `new JumpListItem(...)`, `new JumpListCategory(...)` | Throw an `ArgumentException` for an empty title or program path. `JumpListItem` also throws it for a text with a null character, and `JumpListCategory` for a null item, an item without arguments, and a separator. |

A null argument throws an `ArgumentNullException`.

When your observer throws, the result depends on the stream:

- `TaskbarMonitor` and `ObserveThumbnailButtonClicks()`: only your subscription ends, and the exception is [logged](#log-events) and passed to your `OnError` handler.
- `ShowOnTaskbar(...)` and `ShowActivityOnTaskbar(...)`: the subscription ends, the progress disappears, and the exception goes to the code that produced the value.

See [Exceptions in your observer](observables.md#exceptions-in-your-observer).

## Log events

[Logging](observables.md#logging) shows how you receive this entry.

| Event id | Level | Meaning |
| --- | --- | --- |
| 2300 | Error | An observer of `TaskbarMonitor` or of `ObserveThumbnailButtonClicks()` threw an exception, or did not handle an error of its stream. |

## Limits

- A service has no taskbar. The methods of `TaskbarButton` return false there, `TaskbarSnapshot.IsPresent` is false, and `JumpList.Update(...)` throws a `Win32Exception`.
- `TaskbarMonitor` describes only the taskbar of the primary display, because Windows has no documented function for the others.
- Windows shows no progress in a contrast theme.
- Windows does not show the small icon when the user selected small taskbar buttons.
