<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# File dialogs, icons and Explorer recipes

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Shell Dialogs](#shell-dialogs)
- [Icons, Cursors, And Shell Images](#icons-cursors-and-shell-images)
- [Files And Shell](#files-and-shell)

## Shell Dialogs

Show the Windows file and folder dialogs. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs`

| API | Purpose |
| --- | --- |
| `FileDialog.PickFileToOpen(...)` | Convenience open-file dialog. Returns the path, or null when the user cancels. |
| `FileDialog.PickFilesToOpen(...)` | Convenience multi-select open-file dialog. Returns the paths, or an empty list when the user cancels. |
| `FileDialog.PickFileToSave(...)` | Convenience save-file dialog. Returns the path, or null when the user cancels. |
| `FileDialog.PickFolder(...)` | Convenience folder-picker dialog. Returns the path, or null when the user cancels. |
| `FileOpenDialogBuilder` | Fluent open-file dialog configuration. |
| `FileSaveDialogBuilder` | Fluent save-file dialog configuration. |
| `FolderPickerBuilder` | Fluent folder picker configuration. |
| `FileDialogResult` | `WasCancelled`, `SelectedPath`, and `SelectedPaths`. |
| `AsOperation(...)` | Return the dialog of a builder as a [`WindowsOperation<FileDialogResult>`](observables.md#fluent-operations-and-observable-results). |

Call the dialogs from an STA thread, such as the UI thread. The call returns when the user closes the dialog. Pass the handle of your window as the owner to block that window while the dialog is open. The dialogs throw `COMException` when Windows cannot show them. A cancelled dialog does not throw.

Each `FileDialog` method has an overload without parameters and one with all parameters:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs;

string path = FileDialog.PickFileToOpen(
    ownerHandle: IntPtr.Zero,
    title: "Open image",
    initialDirectory: Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
    filters: new[] { ("Images", "*.png;*.jpg;*.bmp"), ("All files", "*.*") },
    defaultExtension: "png");

if (path is not null)
{
    Console.WriteLine(path);
}
```

`SelectedPaths` has a value only after `AllowMultipleSelection()`. Without it, `SelectedPaths` is null and `SelectedPath` holds the file.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs;

FileDialogResult result = new FileOpenDialogBuilder()
    .WithTitle("Import")
    .WithInitialDirectory(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))
    .AddFilter("JSON", "*.json")
    .AddFilter("All files", "*.*")
    .AddPlace(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), atTop: true)
    .AllowMultipleSelection()
    .ShowDialog();

if (!result.WasCancelled)
{
    foreach (string selectedPath in result.SelectedPaths)
    {
        Console.WriteLine(selectedPath);
    }
}
```

The save dialog asks the user before it accepts an existing file. It does not create the file.

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs;

FileDialogResult save = new FileSaveDialogBuilder()
    .WithTitle("Save report")
    .WithSuggestedFileName("report.txt")
    .WithDefaultExtension("txt")
    .AddFilter("Text", "*.txt")
    .ShowDialog();

if (!save.WasCancelled)
{
    File.WriteAllText(save.SelectedPath, "The report");
}

FileDialogResult folder = new FolderPickerBuilder()
    .WithTitle("Output folder")
    .ShowDialog();

if (!folder.WasCancelled)
{
    Console.WriteLine(folder.SelectedPath);
}
```

## Icons, Cursors, And Shell Images

Load, convert, and write icons, and capture the mouse cursor. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons`

Many methods have a type parameter for the result: `Icon`, `Bitmap`, or WPF `BitmapSource`. Pass a null value of that type, such as `(Icon)null`. The methods return null when there is no icon. Dispose the icons and bitmaps that you get.

| API | Purpose |
| --- | --- |
| `window.GetIcon<TIcon>(...)` | Icon of an `IInteropWindow`: the app logo for a Store app, otherwise the icon of the window or its executable. |
| `IconHelper.GetAppLogo<TBitmap>(...)` | Load a Store app logo as `Bitmap`, `Icon`, or WPF `BitmapSource`. |
| `IconHelper.ExtractAssociatedIcon<TIcon>(...)` | Extract an icon from an executable or DLL. |
| `IconHelper.CountAssociatedIcons(...)` | Count the icons in a file. Returns 0 when the file cannot be read. |
| `IconHelper.IconHandleTo<TIcon>(...)` | Convert native/safe icon handles. |
| `IconHelper.GetFileExtensionIcon<TIcon>(...)` | Resolve shell icon for an extension. The file does not have to exist. |
| `IconHelper.GetFolderIcon<TIcon>(...)` | Resolve system folder icons. |
| `IconHelper.GetSystemIconSize(...)` | Query the recommended size of small and standard icons. |
| `IconHelper.LoadIconWithSystemMetrics(...)`, `LoadIconWithScaleDown(...)` | Load an icon resource at a system size or at any size. |
| `stream.ExtractVistaIcon()` | Read the 256 x 256 PNG image of an `.ico` stream as a `Bitmap`, or null when it has none. |
| `IconFileWriter.WriteIconFile(...)`, `IconHelper.WriteIcon(...)` | Create `.ico` files from images. |
| `IconFileWriter.WriteCursorFile(...)` | Create `.cur` files from images and their hot spots. |
| `icon.ToBitmapSource()` | Convert an `Icon` to a WPF image. |
| `FileThumbnail.GetBitmap(path, size)`, `GetBitmapSource(path, size)` | Get the preview that Explorer shows for a file, or its icon. See [Previews of files](files-and-shell.md#previews-of-files). |
| `CursorHelper.TryGetCurrentCursor(...)` | Capture the current cursor. Returns false when the cursor is hidden. |
| `CursorHelper.DrawCursorOnGraphics(...)`, `DrawCursorOnBitmap(...)` | Draw a captured cursor. |

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;

using Icon notepadIcon = IconHelper.ExtractAssociatedIcon(
    @"C:\Windows\System32\notepad.exe",
    iconType: (Icon)null);

using Bitmap txtIcon = IconHelper.GetFileExtensionIcon(
    "example.txt",
    iconType: (Bitmap)null,
    size: IconSize.Small,
    linkOverlay: false);

using Bitmap windowIcon = InteropWindowQueryExtensions.GetForegroundWindow()
    .GetIcon((Bitmap)null, useLargeIcons: true);

Size smallIconSize = IconHelper.GetSystemIconSize(IconMetricSize.SmallIcon);
```

Write an icon file that contains two sizes:

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;

using Bitmap small = new("logo16.png");
using Bitmap large = new("logo256.png");

IconFileWriter.WriteIconFile("logo.ico", new[] { small, large });
```

Draw the cursor on a screenshot. The draw methods take the position of the top left corner of the cursor image, so subtract the hot spot from the location of the cursor:

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;

// The screenshot shows the primary monitor, which starts at 0, 0.
using Bitmap screenshot = new("screenshot.png");

if (CursorHelper.TryGetCurrentCursor(out CapturedCursor cursor))
{
    using (cursor)
    {
        NativePoint location = User32Api.GetCursorLocation();
        CursorHelper.DrawCursorOnBitmap(
            screenshot,
            cursor,
            new NativePoint(location.X - cursor.HotSpot.X, location.Y - cursor.HotSpot.Y));
    }
}

screenshot.Save("screenshot-with-cursor.png");
```

## Files And Shell

Watch folders, copy and delete files like Explorer, find the folders of the user, and register your application in the shell.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations` for file types and URI schemes
- `CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons` for previews of files
- `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` for the free space of a folder

| API | Purpose |
| --- | --- |
| `FileSystemMonitor.ObserveChanges(...)` | Observe the files of a folder. The stream goes on after lost changes and after an outage of a network drive. |
| `FileSystemMonitor.ObserveReadyFiles(...)` | Observe files that another program has finished writing. |
| `ShellFileOperationBuilder` | Copy, move, rename, and delete files with progress, the Recycle Bin, and the dialogs of Windows. |
| `RecycleBin.GetInfo()`, `ObserveInfo(interval)`, `Empty(options)` | Read, observe, and empty the Recycle Bin. |
| `KnownFolderPaths.GetPath(folder)`, `ObservePath(folder)` | Find folders such as Downloads and OneDrive, also after the user moved them. |
| `StorageMonitoring.CaptureSpace(directory)`, `ObserveLowSpace(...)` | Read the free space for a folder, and get a warning before the drive is full. |
| `ShellShortcut` | Write and read shortcut files (`.lnk`). |
| `ApplicationAssociations`, `FileAssociations` | Register the file types and URI schemes of your application, and read or observe the default application of a type. |
| `ShellChangeMonitor` | Observe drives, shares, and other changes in Explorer, and tell Explorer about your own changes. |
| `ShellFileProperties`, `FileThumbnail` | Read a property such as the length of a video, and get the preview of a file. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using ReactiveUI.Primitives;

string downloads = KnownFolderPaths.GetPath(KnownFolder.Downloads);

// Report each complete CSV file, also the files that are already there.
using IDisposable import = FileSystemMonitor.ObserveReadyFiles(downloads, "*.csv").Subscribe(
    path => Console.WriteLine($"Complete: {path}"),
    error => Console.Error.WriteLine(error.Message));

// The copy starts with the subscription. Dispose the subscription to cancel it.
using IDisposable copy = new ShellFileOperationBuilder()
    .Copy(@"C:\Reports\June.pdf", @"D:\Backup")
    .WithoutUserInterface()
    .Observe()
    .Subscribe(
        progress => Console.WriteLine($"{progress.Fraction:P0}"),
        error => Console.Error.WriteLine(error.Message),
        () => Console.WriteLine("Done"));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

Register a file type and write a shortcut. Both need no administrator rights:

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;

const string Program = @"C:\Contoso\Editor.exe";

ApplicationAssociations
    .ForCurrentUser("Contoso Editor", "Edits Contoso documents.", Program)
    .WithFileType(new(".contoso", "Contoso.Document.1", "Contoso Document"))
    .Register();

string desktop = KnownFolderPaths.GetPath(KnownFolder.Desktop);
new ShellShortcut(Program)
    .WithDescription("Edits Contoso documents")
    .Save(Path.Combine(desktop, "Contoso Editor.lnk"));
```

The [file guide](files-and-shell.md) describes the options and results of all these members, and the changes that Explorer reports.
