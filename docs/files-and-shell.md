<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Files, folders and the shell

The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files` watches folders, copies and deletes files like Explorer, and works with the Recycle Bin, the standard folders of Windows, shortcuts, and file properties. File types and URI schemes are in `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations`, previews of files in `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons`, and the free space of a folder in `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Choose a NuGet package](#choose-a-nuget-package)
- [Watch folders](#watch-folders)
- [Wait for complete files](#wait-for-complete-files)
- [Copy, move, rename and delete files](#copy-move-rename-and-delete-files)
- [Recycle Bin](#recycle-bin)
- [Known folders](#known-folders)
- [Free space of a folder](#free-space-of-a-folder)
- [Changes in Explorer](#changes-in-explorer)
- [Shortcuts](#shortcuts)
- [File properties](#file-properties)
- [Previews of files](#previews-of-files)
- [Default application of a file type](#default-application-of-a-file-type)
- [Register your application for file types](#register-your-application-for-file-types)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

All features of this guide work on every thread and need no window and no message loop. The features for files, folders, and shortcuts also work in a service, except [`ShellChangeMonitor`](#changes-in-explorer), which receives changes only from Explorer. A service uses the folders, the Recycle Bin, and the file types of its own account.

## Choose a NuGet package

Install the desktop package in your Windows application:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

The examples use this package and `using ReactiveUI.Primitives;` for delegate subscriptions. For an application that uses System.Reactive, install `CP.ReactiveUI.Primitives.Windows.Reactive` instead, change the feature namespaces from `.Windows.Desktop` to `.Windows.Reactive.Desktop`, and replace `using ReactiveUI.Primitives;` with `using System;` and `using System.Reactive.Linq;`. Choose one desktop package per project. See [Install](getting-started.md#install) for target frameworks and application project settings.

Keep each subscription alive for as long as you need notifications, then dispose it. Console examples wait for Enter so that their subscriptions remain active. In a desktop application, keep the subscription with the view or service that owns the operation and marshal changes to the UI thread before updating controls.

For opening documents and URLs, selecting files, or working with taskbar buttons and jump lists, see the [feature index](README.md#find-a-c-example).

## Watch folders

`FileSystemMonitor.ObserveChanges(...)` reports changes in a folder. It adds three things to the `FileSystemWatcher` of .NET: several name patterns, a report when changes were lost, and a new start when a folder or its network drive is available again.

| API | Purpose |
| --- | --- |
| `FileSystemMonitor.ObserveChanges(directory)`, `ObserveChanges(directory, filter)` | Observe the files and folders directly in a folder, all of them or those that match one pattern. |
| `FileSystemMonitor.ObserveChanges(options)` | Observe a folder with your own `FileSystemMonitorOptions`. |
| `FileSystemMonitor.ObserveReadyFiles(...)` | Observe files that another program has finished writing. See [Wait for complete files](#wait-for-complete-files). |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

FileSystemMonitorOptions options = new FileSystemMonitorOptions(@"C:\Settings")
    .WithSubdirectories()
    .WithFilters("*.json", "*.xml");

using IDisposable changes = FileSystemMonitor.ObserveChanges(options).Subscribe(
    change =>
    {
        if (change.Kind == FileSystemChangeKind.Rescan)
        {
            Console.WriteLine("Changes were lost. Read the folder again.");
            return;
        }

        Console.WriteLine($"{change.Kind}: {change.FullPath}");
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

### Changes

| `FileSystemChangeKind` | Meaning |
| --- | --- |
| `Created` | A file or folder was created, or its old name did not match the patterns and its new name does. |
| `Changed` | The content or a watched attribute changed. |
| `Deleted` | A file or folder was deleted, or its old name matched the patterns and its new name does not. |
| `Renamed` | A file or folder was renamed. `PreviousFullPath` is the old path. |
| `Rescan` | Windows lost changes because too many came at once, or the folder is available again. Read the folder again. |
| `Unavailable` | The folder was deleted, or its computer is disconnected. The monitor tries again until it works. |

- `FullPath` of a `FileSystemChange` is the file or folder. For `Rescan` and `Unavailable` it is the watched folder.
- The stream has no first value and never completes. It reports the changes from the subscription on.
- One save of a file can cause several `Changed` reports. When a folder with files moves into the watched folder, Windows reports only the folder.
- `Unavailable` comes once for each outage, and `Rescan` follows when the monitor watches the folder again.
- When the watched folder itself is renamed, the monitor goes on watching it. The paths of the changes keep the old name.
- All observers of one returned stream share one watcher. An observer that joins later gets only the values from then on. Each call of the method returns a stream with its own watcher.

### Options

| Member of `FileSystemMonitorOptions` | Purpose |
| --- | --- |
| `new FileSystemMonitorOptions(directory)`, `Directory` | The watched folder. A relative path starts at the current directory, and `Directory` returns the full path. |
| `WithFilters(patterns)`, `Filters` | The patterns for the names. Without a pattern, every name matches. |
| `WithSubdirectories()`, `IncludesSubdirectories` | Also watch all subfolders. |
| `WithNotifyFilters(notifyFilters)`, `NotifyFilters` | The kinds of changes that Windows reports. The default is names, last write, and size. |
| `WithBufferSize(bytes)`, `BufferSize` | The size of the change buffer, from 4,096 to 65,536 bytes. The default is the largest size, which loses the fewest changes. |
| `WithRetryInterval(interval)`, `RetryInterval` | The time between two attempts to watch a folder that became unavailable. The default is 5 seconds. |

- The options never change. Each `With...` method returns a copy, so use its result.
- `WithFilters` replaces the earlier patterns. In a pattern, `*` stands for any characters and `?` for one character. Case is ignored, and `*.*` matches every name.
- A pattern is compared with the name of a file or folder without its path, so it must not contain a folder. Use `WithSubdirectories()` to watch subfolders.
- `NotifyFilters` is the enumeration `System.IO.NotifyFilters`. Without the names, new and deleted files are not reported.

## Wait for complete files

`FileSystemMonitor.ObserveReadyFiles(...)` reports the path of a file when no program is writing it any more. Use it to import files that another program puts into a folder.

| API | Purpose |
| --- | --- |
| `FileSystemMonitor.ObserveReadyFiles(directory, filter)` | Report files that did not change for half a second, also the files that are already there. |
| `FileSystemMonitor.ObserveReadyFiles(options, quietPeriod, existingFiles)` | The same with your own options and quiet period. `ExistingFiles.Include` reports the files that are already there, and `ExistingFiles.Ignore` leaves them out. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

// Import each complete CSV file, also the files that are already there.
using IDisposable import = FileSystemMonitor.ObserveReadyFiles(@"C:\Import", "*.csv").Subscribe(
    path => Console.WriteLine($"Complete: {path}"),
    error => Console.Error.WriteLine(error.Message));

// Report only new files in all subfolders, two seconds after the last change.
FileSystemMonitorOptions options = new FileSystemMonitorOptions(@"C:\Scans").WithSubdirectories().WithFilters("*.pdf", "*.tif");
using IDisposable scans = FileSystemMonitor.ObserveReadyFiles(options, TimeSpan.FromSeconds(2), ExistingFiles.Ignore).Subscribe(
    path => Console.WriteLine($"New scan: {path}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- A file is ready when it did not change for the quiet period and no program has it open for writing. The stream checks a file in use again after the quiet period, then after two, four, and more times of it, and at least every 30 seconds.
- To check a file, the stream opens it for a moment. Other programs cannot write to it during this time.
- Another program can open the file between the report and your code. So be ready for an `IOException` when you open it.
- Readiness describes the last quiet period and the write-access check; a producer that closes a file between batches can still write more later. For a durable import, agree on a completion marker or a final rename with the producer, and make processing safe to repeat.
- A file is reported again after it was written again, renamed, or deleted and created again. Empty files are reported like others. A file that you may not read is never reported.
- The stream handles lost changes itself: it reads the folder again. You do not get a `Rescan` here.
- With `ExistingFiles.Ignore`, `Subscribe` first reads the list of the files that are already there, on the thread that subscribes.
- With `WithSubdirectories()`, links to other folders are left out, because Windows does not report changes behind them. The folders of OneDrive work like all others.
- The stream always watches names, last write, and size, also when `WithNotifyFilters(...)` leaves them out.

## Copy, move, rename and delete files

`ShellFileOperationBuilder` uses the same engine as Explorer. It shows the progress and the usual questions, moves deleted files to the Recycle Bin, asks for administrator rights when a folder needs them, and lets the user undo the operation in Explorer.

| Member of `ShellFileOperationBuilder` | Purpose |
| --- | --- |
| `Copy(sourcePath, destinationDirectory)`, `Move(sourcePath, destinationDirectory)` | Copy or move a file or folder into an existing folder. A third argument gives it a new name. |
| `Rename(path, newName)` | Rename a file or folder. |
| `Delete(path)` | Delete a file or folder. |
| `WithDeleteMode(mode)` | Select what `Delete` does. |
| `WithoutUserInterface()` | Show no window at all, and stop at the first error. |
| `WithOptions(options)` | Select the dialogs and rules. |
| `WithOwner(ownerHandle)` | Set the window that owns the dialogs. |
| `Execute()` | Run the operation and wait for the result. |
| `Observe()` | Run the operation once for each subscription, and report the progress. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

ShellFileOperationResult deleted = new ShellFileOperationBuilder()
    .Delete(@"C:\Projects\Draft.docx")
    .WithoutUserInterface()
    .Execute();
Console.WriteLine(deleted.IsSuccess ? "Deleted" : "Not deleted");

using IDisposable backup = new ShellFileOperationBuilder()
    .Copy(@"C:\Projects\Report", @"D:\Backup")
    .Rename(@"D:\Backup\Old.log", "Older.log")
    .WithoutUserInterface()
    .Observe()
    .Subscribe(
        progress =>
        {
            if (progress.Kind == ShellFileOperationProgressKind.Completed && progress.Result is { } result)
            {
                Console.WriteLine(result.IsSuccess ? "Backup succeeded" : "Backup was incomplete");
                foreach (ShellFileItemResult item in result.Items)
                {
                    Console.WriteLine($"{item.Action}: {item.SourcePath}, success: {item.IsSuccess}, HRESULT: 0x{item.HResult:X8}");
                }
            }
            else
            {
                Console.WriteLine($"{progress.Kind}: {progress.Fraction:P0}");
            }
        },
        error => Console.Error.WriteLine(error.Message),
        () => Console.WriteLine("Operation finished"));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

### Actions

- One operation can contain several actions. All files and folders must exist when the operation starts, so an action cannot use the result of an earlier one.
- Each method returns the same builder. A builder can run more than once, but do not use it from two threads at the same time. Later changes of the builder have no effect on a stream that `Observe()` already returned.
- A new name must not contain a folder.
- Dispose the subscription of `Observe()` to cancel the operation. Finished files stay, and Windows can still complete the file that it is copying.
- A process that ends does not wait for the operation of `Observe()`. Wait until the stream ends, or use `Execute()`.

### Dialogs

- By default Windows shows its dialogs. Pass your window with `WithOwner(...)` and call `Execute()` on the UI thread. The dialogs then belong to your window, and your window still works.
- `WithoutUserInterface()` shows nothing, replaces files with the same name, and stops at the first error.
- In a process without a user, for example in a service, Windows never shows a dialog. It answers every question with Yes, so it also replaces files with the same name.

`WithOptions(...)` replaces the earlier options, also those of `WithoutUserInterface()`. So call it before `WithoutUserInterface()`, which keeps the other options. A new builder uses `NoConfirmCreateFolder`. Combine the `ShellFileOperationOptions`:

| Option | Effect |
| --- | --- |
| `None` | Use the Windows defaults with all dialogs. |
| `HideProgress` | Do not show the progress window. |
| `NoConfirmation` | Answer every question with Yes to All. Files in the destination are replaced. |
| `NoConfirmCreateFolder` | Create the folders that the operation needs without a question. |
| `NoErrorDialogs` | Do not show error messages. Without `StopOnFirstError`, Windows leaves out an item that fails. |
| `StopOnFirstError` | Stop at the first error. This works only together with `NoErrorDialogs`. |
| `ShowElevationPrompt` | Ask for administrator rights when they are needed, also when error messages are off. |
| `RenameOnCollision` | Give the item a new name when the destination already has one with that name. |
| `PreserveFileExtensions` | Keep the extension of the new name. This works only together with `RenameOnCollision`. |
| `KeepNewerFile` | Keep the newer file when both exist, without a question. |
| `PreferHardLink` | Create a hard link in place of a copy where possible. Both names then belong to the same file. |
| `NoRecursion` | Do not enter subfolders. |
| `NoConnectedItems` | Do not move connected items together, such as a web page and its folder. |
| `NoSecurityAttributes` | Do not copy the security attributes. |
| `KeepSecurityOnMove` | Keep the security attributes when an item moves to another drive. |

### Deleted files

| `ShellDeleteMode` | Effect |
| --- | --- |
| `RecycleOnly` | Move to the Recycle Bin. This is the default. When the drive has none, for example a network drive, the file stays and the operation stops. |
| `RecycleIfPossible` | Move to the Recycle Bin if the drive has one. Otherwise delete permanently. |
| `Permanent` | Delete permanently. The user cannot undo this. |

A file that is too large for the Recycle Bin is deleted permanently, also with `RecycleOnly`. Windows asks before, but not with `WithoutUserInterface()` or `NoConfirmation`. The `ResultPath` of the item is then `null`. Otherwise it is the path in the Recycle Bin.

### Results

- `ShellFileOperationResult` has `IsSuccess` (everything was done), `WasAborted` (the user, your application, or an error stopped at least one action), `HResult` (the native result of the whole operation; a negative value is a failure), and `Items`.
- Each `ShellFileItemResult` in `Items` has the `Action`, the `SourcePath`, the `ResultPath`, the `HResult`, and `IsSuccess`, which is also `false` for a skipped item. `ShellFileAction` is `Copy`, `Move`, `Rename`, or `Delete`. Items inside of copied folders can be in the list too.
- `ShellFileOperationProgress` has a `Kind`, which is a `ShellFileOperationProgressKind`: `Started`, `Progress`, `ItemCompleted` (`Item` has the result of one item), and at the end `Completed` (`Result` has the result of the operation). `Fraction` is the completed share of the work from 0 to 1, as Windows estimates it.
- The failure of a single file is in the result and is not an exception. A `Win32Exception` means that the operation did not start, for example because a file or the destination folder does not exist. Then nothing was changed.
- `Execute()` and `Observe()` throw an `InvalidOperationException` when the builder has no action.

## Recycle Bin

`RecycleBin` reports how many items are in the Recycle Bin of the current user, and empties it. Each drive has its own Recycle Bin.

| API | Purpose |
| --- | --- |
| `RecycleBin.GetInfo()`, `GetInfo(path)` | Read the `ItemCount` and the `TotalBytes` of all drives, or of the drive of a path. |
| `RecycleBin.ObserveInfo(interval)` | Observe the content of all drives. |
| `RecycleBin.Empty(options)`, `Empty(path, options, ownerHandle)` | Delete everything permanently, on all drives or on the drive of a path. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

RecycleBinInfo info = RecycleBin.GetInfo();
Console.WriteLine($"{info.ItemCount} items, {info.TotalBytes} bytes");

using IDisposable changes = RecycleBin.ObserveInfo(TimeSpan.FromSeconds(10)).Subscribe(
    current => Console.WriteLine($"{current.ItemCount} items"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to empty the Recycle Bin of drive C:.");
Console.ReadLine();

// Ask the user, and then delete everything on drive C:.
RecycleBin.Empty(@"C:\", RecycleBinEmptyOptions.NoSound, IntPtr.Zero);
```

- `RecycleBinEmptyOptions` is `None` (ask the user, show the progress, and play the sound), or a combination of `NoConfirmation`, `NoProgress`, and `NoSound`. `Silent` contains all three.
- `Empty(...)` does nothing when the Recycle Bin is already empty. It does not throw when the user cancels. It throws a `Win32Exception` when Windows did not delete everything.
- In a process without a user, for example in a service, `Empty(...)` needs `NoConfirmation`. Otherwise it throws an `InvalidOperationException`.
- When you pass a window as the owner, call `Empty(...)` on the thread of this window.
- Windows has no notification for the Recycle Bin, so `ObserveInfo(...)` reads it after each interval and reports only a different content. 5 to 30 seconds are enough.

## Known folders

`KnownFolderPaths` finds 42 standard folders of Windows, among them Downloads, Screenshots, Saved Games, and OneDrive, which `Environment.GetFolderPath` does not have. Do not build such paths from the user profile, because the user and OneDrive can move the folders.

| API | Purpose |
| --- | --- |
| `KnownFolderPaths.GetPath(folder)`, `GetPath(folder, options)` | Get the path of a `KnownFolder`. |
| `KnownFolderPaths.GetPath(folderId, options)` | Get the path of any folder by its [`KNOWNFOLDERID`](https://learn.microsoft.com/windows/win32/shell/knownfolderid). |
| `KnownFolderPaths.TryGetPath(folder, out path)` | Get the path, or `false` when this computer does not have the folder. |
| `KnownFolderPaths.ObservePath(folder)` | Observe the path. The stream starts with the current path and reports each new one. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

string downloads = KnownFolderPaths.GetPath(KnownFolder.Downloads);
Console.WriteLine($"Save to {downloads}");

if (KnownFolderPaths.TryGetPath(KnownFolder.OneDrive, out string oneDrive))
{
    Console.WriteLine($"OneDrive: {oneDrive}");
}

using IDisposable moves = KnownFolderPaths.ObservePath(KnownFolder.Documents).Subscribe(
    path => Console.WriteLine($"Documents: {path}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

| Folders | Values of `KnownFolder` |
| --- | --- |
| Files of the user | `Desktop`, `Documents`, `Downloads`, `Music`, `Pictures`, `Videos`, `Screenshots`, `CameraRoll`, `SavedGames`, `Favorites`, `Contacts`, `Links`, `OneDrive`, `Profile` |
| Application data and programs of the user | `LocalAppData`, `LocalAppDataLow`, `RoamingAppData`, `UserProgramFiles` |
| Start menu and shell of the user | `StartMenu`, `Programs`, `Startup`, `SendTo`, `Recent`, `Templates` |
| Files of all users | `Public`, `PublicDesktop`, `PublicDocuments`, `PublicDownloads`, `PublicMusic`, `PublicPictures`, `PublicVideos` |
| Application data and Start menu of all users | `ProgramData`, `CommonStartMenu`, `CommonPrograms`, `CommonStartup` |
| Programs and Windows | `ProgramFiles`, `ProgramFilesX64`, `ProgramFilesX86`, `Windows`, `System`, `Fonts`, `UserProfiles` |

- `KnownFolderOptions` changes how Windows looks up the folder: `Create` creates it when it does not exist, `DoNotVerify` returns the path also when it does not exist, `DefaultPath` returns the original path and not the one that the user selected, and `None` returns the path only when the folder exists.
- `GetPath(...)` throws a `Win32Exception` when the folder does not exist and you do not pass `Create` or `DoNotVerify`.
- `UserProgramFiles` needs Windows 7, `Screenshots` needs Windows 8, and `CameraRoll` and `OneDrive` need Windows 8.1. A 32-bit process does not get `ProgramFilesX64`. In these cases `GetPath(...)` also throws a `Win32Exception`.
- A returned path has no backslash at the end.
- `ObservePath(...)` delivers the path also when the folder does not exist, and never completes. Only the folders of the current user can move. For a folder of all users the current path is the only value.

## Free space of a folder

`StorageMonitoring.CaptureSpace(...)` reads the free space of the drive that contains a folder. It also works for network folders and for a folder with a volume of its own, and it respects a quota of the user. `ObserveLowSpace(...)` warns before the drive is full.

| API | Purpose |
| --- | --- |
| `StorageMonitoring.CaptureSpace(directory)` | Read the `StorageSpace` of a folder once. |
| `StorageMonitoring.ObserveSpace(directory, interval)` | Observe it. The stream starts with the current value and reports only a different one. |
| `StorageMonitoring.ObserveLowSpace(directory, minimumBytes, interval)` | Observe whether less than your minimum is available. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

StorageSpace space = StorageMonitoring.CaptureSpace(@"C:\Data");
Console.WriteLine($"{space.AvailableFraction:P0} available");

const long OneGigabyte = 1024L * 1024 * 1024;
using IDisposable warning = StorageMonitoring.ObserveLowSpace(@"C:\Data", OneGigabyte, TimeSpan.FromSeconds(30)).Subscribe(
    isLow => Console.WriteLine(isLow ? "The drive is almost full" : "Enough space"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- `AvailableBytes` of a `StorageSpace` is what the current user can use. `FreeBytes` is the free space of the volume, which can be larger when the user has a quota. `TotalBytes` is the size of the volume, or with a quota the part that the user can use. `AvailableFraction` is the available share from 0 to 1, and `Directory` is the full path of the folder.
- The folder must exist. Otherwise `CaptureSpace(...)` throws a `Win32Exception`, and the streams end with it.
- `ObserveLowSpace(...)` starts with the current state. It ends the warning when 10 percent more than the minimum is available, so that a value near the minimum does not cause many changes.
- To read all drives, see [Monitor one category](windows-system-monitoring.md#monitor-one-category).

## Changes in Explorer

`ShellChangeMonitor` reports what Explorer reports: an inserted disc, a connected network drive, a shared folder, or a new file association. It also tells Explorer about a change of your application, so that Explorer shows it at once.

| API | Purpose |
| --- | --- |
| `ShellChangeMonitor.ObserveChanges(kinds)` | Observe changes everywhere in the shell. |
| `ShellChangeMonitor.ObserveFolder(path, kinds)`, `ObserveFolderTree(path, kinds)` | Observe the items directly in a folder, or also in all its subfolders. |
| `ShellChangeMonitor.ObserveAssociationChanges()` | Observe each change of a file type or URI scheme. The value has no content: it does not tell which one changed. |
| `ShellChangeMonitor.NotifyChanged(kind, path)` | Tell Explorer that your application changed an item. |
| `ShellChangeMonitor.NotifyRenamed(previousPath, newPath)` | Tell Explorer that your application renamed or moved an item. |
| `ShellChangeMonitor.NotifyAssociationsChanged()` | Tell Explorer that your application changed file types or URI schemes. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

const ShellChangeKinds Drives = ShellChangeKinds.DriveAdded | ShellChangeKinds.DriveRemoved
    | ShellChangeKinds.MediaInserted | ShellChangeKinds.MediaRemoved;

using IDisposable changes = ShellChangeMonitor.ObserveChanges(Drives).Subscribe(
    change => Console.WriteLine($"{change.Kind}: {change.Path}"),
    error => Console.Error.WriteLine(error.Message));

// Explorer shows a new folder icon after this call.
ShellChangeMonitor.NotifyChanged(ShellChangeKinds.ItemChanged, @"C:\Projects");

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

### Observe changes

- For files and folders use [`FileSystemMonitor`](#watch-folders). The shell joins many changes into one `FolderContentChanged` and can report them late.
- `ObserveFolder(...)` and `ObserveFolderTree(...)` also accept a shell name that starts with `shell:` or `::`, for example `shell:AppsFolder`, which holds all installed applications.
- The streams need Explorer in the session of the user. A service receives no changes, and normally a process with administrator rights does not receive them either. To observe volumes there, use `DeviceNotification`, see [Devices and raw input](input-recipes.md#devices-and-raw-input).
- When Explorer starts again, the streams register again. They have no first value and never complete.
- All callers of `ObserveAssociationChanges()` share one registration. For the other methods, the observers of one returned stream share one.

| `ShellChangeKinds` | Meaning |
| --- | --- |
| `ItemCreated`, `ItemDeleted`, `ItemRenamed`, `ItemChanged` | A file was created, deleted, or renamed, or an item changed. |
| `FolderCreated`, `FolderDeleted`, `FolderRenamed`, `FolderContentChanged` | A folder was created, deleted, or renamed, or its content changed. |
| `AttributesChanged` | The attributes of an item changed. |
| `DriveAdded`, `DriveRemoved`, `MediaInserted`, `MediaRemoved` | A drive was added or removed, or a disc or a card was inserted or removed. |
| `FolderShared`, `FolderUnshared`, `ServerDisconnected` | A folder of this computer is shared or no longer shared, or the computer disconnected from a server. |
| `FreeSpaceChanged`, `ImageChanged`, `AssociationsChanged` | The free space of a drive, an image of the system image list, or a file type or URI scheme changed. |
| `All`, `None` | All changes, or no change. |

`Path` of a `ShellChange` is the item, or a name that starts with `::` for an item that is not in the file system. After a rename, `Path` is the new path and `PreviousPath` is the one before it. For all other changes `PreviousPath` is `null`. `Path` is `null` when Windows names no item, which is always so for `FreeSpaceChanged`, `ImageChanged`, and `AssociationsChanged`.

### Notify Explorer

- Call the `Notify...` methods after the change. They work on every thread. Windows reports no failure.
- `NotifyChanged(...)` takes one kind of change of one item. For several kinds at once, and for renames, images, and associations, it throws an `ArgumentOutOfRangeException`. The item can be deleted already.
- Windows accepts at most 259 characters for a path here.

## Shortcuts

`ShellShortcut` writes and reads shortcut files (`.lnk`). You need them for the Startup folder, the desktop, and the Start menu. An application without a package can also use a shortcut in the Start menu with its Application User Model ID to show toast notifications. The [balloons](notifications-and-app-bars.md#balloons) of a `NotificationIcon` need no shortcut.

| Member of `ShellShortcut` | Purpose |
| --- | --- |
| `new ShellShortcut(targetPath)`, `Load(shortcutPath)` | Describe a new shortcut, or read an existing one. |
| `Save(shortcutPath)` | Write the shortcut file. |
| `WithTarget(targetPath)`, `TargetPath` | The file, folder, or program that the shortcut opens. |
| `WithArguments(arguments)`, `Arguments` | The command-line arguments. Put a value with spaces between quotation marks. |
| `WithWorkingDirectory(directory)`, `WorkingDirectory` | The working folder of the program. |
| `WithDescription(description)`, `Description` | The text that Explorer shows as a tooltip. |
| `WithIcon(path, index)`, `IconPath`, `IconIndex` | The file with the icon, and its index in this file. A negative number is the resource id of the icon. An empty path means the icon of the target. |
| `WithWindowState(windowState)`, `WindowState` | How the window of the program starts. |
| `WithApplicationUserModelId(applicationUserModelId)`, `ApplicationUserModelId` | The ID that connects the shortcut with windows, jump lists, and notifications. |
| `WithRunAsAdministrator(isRequired)`, `RunsAsAdministrator` | Start the program with administrator rights. Windows then asks the user at each start. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;

string startup = KnownFolderPaths.GetPath(KnownFolder.Startup);
string shortcutPath = Path.Combine(startup, "Contoso Sync.lnk");

new ShellShortcut(@"C:\Program Files\Contoso\Sync.exe")
    .WithArguments("--background")
    .WithDescription("Starts Contoso Sync when you sign in")
    .WithApplicationUserModelId("Contoso.Sync")
    .Save(shortcutPath);

ShellShortcut saved = ShellShortcut.Load(shortcutPath);
Console.WriteLine($"{saved.TargetPath} {saved.Arguments}");
```

- An instance never changes. Each `With...` method returns a changed copy, so use its result.
- The target is a full path, or a path that starts with an environment variable, for example `%SystemRoot%\notepad.exe`. It does not have to exist. Windows limits it to 259 characters. Versions before Windows 10 version 1703 replace the spaces in the path when its drive does not exist.
- Windows can replace the start of a path with an environment variable when it writes the file. Use `Environment.ExpandEnvironmentVariables(...)` before you compare or open a loaded path.
- `Save(...)` on an existing shortcut keeps values that the class does not know, for example a keyboard shortcut. The path must end with `.lnk`, and its folder must exist.
- `TargetPath` of a loaded shortcut is empty when the target is not a file or folder. You can save such a shortcut only to its own file. Otherwise `Save(...)` throws an `InvalidOperationException`.
- `WithWindowState(...)` accepts the `ShowWindowCommands` values `Normal`, `Maximize`, and `ShowMinNoActivation`, because a shortcut file supports no others. The enumeration is in the namespace `CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums`.
- An Application User Model ID has no white space and at most 128 characters. Windows returns at most 1,024 characters of a description.
- Use `WithRunAsAdministrator(true)` only for a program of another vendor. Your own application asks for the rights in its application manifest.
- The class never searches a moved target and shows no window. Folders for all users, for example `KnownFolder.CommonStartup`, need administrator rights.

## File properties

`ShellFileProperties` reads what Explorer shows in its columns, for example the title of a document, the camera of a picture, or the length of a video. It only reads.

| API | Purpose |
| --- | --- |
| `ShellFileProperties.GetText(path, propertyName)` | Read a property as text. Semicolons separate several values. |
| `ShellFileProperties.GetNumber(path, propertyName)` | Read a property as a whole number. |
| `ShellFileProperties.GetTime(path, propertyName)` | Read a property as a time in UTC. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;

const string Video = @"C:\Videos\Holiday.mp4";

string? title = ShellFileProperties.GetText(Video, "System.Title");
long? ticks = ShellFileProperties.GetNumber(Video, "System.Media.Duration");
DateTimeOffset? encoded = ShellFileProperties.GetTime(Video, "System.Media.DateEncoded");

Console.WriteLine($"Title: {title ?? "none"}");
Console.WriteLine(ticks is long value ? $"Length: {TimeSpan.FromTicks(value)}" : "The length is not known");
Console.WriteLine($"Encoded: {encoded?.ToLocalTime()}");
```

- The names are in the [list of properties](https://learn.microsoft.com/windows/win32/properties/props) of Microsoft. An unknown name throws an `ArgumentException`.
- The result is `null` when the file does not have the property, or when no program on the computer can read it from this file type.
- A file that does not exist throws a `Win32Exception`. `GetNumber` and `GetTime` also throw it when the property is no number or no time.
- Windows opens the file for many properties, so call the methods on a background thread.

## Previews of files

`FileThumbnail` returns the preview that Explorer shows for a picture, video, or document, with transparency. Without a preview it returns the icon.

| API | Purpose |
| --- | --- |
| `FileThumbnail.GetBitmap(path, size)`, `GetBitmap(path, size, kind)` | Get the image as a `System.Drawing.Bitmap`. |
| `FileThumbnail.GetBitmapSource(path, size)`, `GetBitmapSource(path, size, kind)` | Get the image as a `BitmapSource` for WPF. |

```csharp
using System.Drawing;
using System.Drawing.Imaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;

// Windows creates the preview when it does not exist yet. That can take seconds.
using Bitmap preview = await Task.Run(() => FileThumbnail.GetBitmap(@"C:\Photos\Beach.jpg", 256));
preview.Save(@"C:\Photos\Beach-preview.png", ImageFormat.Png);
```

- `size` is the longest side in pixels, from 1 to 2048. The image keeps its proportions and is never enlarged, so it can be smaller.
- `FileImageKind` selects the image. `ThumbnailOrIcon` is the default. `Icon` returns only the icon. `Thumbnail` returns only the preview, and throws a `Win32Exception` when there is none.
- Dispose the `Bitmap`. The image of `GetBitmapSource(...)` is frozen, so you can create it on a background thread and show it in a window.
- Do not call the methods on the UI thread, because it would wait.
- The colors are already multiplied by the transparency.

## Default application of a file type

`FileAssociations` tells which application opens a file type or a URI scheme for the current user, and when this changes. It also finds the default browser (`https`) and the default mail application (`mailto`).

| API | Purpose |
| --- | --- |
| `FileAssociations.GetAssociation(name)` | Read the `FileAssociation` of an extension or a URI scheme. |
| `FileAssociations.ObserveAssociation(name)` | Observe it. The stream starts with the current value and reports only a different one. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
using ReactiveUI.Primitives;

FileAssociation pdf = FileAssociations.GetAssociation(".pdf");
Console.WriteLine($"PDF files open with {pdf.ApplicationName ?? "no application"}: {pdf.ExecutablePath}");

using IDisposable changes = FileAssociations.ObserveAssociation("https").Subscribe(
    browser => Console.WriteLine($"Default browser: {browser.ApplicationName}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

| Property of `FileAssociation` | Meaning |
| --- | --- |
| `Name` | The extension with its period, or the URI scheme. |
| `ApplicationName`, `ExecutablePath`, `Command` | The name of the application, the path of its program, and its command line with the placeholders. |
| `TypeName`, `ContentType` | The name of the file type in the language of the user, for example "Text Document", and its MIME type. |
| `ProgramId` | The programmatic identifier of the file type, for example `txtfilelegacy`. |
| `ApplicationUserModelId` | The Application User Model ID of the application. |
| `IconLocation` | The path of the icon, and its index after a comma. An application of the Microsoft Store has a resource name here. |

- Pass an extension with its period, for example `.pdf`, or a scheme without the colon, for example `https`. Other text throws an `ArgumentException`.
- A value that Windows does not know is `null`. When no application is installed, only `Name` has a value. `ExecutablePath` and `Command` can be `null` for an application of the Microsoft Store. `ProgramId` and `ApplicationUserModelId` are always `null` before Windows 10.
- The library only reads. Only the user can choose the default application.
- `ObserveAssociation(...)` watches the registry of the current user. Microsoft does not document two of the keys, `FileExts` and `UrlAssociations`. A key that does not exist when you subscribe is not watched, and an application that is only registered for all users is not reported.
- To be told about every change of any file type, use `ShellChangeMonitor.ObserveAssociationChanges()`, see [Changes in Explorer](#changes-in-explorer).

## Register your application for file types

`ApplicationAssociations` registers the file types and URI schemes of your application for the current user, without administrator rights.

| API | Purpose |
| --- | --- |
| `ApplicationAssociations.ForCurrentUser(applicationName, description, executablePath)` | Describe your application. |
| `WithFileType(fileType)`, `WithUriScheme(uriScheme)` | Add a file type or a URI scheme. An earlier one with the same name is replaced. |
| `IsRegistered()` | Check whether everything is registered with the current values. |
| `Register()`, `Unregister()` | Write or remove the registration. |
| `OpenSettings()` | Open the page of Windows on which the user chooses the default applications. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;

ApplicationAssociations associations = ApplicationAssociations
    .ForCurrentUser("Contoso Editor", "Edits Contoso documents.", @"C:\Contoso\Editor.exe")
    .WithFileType(new(".contoso", "Contoso.Document.1", "Contoso Document"))
    .WithUriScheme(new("contoso", "Contoso.Link.1", "Contoso Link") { Arguments = ["--open", "%1"] });

if (!associations.IsRegistered())
{
    associations.Register();
}

// Only the user can choose the default application. This opens a page of Windows Settings, so do it only on request.
Console.WriteLine("Press Enter to choose the default application.");
Console.ReadLine();
associations.OpenSettings();

// Your uninstaller calls this with the same values:
// associations.Unregister();
```

### Describe the file types and schemes

- `ApplicationName` is the name that Windows shows in its list of applications. It must not contain a backslash. It must be unique, because `Register()` replaces an entry with the same name in this list. The path of the program must be a full path, for example `C:\Contoso\Editor.exe`.
- An instance never changes. `WithFileType` and `WithUriScheme` return a changed copy, so use their result.
- A `FileTypeAssociation` has an `Extension`, a `ProgramId`, and a `Description`, which Explorer shows. The extension has only one period, because Windows uses only the part of a file name after the last one.
- A `UriSchemeAssociation` has a `Scheme` without the colon, a `ProgramId`, and a `Description`.
- A `ProgramId` consists of names with periods between them, for example `Contoso.Document.1`. It must be unique on every computer. It must not be the same as a URI scheme of your application, because both are names of registry keys. `WithFileType` and `WithUriScheme` throw an `ArgumentException` then.
- `IconLocation` is the path of the icon and its index after a comma, for example `C:\Contoso\Editor.exe,1`. Without it, Windows uses the first icon of your program.
- `Arguments` are the arguments of your program. Windows starts it with the path or the address in place of `%1`, which is also the default. The library writes each argument between quotation marks.

### Register and unregister

- `Register()` makes your application the default one only for extensions and schemes that no application has, neither for the current user nor for all users. Otherwise Windows shows it under "Open with". The library never changes the choice of the user.
- An extension belongs to another application when it has a default program, or an entry of another application in its list `OpenWithProgids`. `Register()` then only adds your application to this list. A scheme belongs to another application when its registry key has values but not the command of your application. `Register()` then leaves this key as it is.
- `IsRegistered()` does not tell whether your application is the default one. Use `FileAssociations.GetAssociation(...)` for that.
- `IsRegistered()` is `false` after your program moved to another folder, and after a call of `Register()` that failed. Call `Register()` again to repair the values.
- `Unregister()` removes only values that `Register()` wrote with the same path and arguments. So call `Register()` first when your program moved. A scheme that another application also registered keeps its name and its value `URL Protocol`, which that application needs. When a call fails, call `Unregister()` again to remove the rest.
- `Register()` and `Unregister()` tell Explorer about the change. You do not have to call `NotifyAssociationsChanged()`.
- Call `Register()` before `OpenSettings()`. Windows 11 with an update of 2023 or later opens the page of your application, and older versions open the general page. Windows 8.1 and older do not have the page, so the method throws a `Win32Exception`.
- In a service, or in a process that runs as another user, the class changes the settings of that account.

**Every web page and every program can open an address of your scheme.** Windows does not change quotation marks in the address, so a hostile address can add arguments. Check all arguments before you use them.

## Threads

| Source | Thread of the observer |
| --- | --- |
| `FileSystemMonitor` | A thread pool thread. The values arrive one at a time and in order. |
| `ShellFileOperationBuilder.Observe()` | A thread that belongs to the subscription. A slow observer slows the operation down. |
| `RecycleBin.ObserveInfo(interval)`, `StorageMonitoring.ObserveSpace(...)`, `StorageMonitoring.ObserveLowSpace(...)` | A thread pool thread, also for the first value. |
| `KnownFolderPaths.ObservePath(...)`, `FileAssociations.ObserveAssociation(...)` | The first value arrives while `Subscribe` runs, on the thread that subscribes. Later values arrive on a thread pool thread. |
| `ShellChangeMonitor` | The background thread of the shared message window. Return quickly, because a slow observer delays the other streams of this window. |

- `FileSystemMonitor` opens the folder while `Subscribe` runs. A folder that does not exist ends the stream on the thread that subscribes.
- `ShellChangeMonitor.ObserveFolder(...)` and `ObserveFolderTree(...)` look up the folder while `Subscribe` runs. This can take a while for a folder in a network.
- The methods block the thread that calls them until they are done. `ShellFileOperationBuilder.Execute()` waits until the operation ends. `FileThumbnail` and `ShellFileProperties` can take seconds, so call them on a background thread.
- Use `ObserveOn` to continue on the UI thread, as shown in [Threads](observables.md#threads).

## Errors

A stream reports a failure through `OnError`, so pass an error handler to `Subscribe`. After an error, subscribe again.

| Situation | Result |
| --- | --- |
| A path, name, or pattern is empty or not valid | `ArgumentException` |
| An enumeration value, a size, or an interval is outside of its range | `ArgumentOutOfRangeException` |
| The folder of `FileSystemMonitor` does not exist or cannot be opened when you subscribe | The stream ends with an `IOException`, for example a `DirectoryNotFoundException`. |
| The drive does not report changes | The stream of `FileSystemMonitor` ends with a `Win32Exception`. |
| The watched folder becomes unavailable later | The stream reports `Unavailable` and tries again. This is not an error. |
| A file operation cannot start | `Execute()` throws a `Win32Exception`, and the stream of `Observe()` ends with it. |
| A single file of an operation fails | `IsSuccess` of the result and of the item in `Items` is `false`. |
| A known folder does not exist | `GetPath(...)` throws a `Win32Exception`, and `TryGetPath(...)` returns `false`. |
| This version of Windows does not have the known folder | `GetPath(...)` throws a `Win32Exception`, and the stream of `ObservePath(...)` ends with it. |
| The folder of `StorageMonitoring` does not exist | `Win32Exception` |
| Windows refuses the registration of `ShellChangeMonitor`, or its folder does not exist | The stream ends with a `Win32Exception`. |
| A shortcut cannot be read or written, or the file is no shortcut | `Win32Exception` |
| A file does not exist or cannot be read | `ShellFileProperties` and `FileThumbnail` throw a `Win32Exception`. |
| The number of a file property is larger than `long.MaxValue` | `OverflowException` |
| The time of a file property is later than the year 9999 | `ArgumentOutOfRangeException` |
| The registry cannot be read or changed | `ApplicationAssociations` throws a `Win32Exception`. Values that were written or removed before the failure stay so. The stream of `ObserveAssociation(...)` ends with a `Win32Exception`. The error code is 5 when the access is denied. |

What happens when your own observer throws depends on the stream. See also [Exceptions in your observer](observables.md#exceptions-in-your-observer).

- `RecycleBin.ObserveInfo(...)`, `StorageMonitoring.ObserveSpace(...)`, and `StorageMonitoring.ObserveLowSpace(...)`: the exception is unhandled and ends the process.
- All other streams of this guide: only your subscription ends. The exception is [logged](observables.md#logging) with event id 2300 and passed to your `OnError` handler. For `ShellFileOperationBuilder.Observe()` this also cancels the operation.

## Log events

| Event id | Level | Meaning |
| --- | --- | --- |
| 3100 | Warning | A folder that `FileSystemMonitor` watches is no longer available. The entry contains the reason. The monitor tries again. |

See [Logging](observables.md#logging) to turn the log on.

## Limits

- When more than 65,536 changes wait for a slow observer of `FileSystemMonitor`, the stream replaces them with one `Rescan`.
- `ObserveReadyFiles(...)` remembers the size and the time of every reported file until the file is deleted.
- Windows has no notification for the Recycle Bin and for the free space of a folder. The library reads them after each interval.
- `ShellChangeMonitor` receives no changes in a service, and normally none in a process with administrator rights.
- The library reads file properties and does not write them.
- Only the user can choose the default application of a file type.
