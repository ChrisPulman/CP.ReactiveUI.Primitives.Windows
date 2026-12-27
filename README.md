<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/hero-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/hero-light.svg">
  <img alt="CP.ReactiveUI.Primitives.Windows: Windows events as observables" src="assets/branding/hero-dark.png">
</picture>

# CP.ReactiveUI.Primitives.Windows

Read Windows state with a method call and follow changes with `IObservable<T>`. For example, a desktop app can switch its title bar when the user changes themes, or pause a transfer when the network becomes metered.

[User guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki) · [C# examples by feature](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Feature-guide) · [API reference](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/API-reference) · [Upgrade guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Upgrading)

## Choose a package

Target Windows with `net10.0-windows`, `net11.0-windows`, or .NET Framework 4.7 through 4.8.1. For a desktop app, choose **one** of the first two packages. Both include Core.

| NuGet package | Choose it when |
| --- | --- |
| [CP.ReactiveUI.Primitives.Windows](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows) | You want the desktop APIs with ReactiveUI.Primitives. |
| [CP.ReactiveUI.Primitives.Windows.Reactive](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Reactive) | Your app uses System.Reactive operators and schedulers. |
| [CP.ReactiveUI.Primitives.Windows.Core](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Core) | You only need native types, safe handles, registry monitoring or Win32 helpers. |
| [CP.ReactiveUI.Primitives.Windows.Integrations](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Integrations) | You need Citrix or the Windows Forms WebBrowser control. Includes Core and works independently of either desktop package. |

## Quick start

Run this in a Windows console project with implicit usings enabled. For project settings and other package choices, see [Getting started](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Getting-started).

```shell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

Paste the following into `Program.cs`. Change the Windows app theme while the program runs. The first line shows the current preference, and subsequent lines show changes. High contrast takes priority over light and dark colors.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
using ReactiveUI.Primitives;

using var theme = ThemeMonitor.ObserveChanges().Subscribe(
    snapshot =>
    {
        string mode = snapshot.IsHighContrast ? "High contrast"
            : snapshot.AppMode == WindowsColorMode.Dark ? "Dark" : "Light";
        Console.WriteLine($"App theme: {mode}");
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

For a single reading, call `ThemeMonitor.GetSnapshot()`. In a UI, keep the subscription until the view closes and dispatch updates to the UI thread. See [window appearance](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Appearance-and-windows) and [subscription lifetimes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Observables).

## Use System.Reactive

With `CP.ReactiveUI.Primitives.Windows.Reactive`, import the corresponding `.Reactive.Desktop` namespace. This example prints the display count only when the count changes.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
using System.Reactive.Linq;

using var displays = DisplayTopology.ObserveChanges()
    .Select(current => current.Count)
    .DistinctUntilChanged()
    .Subscribe(count => Console.WriteLine($"Displays: {count}"),
               error => Console.Error.WriteLine(error.Message));

Console.ReadLine();
```

## Features

| Guide | What you can do |
| --- | --- |
| [Windows and appearance](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Appearance-and-windows) | Find and position windows, follow theme and accessibility changes, scale for DPI and customize title bars. |
| [Messages and clipboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Messages-and-clipboard) | Receive window messages, watch sessions and exchange text, files, images or custom formats. |
| [Input and devices](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Input) | Register hot keys, observe keyboard and mouse input, handle touch and pen, track devices and use controllers. |
| [Notifications and app bars](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Notifications-and-app-bars) | Give a tray icon a menu, show balloons, flash a window or dock it to the screen. |
| [Taskbar and jump lists](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Taskbar-and-jump-lists) | Publish progress, overlays, thumbnail buttons and recent destinations. |
| [Files and Explorer](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Files-and-shell) | Watch folders, manage shortcuts and associations, inspect properties and work with the Recycle Bin. |
| [Dialogs and images](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Shell-recipes) | Choose files and folders, extract icons, capture cursors and request thumbnails. |
| [Application lifecycle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Application-lifecycle) | Coordinate instances, start at sign-in, write crash dumps and manage a console. |
| [Power and recovery](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Power-and-recovery) | Watch battery and sleep events, keep the PC awake, schedule timers, play sounds and handle restart. |
| [Processes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Processes) | Open documents, request elevation, stream command output and limit child processes. |
| [Audio and networks](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Audio-and-networks) | Control volume per application, follow connectivity and cost, and scan for Wi-Fi. |
| [System monitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Windows-system-monitoring) | Sample CPU, memory, disks, GPU and sensors, inspect processes and query WMI or counters. |
| [Windows services and security](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/System-and-security) | Follow logs and sessions, manage services, store credentials, check security status and monitor print jobs. |
| [Installed software](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/System-recipes) | List installed applications and inspect their registration details. |
| [Core interop](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Core) | Work with native geometry, pixels, handles, registry changes and files in use. |
| [Optional integrations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Integrations) | Query Citrix sessions and telemetry, use virtual channels or host the legacy WebBrowser control. |

## Core and Integrations

Use Core directly to check the Windows version before enabling an OS-specific feature.

```csharp
using CP.ReactiveUI.Primitives.Windows.Native;

Console.WriteLine(WindowsVersion.IsWindows11OrLater
    ? "Windows 11 or later" : "Earlier Windows version");
```

With Integrations, check that Citrix WFAPI is available before querying a session.

```csharp
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;

if (WinFrame.IsAvailable)
{
    Console.WriteLine(WinFrame.GetClientName() ?? "Unknown client");
}
```

## Going further

- [Compose operations and handle errors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Observables#fluent-operations-and-observable-results)
- [Configure logging](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Observables#logging)
- [Check trimming and Native AOT limits](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/Observables#native-aot-and-trimming)
- [Browse all four packages by namespace and type](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/wiki/API-reference)
