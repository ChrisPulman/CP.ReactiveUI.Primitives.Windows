<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/hero-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/hero-light.svg">
  <img alt="CP.ReactiveUI.Primitives.Windows: Windows events as observables" src="assets/branding/hero-dark.png">
</picture>

# CP.ReactiveUI.Primitives.Windows

[![NuGet version](https://img.shields.io/nuget/v/CP.ReactiveUI.Primitives.Windows?color=1D4ED8&label=nuget)](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows) [![NuGet downloads](https://img.shields.io/nuget/dt/CP.ReactiveUI.Primitives.Windows?color=0EA5E9)](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows) [![Build](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/actions/workflows/BuildOnly.yml/badge.svg)](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/actions/workflows/BuildOnly.yml) [![MIT license](https://img.shields.io/github/license/ChrisPulman/CP.ReactiveUI.Primitives.Windows?color=FF5C72)](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/LICENSE)

Composable Windows desktop primitives for .NET, built on `ReactiveUI.Primitives`.

The packages expose Windows state, callbacks, and commands through ordinary C#. One-shot native calls are normal methods. Anything that changes over time, is raised by a window message, or reports progress is an `IObservable<T>`. The packages support Native AOT and trimming on .NET 10 and later, and also run on .NET Framework 4.7 to 4.8.1.

They cover the clipboard, windows and displays, the theme and the accessibility settings, input and hot keys, the notification area and the taskbar, files and Explorer, processes, audio, networks and Wi-Fi, credentials, printers, power, the application lifecycle, and system monitoring. [Features](#features) lists everything with links.

- [Install](#install)
- [Features](#features)
- [Quick start](#quick-start)
- [Reactive conventions](#reactive-conventions)
- [Lifecycle, threading, and errors](#lifecycle-threading-and-errors)
- [Logging](#logging)
- [Native AOT and trimming](#native-aot-and-trimming)
- [Upgrading](#upgrading)
- [Fluent operations and observable results](#fluent-operations-and-observable-results)
- [Windows system monitoring](#windows-system-monitoring-and-task-manager-applications)
- [Package API](#package-api)
- [Reactive package variant](#reactive-package-variant)
- [What the library leaves out](#what-the-library-leaves-out)
- [Quality gates for contributors](#quality-gates-for-contributors)
- [Public callable API reference](#public-callable-api-reference)

## Install

Set the target framework of your project first, see [Requirements](#requirements). Most applications then need exactly one package:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

Use the `.Reactive` package in its place when your application is built on System.Reactive (`Unit`, `IScheduler`, and the `System.Reactive.Linq` operators):

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows.Reactive
```

| Package | Use when | Main namespaces |
| --- | --- | --- |
| [`CP.ReactiveUI.Primitives.Windows`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows) | You need desktop features: clipboard, windows, displays, DPI, theme, accessibility, input, hot keys, devices, notifications, taskbar, dialogs, icons, files, shell, processes, audio, networks, power, lifecycle, multimedia, credentials, printers, messages, or system monitoring. Installs Core. | `CP.ReactiveUI.Primitives.Windows.Desktop` |
| [`CP.ReactiveUI.Primitives.Windows.Reactive`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Reactive) | You want the same desktop features for System.Reactive. Installs Core. | `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop` |
| [`CP.ReactiveUI.Primitives.Windows.Core`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Core) | You only need native value types, safe handles, COM contracts, registry monitoring, GDI, Kernel32, Shell32, or User32 helpers. | `CP.ReactiveUI.Primitives.Windows.Native`, `CP.ReactiveUI.Primitives.Windows.Interop` |
| [`CP.ReactiveUI.Primitives.Windows.Integrations`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Integrations) | You need the optional Citrix WFAPI helpers or the legacy WinForms `WebBrowser` integration. Installs Core. | `CP.ReactiveUI.Primitives.Windows.Integrations` |

Reference only one of the two desktop packages in a project. They contain the same features in different namespaces.

### Requirements

- Windows. Some features need a newer version, and their descriptions name it.
- One of the target frameworks `net47`, `net471`, `net472`, `net48`, `net481`, `net10.0-windows`, or `net11.0-windows`.
- On .NET 10 and later, the [.NET Desktop Runtime](https://dotnet.microsoft.com/download/dotnet), because some features accept WPF and Windows Forms types. A self-contained or Native AOT application includes what it needs.

Set the target framework before you add the package. `dotnet new console` creates a project without `-windows`, such as `net10.0`. NuGet installs the package into that project, and into a project for .NET 8 or 9, with only the warning NU1701. The project then gets the assemblies for .NET Framework, which can fail when the application runs.

A project file for a console application or service looks like this. A WPF or Windows Forms application also sets `UseWPF` or `UseWindowsForms` as usual.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CP.ReactiveUI.Primitives.Windows" Version="*" />
  </ItemGroup>
</Project>
```

Replace `*` with the version you installed. For .NET Framework, set `TargetFramework` to a value such as `net48` and add `<LangVersion>latest</LangVersion>`, because the samples on this page use current C#. Two samples use methods that .NET Framework does not have: `File.ReadAllTextAsync`, and `HttpClient.GetStringAsync` with a cancellation token.

### Windows Forms With ReactiveUI

`ReactiveUI.WinForms` 28.1.0 and `ReactiveUI.WinForms.Reactive` 28.1.0 were built for version 10 of `ReactiveUI.Primitives`. The packages on this page need version 11.2.0 or later. A project with both compiles, but `this.WhenActivated(...)` in a form or a control throws a `TypeLoadException` for the type `KeepSignal<T>`. This happens on .NET Framework and on .NET 10 and later. Do not go back to version 10 of `ReactiveUI.Primitives`, because the packages on this page need version 11.

Only `WhenActivated` of a view is affected. Bindings, commands, and `WhenAnyValue` work. `ReactiveUI.WPF` is not affected.

Use one of these ways:

- Do the work of `WhenActivated` yourself. Create the bindings in `OnHandleCreated`, and dispose them in `OnHandleDestroyed`. When the view model has its own `WhenActivated` block, call `ViewModel.Activator.Activate()` in `OnHandleCreated`, and dispose the result in `OnHandleDestroyed`. The bindings then also stay active while the form is hidden. `WhenActivated` ends them when the form is hidden and creates them again when it is shown. The [Windows Forms example](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/src/CP.ReactiveUI.Primitives.Windows.Example.FormsExample/OperationsCenterForm.cs) connects its bindings this way.
- Keep `WhenActivated`, and register your own `IActivationForViewFetcher` when your application starts. Return a number above 10 from `GetAffinityForView` for your controls, so that ReactiveUI takes your class. Return a stream from `GetActivationForView` that reports `true` in the event `HandleCreated`, the value of `Visible` in the event `VisibleChanged`, and `false` in the event `HandleDestroyed`. Report a value only when it is different from the last one.

## Features

The packages cover these areas of a Windows application. Each link leads to a section of this page or to a guide.

| Area | What you can do | Main types | Details |
| --- | --- | --- | --- |
| Clipboard | Read, write, and observe text, files, images, and your own formats | `ClipboardNative` | [Clipboard](#clipboard) |
| Windows of any application | Find, read, move, scroll, and copy windows, and observe them | `InteropWindowQueryExtensions`, `IInteropWindow`, `WinEventHook` | [Desktop Windows](#desktop-windows) |
| Your own windows | Save and restore the placement, keep a window on top, hide it from screen captures, move it to another virtual desktop | `WindowsExtensions`, `FormsExtensions`, `InteropWindowStateExtensions`, `VirtualDesktopExtensions` | [Windows guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/appearance-and-windows.md) |
| Theme and accessibility | Follow the light and dark mode, the accent color, contrast themes, the text size, and the animation setting | `ThemeMonitor`, `AccessibilityMonitor` | [Appearance](#appearance-and-accessibility) |
| Title bar and material | Set a dark title bar, your own colors, round corners, Mica, and live thumbnails | `DwmApi` | [Desktop Composition](#desktop-composition) |
| Displays and DPI | Read the monitors, observe changes, and scale windows and images | `DisplayTopology`, `DpiHandler`, `BitmapScaleHandler` | [Display And DPI](#display-and-dpi) |
| Icons, cursors, and previews | Extract and write icons, capture the cursor, and get the preview of a file | `IconHelper`, `CursorHelper`, `FileThumbnail` | [Icons](#icons-cursors-and-shell-images) |
| File and folder dialogs | Let the user select files and folders | `FileDialog`, `FileOpenDialogBuilder` | [Shell Dialogs](#shell-dialogs) |
| Notification area | Show an icon with a menu and balloons, and check whether the user can see a notification | `NotificationIcon`, `UserNotificationMonitor` | [Notifications](#notifications-and-app-bars) |
| Attention and app bars | Flash a window, and dock a window to an edge of the screen | `WindowAttention`, `AppBarExtensions` | [App bars](#notifications-and-app-bars) |
| Taskbar | Show progress, a small icon, and thumbnail buttons, fill the jump list, and group windows | `TaskbarButton`, `JumpList`, `AppUserModelId`, `TaskbarMonitor` | [Taskbar](#taskbar-and-jump-lists) |
| Keyboard and mouse | Observe and suppress the input of all applications, detect key combinations, and send input | `KeyboardHook`, `MouseHook`, `KeyboardInputGenerator`, `MouseInputGenerator` | [Hooks](#keyboard-and-mouse-hooks) |
| Hot keys and user activity | Register global hot keys, and observe the lock keys, the keyboard layout, and the time without input | `HotKeys`, `LockKeys`, `KeyboardLayouts`, `NativeInput` | [Hot keys](#hot-keys-touch-pen-and-controllers) |
| Touch, pen, and media keys | Get touch, pen, and media keys in Windows Forms | `PointerInputFormsExtensions`, `AppCommandFormsExtensions` | [Touch and pen](#hot-keys-touch-pen-and-controllers) |
| Game controllers | Read and observe the buttons, sticks, and battery of a controller, and let it vibrate | `GameControllers` | [Controllers](#hot-keys-touch-pen-and-controllers) |
| Devices and raw input | Observe devices and volumes, and tell several keyboards and mice apart | `DeviceNotification`, `RawInputMonitor` | [Devices](#devices-and-raw-input) |
| Start of the application | Keep a single instance, and start at sign-in | `SingleInstance`, `StartupRegistration` | [Application lifecycle](#application-lifecycle-and-console) |
| Crash and shutdown | Write crash dumps, restart after a crash or an update, and save data before the session ends | `CrashDump`, `ApplicationRestartManager`, `ShutdownBlockReason` | [Restart](#application-restart-and-end-session), [crash dumps](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/application-lifecycle.md#write-crash-dumps) |
| Console | Handle Ctrl+C and the end of the window, and give an application with windows a console | `ConsoleControl`, `ConsoleWindow` | [Console](#application-lifecycle-and-console) |
| Power | Observe suspend, resume, the battery, and the display, keep the computer awake, and start power commands | `PowerBroadcastListener`, `PowerSettingListener`, `PowerRequest`, `PowerManagementApi` | [Power](#power-timers-and-multimedia) |
| Timers and sounds | Use timers that wake the computer, and play sounds | `WaitableTimer`, `WinMm` | [Timers](#power-timers-and-multimedia) |
| Processes | Open files and web pages, run commands and get their output, limit processes, and ask for administrator rights | `ShellLauncher`, `ProcessCommand`, `ProcessJob`, `ProcessElevation` | [Processes](#processes) |
| Files | Watch folders, wait for complete files, copy and delete like Explorer, and find known folders | `FileSystemMonitor`, `ShellFileOperationBuilder`, `RecycleBin`, `KnownFolderPaths` | [Files](#files-and-shell) |
| Explorer | Write shortcuts, register file types, read file properties, and observe changes of the shell | `ShellShortcut`, `ApplicationAssociations`, `FileAssociations`, `ShellFileProperties`, `ShellChangeMonitor` | [Shell](#files-and-shell) |
| Audio | List devices, observe and change the volume, and mute single applications | `AudioDevices`, `AudioTarget` | [Audio](#audio-networks-and-wi-fi) |
| Networks and Wi-Fi | Observe the internet access, its cost, and the connected networks, and scan for Wi-Fi networks | `NetworkMonitoring`, `WirelessMonitoring` | [Networks](#audio-networks-and-wi-fi) |
| System monitoring | Read CPU, memory, processes, disks, GPU, temperatures, battery, and brightness | `WindowsSystem`, `CpuMonitoring`, `ProcessMonitoring` | [Monitoring](#windows-system-monitoring-and-task-manager-applications) |
| WMI and performance counters | Run WMI queries, observe WMI events, and read counters | `WindowsManagement`, `PerformanceCounterQuery` | [Monitoring guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/windows-system-monitoring.md) |
| Services and event logs | Observe and control services, and read and follow event logs | `ServiceMonitoring`, `EventLogMonitoring` | [Services](#services-event-logs-sessions-credentials-and-printers) |
| Sessions | Observe lock, sign-in, and Remote Desktop, for your own session or for all | `SessionMonitoring`, `WindowsSessionListener` | [Sessions](#services-event-logs-sessions-credentials-and-printers) |
| Credentials and protection | Store passwords, show the credential dialog, and read the state of the antivirus and the firewall | `CredentialStore`, `CredentialPrompt`, `SecurityCenter` | [Credentials](#services-event-logs-sessions-credentials-and-printers) |
| Printers | List printers, and follow the queue and its print jobs | `PrinterMonitoring` | [Printers](#services-event-logs-sessions-credentials-and-printers) |
| Installed software | List installed programs, and find the windows of Store apps | `InstallationInformation`, `AppQueryExtensions` | [Software](#software-inventory), [Store apps](#store-app-visibility) |
| Window messages | Get window messages without a window, and answer them | `SharedMessageWindow`, `MessageLoop` | [Messaging](#messaging-and-session-state) |
| Registry, locked files, and native values | Observe registry keys, find the applications that use a file, and use geometry, pixels, and safe handles | `RegistryMonitor`, `RestartManager`, `NativeRect`, `BitmapAccessor<TPixel>` | [Core](#core-native-primitives) |
| Citrix and web browser control | Read Citrix sessions, and host the `WebBrowser` control | `WinFrame`, `ExtendedWebBrowser` | [Integrations](#optional-integrations) |

Some features need a newer version of Windows. The sections and the guides name the version, and what happens on an earlier one. [What The Library Leaves Out](#what-the-library-leaves-out) names related features of Windows that the packages do not have.

## Quick start

This program reads the memory load once. Then it reports the clipboard formats and the displays, first the current ones and then each change, until you press Enter:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

// Read a value once.
MemorySample memory = MemoryMonitoring.Capture();
Console.WriteLine($"Memory in use: {memory.MemoryLoadPercent:F0} %");

// Observe changes until the subscriptions are disposed.
using IDisposable clipboard = ClipboardNative.ClipboardUpdateEvents.Subscribe(
    update => Console.WriteLine($"Clipboard: {string.Join(", ", update.Formats)}"),
    error => Console.Error.WriteLine(error.Message));
using IDisposable displays = DisplayTopology.ObserveChanges().Subscribe(
    current => Console.WriteLine($"{current.Count} displays"));

Console.WriteLine("Press Enter to exit.");
Console.ReadLine();
```

`using ReactiveUI.Primitives;` provides the `Subscribe` overloads that take delegates, and operators such as `Where` and `Select`. Every observable sample on this page needs it. With the `.Reactive` package, import `System` and `System.Reactive.Linq` in its place.

The other samples on this page are parts of a program:

- They need implicit usings, as in the project file above. With nullable reference types turned on, some of them give warnings.
- A console application must keep running while it observes something. Wait with `Console.ReadLine()` as above. Hooks and WinEvents need a [message loop](#keyboard-and-mouse-hooks) in its place.
- `myForm` is a Windows Forms `Form` of your application, and `myWindow` is a WPF `Window`.
- When a sample stores a subscription in a variable without `using`, dispose it when you do not need it any more.

Each feature has its own namespace below `CP.ReactiveUI.Primitives.Windows.Desktop`:

| Feature | Namespace suffix |
| --- | --- |
| [Clipboard](#clipboard) | `.Clipboard` |
| [Devices and raw input](#devices-and-raw-input) | `.Devices`, `.Input` |
| [Keyboard and mouse hooks](#keyboard-and-mouse-hooks) | `.Input.Keyboard`, `.Input.Mouse`, `.Input.Enums` |
| [Hot keys, touch, pen, and controllers](#hot-keys-touch-pen-and-controllers) | `.Input`, `.Input.Keyboard`, `.Input.Pointers`, `.Input.Controllers` |
| [Display and DPI](#display-and-dpi) | `.Display`, `.Display.Dpi` |
| [Theme and accessibility](#appearance-and-accessibility) | `.Appearance` |
| [Windows and WinEvents](#desktop-windows) | `.Windows` |
| [WPF windows and Windows Forms forms](#shell-dialog-window-and-ui-framework-extensions) | `.Windows` |
| [Window messages and sessions](#messaging-and-session-state) | `.Messaging` |
| [Notification icon](#notifications-and-app-bars) | `.Shell.Notifications` |
| [Window attention and app bars](#notifications-and-app-bars) | `.Shell.Taskbar` |
| [Taskbar and jump lists](#taskbar-and-jump-lists) | `.Shell.Taskbar` |
| [Dialogs](#shell-dialogs) | `.Shell.Dialogs` |
| [Icons and cursors](#icons-cursors-and-shell-images) | `.Shell.Icons` |
| [Files and shell](#files-and-shell) | `.Shell.Files`, `.Shell.Associations` |
| [Processes](#processes) | `.Processes` |
| [Power, timers, and multimedia](#power-timers-and-multimedia) | `.Power`, `.Media` |
| [Audio](#audio-networks-and-wi-fi) | `.Media` |
| [Restart and end session](#application-restart-and-end-session) | `.Lifecycle` |
| [Single instance, start at sign-in, and crash dumps](#application-lifecycle-and-console) | `.Lifecycle` |
| [Console](#application-lifecycle-and-console) | `.Terminal` |
| [System monitoring](#windows-system-monitoring-and-task-manager-applications) | `.SystemMonitoring` |
| [Networks and Wi-Fi](#audio-networks-and-wi-fi) | `.SystemMonitoring` |
| [Services, event logs, and sessions](#services-event-logs-sessions-credentials-and-printers) | `.SystemMonitoring` |
| [Credentials and Security Center](#services-event-logs-sessions-credentials-and-printers) | `.Security` |
| [Printers](#services-event-logs-sessions-credentials-and-printers) | `.Printing` |
| [Store apps](#store-app-visibility) | `.Apps` |
| [Desktop composition](#desktop-composition) | `.Composition` |
| [Installed software](#software-inventory) | `.Software` |

Enumerations and structures are often one level deeper, in `.Enums` and `.Structs`. Values that several features use, such as `NativeRect`, are in the namespaces of the [Core package](#core-native-primitives). The Citrix and `WebBrowser` helpers are in the [Integrations package](#optional-integrations).

## Reactive Conventions

The names tell you how a member behaves:

| Name shape | Meaning |
| --- | --- |
| `Observe...()` | Returns an `IObservable<T>`. Nothing is registered with Windows until you subscribe. Dispose the subscription to detach the listener. |
| `...Events`, `...Changes`, or `...Requests` | A stream that all subscribers in the process share, usually backed by a hidden message window or a native hook. |
| `Get...()`, `Capture()`, and properties | Read a value once, without a subscription. |
| `Set...()` and command verbs | Run a native command or change a state immediately. |
| `Try...()` | Report an expected failure as `false` instead of an exception. |

Streams are ordinary `IObservable<T>` values. A shared stream registers with Windows for its first subscriber and releases the registration when the last subscription is disposed. The periodic streams, such as `MemoryMonitoring.Observe(interval)`, do separate work for each subscriber.

## Lifecycle, Threading, And Errors

Dispose every subscription and every object that implements `IDisposable`. Hooks, message windows, clipboard tokens, timers, DPI handlers, COM wrappers, and safe handles hold native resources until then.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using ReactiveUI.Primitives;

IDisposable subscription = ClipboardNative.ClipboardUpdateEvents.Subscribe(
    update => Console.WriteLine(update.Id),
    error => Console.Error.WriteLine(error.Message));

// When you do not need the updates any more:
subscription.Dispose();
```

### Threads

No stream moves its events to your UI thread. The source decides on which thread your observer runs:

| Source | Thread of the observer |
| --- | --- |
| Window messages: `SharedMessageWindow`, clipboard, devices, raw input, power, `WindowsSessionListener`, end of session, environment and display changes | The background thread of the shared message window. Return quickly, because a slow observer delays all of these streams. |
| `ThemeMonitor`, `AccessibilityMonitor`, `HotKeys`, `TaskbarMonitor.ObserveCreated()`, `ShellChangeMonitor`, and the events and menu of a `NotificationIcon` | The same background thread. |
| `KeyboardHook`, `MouseHook`, `WinEventHook`, and `ObservePlacementChanges()`, `ObserveCloakedChanges()`, and the other streams of an `IInteropWindow` | The thread of the first subscriber. It must run a message loop. |
| Streams of a Windows Forms control or a WPF window: `ObserveWindowMessages()`, `ObserveDpiChanges()`, `ObservePointerInput()`, `ObserveAppCommands()`, `DockToEdge(...)`, `ObserveThumbnailButtonClicks()` | The UI thread of the control or window. |
| Every stream that takes an interval, `WindowsSystem.Monitor()`, `LockKeys`, `KeyboardLayouts`, `ObserveUserActivity(...)`, `GameControllers` | A thread pool thread. |
| `RegistryMonitor`, `WaitableTimer`, `SingleInstance`, `StartupRegistration`, `ProcessMonitoring.ObserveExit(...)`, `FileSystemMonitor`, `KnownFolderPaths`, `FileAssociations`, `ServiceMonitoring.ObserveStatus(...)`, `EventLogMonitoring`, `SessionMonitoring`, `PrinterMonitoring`, `SecurityCenter`, `TaskbarMonitor.ObserveChanges()`, `NotificationIcon.ObserveShown()`, `WindowsEnumerator` | A thread pool thread. |
| `WindowsManagement.ObserveChanges(...)`, `AudioDevices`, `AudioTarget.ObserveDevice()` and `ObserveVolume()`, `NetworkMonitoring.ObserveConnectivity()` and `ObserveNetworks()`, `WirelessMonitoring.ObserveChanges()`, `ProcessCommand`, `ProcessJob`, `ShellFileOperationBuilder` | A background thread that belongs to the stream. |
| `NetworkMonitoring.ObserveAddressChanges()`, `ObserveAvailabilityChanges()` | The thread on which .NET reports network changes. |
| `ConsoleControl.ObserveSignals()` | A thread that Windows makes for each signal. Windows waits for your observer. |
| `KeepSystemAwake(...)`, `KeepDisplayOn(...)`, `ShowOnTaskbar(...)`, `ShowActivityOnTaskbar(...)` on your own stream | The thread of your stream. |

[Optional Integrations](#optional-integrations) names the threads of the Citrix streams.

Some streams use two of these threads:

- `UserNotificationMonitor` uses the thread of the shared message window and the thread pool.
- `EventLogMonitoring.ObserveAfter(...)` delivers the stored events on a thread that belongs to the subscription, and the new events on the thread pool.
- `PowerSettingListener` delivers its values on the thread of the shared message window, but reports a setting that Windows refuses on a thread pool thread.
- `HotKeys` delivers its values and the error for keys that Windows refuses on the thread of the shared message window. When Windows cannot send the request to that thread, for example because its message queue is full, the error arrives on a thread pool thread.
- `NotificationIcon.ObserveShown()` also uses the thread that hides or disposes the icon, and the thread of the shared message window when that window ends.
- `ProcessCommand` delivers the lines on threads that belong to the stream. The end of the program can arrive on a thread pool thread.
- `ThemeMonitor` and `AccessibilityMonitor` can deliver one more value on a thread pool thread, when the shared message window did not exist before the subscription.

A stream that starts with the current value can deliver that value while `Subscribe` runs, on the thread that subscribes. `DisplayTopology.ObserveChanges()`, `SharedMessageWindow.ObserveHandleChanges()`, `ThemeMonitor`, `AccessibilityMonitor`, `TaskbarMonitor.ObserveChanges()`, `ObserveForegroundWindow()`, `DockToEdge(...)`, `StartupRegistration`, `KnownFolderPaths`, `FileAssociations`, `UserNotificationMonitor`, `NotificationIcon.ObserveShown()`, and the streams for the audio devices, the volume, the connectivity, and the networks always do so. `ProcessCommand` reports the start of the program in the same way. `ClipboardUpdateEvents` does so when the shared message window already exists, and `DpiHandler.ObserveDpiChanges()` when the handler already knows the DPI. `RestartManager` closes or restarts the applications and delivers its progress while `Subscribe` runs.

Use `ObserveOn` to continue on the UI thread:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;

// Run this on the UI thread, for example in the Load event of the form.
SynchronizationContextSequencer uiThread = new(SynchronizationContext.Current);

IDisposable memory = MemoryMonitoring.Observe(TimeSpan.FromSeconds(1))
    .ObserveOn(uiThread)
    .Subscribe(sample => myForm.Text = $"{sample.MemoryLoadPercent:F0} %");
```

With the `.Reactive` package, pass the context itself: `.ObserveOn(SynchronizationContext.Current)`.

Use the common dialogs on an STA thread. Dispose a clipboard token on the thread that opened it.

### Errors

A method that runs once either returns `bool`, returns a nullable value where a missing value is normal, or throws an exception, usually a `Win32Exception`. A stream reports a failure through `OnError`, for example when Windows rejects the registration. Pass an error handler to `Subscribe`. Without one, a stream of Windows events only [logs](#logging) the exception, and other streams throw it on the thread that reports the failure, which can end the process.

The streams that use the shared message window end with a `Win32Exception` when Windows cannot create the window, and complete when the window is destroyed.

### Exceptions in your observer

Catch exceptions inside your observer. `OnError` is meant for failures of the source. What happens to an exception that your own `OnNext` throws depends on the stream:

| Stream | When your observer throws |
| --- | --- |
| Streams of Windows events, such as window messages, hooks, input, the clipboard, devices, displays, power, timers, sessions, the theme, the taskbar, notification icons, folders, file types, audio, networks, services, event logs, printers, the end of a process, and later starts of your application | Only your subscription ends. The exception is [logged](#logging) with event id 2300 and passed to your `OnError` handler. |
| `ProcessCommand.Observe()`, `ShellFileOperationBuilder.Observe()`, `DockToEdge(...)` | The same. The end of the subscription also ends the program, cancels the file operation, or gives the area of the screen back. |
| Streams that read a value again and again: every stream that takes an interval, `WindowsSystem.Monitor()`, `LockKeys`, `KeyboardLayouts`, `ObserveUserActivity(...)`, `GameControllers` | The exception is unhandled and ends the process. `UserNotificationMonitor.ObserveState(interval)` belongs to the first row. |
| `WindowsManagement.ObserveChanges(...)`, `RegistryMonitor` | The exception is unhandled and ends the process. |
| `KeepSystemAwake(...)`, `KeepDisplayOn(...)`, `ShowOnTaskbar(...)`, `ShowActivityOnTaskbar(...)` on your own stream | The subscription ends, and the exception reaches the code that produced the value. |
| `WindowsEnumerator` | The enumeration stops, and the exception is passed to your `OnError` handler. |
| `ObserveWindowMessages()` of a control or window, `DpiHandler.ObserveDpiChanges()` | The exception reaches the UI thread, like one in an event handler. |

An operator such as `Where` ends the subscription first, and then your `OnError` handler does not get the exception. Some streams contain an operator themselves, for example `SystemSuspendingEvents`, `ObserveForegroundWindow()`, and `NotificationIcon.ObserveSelections()`. The log always has the exception.

After a stream ended, subscribe to the same observable again. For `ObserveWindowMessages()` of a control or window, call the method again.

## Logging

The packages write their diagnostics through [`Microsoft.Extensions.Logging`](https://learn.microsoft.com/dotnet/core/extensions/logging) and log nothing until you assign a logger factory. Assign it once when the application starts:

```csharp
using CP.ReactiveUI.Primitives.Windows;
using Microsoft.Extensions.Logging;

using ILoggerFactory loggerFactory = LoggerFactory.Create(static logging => logging
    .AddConsole()
    .AddFilter("CP.ReactiveUI.Primitives.Windows", LogLevel.Debug));

WindowsLogging.LoggerFactory = loggerFactory;
```

`AddConsole` comes from the `Microsoft.Extensions.Logging.Console` package. Any provider works, including Serilog, NLog, and OpenTelemetry. In an application that uses the generic host, assign the factory that the host already created:

```csharp
using CP.ReactiveUI.Primitives.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using IHost host = Host.CreateApplicationBuilder().Build();
WindowsLogging.LoggerFactory = host.Services.GetRequiredService<ILoggerFactory>();
```

The logger category is the full name of the type that wrote the entry, so filters on `CP.ReactiveUI.Primitives.Windows` cover every package. A factory that you assign later applies to all later messages. Assign `null` to turn logging off again. A message is lost when a provider cannot write it, for example after the host was disposed.

These are all entries of the packages:

| Event id | Level | Meaning |
| --- | --- | --- |
| 1000 | Debug | `SafeCurrentInputDesktopHandle` switched the thread to another desktop, or back to the earlier one. |
| 1001 | Error | `SafeCurrentInputDesktopHandle` could not switch the thread to a desktop. |
| 1002 | Error | `SafeCurrentInputDesktopHandle` could not open the desktop that gets the input. |
| 1003 | Error | A blur operation of `GdiPlusApi` failed. |
| 1004 | Error | A blur function of GDI+ is not available. `GdiPlusApi` does not try it again in this process. |
| 1005 | Warning | The device context of a `Graphics` object could not be released, or the object could not be disposed with it. |
| 2001 | Error | Windows refused to copy a window, and `PrintWindow(...)` returned null. |
| 2002, 2003 | Debug | The scroll information of a window, or the reason why Windows did not return it. |
| 2004 | Warning | A registry value of the installed software could not be read or converted and was left out. |
| 2005 | Warning | A registry key of the installed software could not be read and was skipped. |
| 2100 to 2110 | Debug | The DPI messages, the DPI changes, and the DPI awareness that the library handled. |
| 2200 | Warning | Windows did not release the registration for raw input. |
| 2202 | Warning | Windows did not return a raw input record, and the event was skipped. |
| 2300 | Error | An observer of Windows events [threw an exception](#exceptions-in-your-observer), or did not handle an error of its stream. |
| 2400 | Warning | A clipboard update was skipped because another application had the clipboard open. |
| 2500 | Warning | The connection of a later start of a [single-instance application](#application-lifecycle-and-console) failed. |
| 2510 | Error | A crash dump could not be written, or an old one could not be deleted. |
| 3000 | Warning | `WinFrame.IsAvailable` returned `false`, because the Citrix API could not be used. This is normal on a computer without Citrix. |
| 3100 | Warning | A folder that `FileSystemMonitor` watches is no longer available. The monitor tries again. |
| 3300 | Debug | A connected network was left out of the list, because Windows could not describe it. This is normal when the network was removed at that moment. |

## Native AOT And Trimming

On .NET 10 and later all packages are marked as AOT compatible. CI publishes a test program that uses the Core, desktop, and Integrations packages as a native executable, and runs it on Windows. Turn on Native AOT in your application project:

```xml
<PropertyGroup>
  <PublishAot>true</PublishAot>
</PropertyGroup>
```

```powershell
dotnet publish -c Release -r win-x64
```

The result runs without a .NET installation. Publishing needs the "Desktop development with C++" workload of Visual Studio for the native linker.

Some members need features that a trimmed or Native AOT application does not have:

- WPF doesn't support trimming or Native AOT, and the .NET SDK refuses to publish a project with `UseWPF` that way (error NETSDK1168). Members that accept or return WPF types, such as `WindowsExtensions`, `WindowDpiExtensions`, and `WinProcHandler`, work only in an application that runs on the .NET runtime. Use `SharedMessageWindow` to receive window messages in a native application.
- Windows Forms doesn't officially support trimming, and the SDK refuses a project with `UseWindowsForms` (error NETSDK1175).
- An application that is trimmed without Native AOT (`PublishTrimmed`) contains parts of the WPF and Windows Forms assemblies, and the publish step reports IL2104 warnings about them. Native AOT leaves them out.
- `ExtendedWebBrowser` hosts the legacy WinForms `WebBrowser` control, which needs the built-in COM support that Native AOT leaves out. The build warns when you use it.
- `BitmapScaleHandler.WithComponentResourceManager` reads component resources with reflection. The build warns when you use it. Use `BitmapScaleHandler.Create` with a provider that opens the image from a manifest resource stream.

## Upgrading

Version 3.0.0 only adds features and removes nothing from 2.1.0. The new major version stands for the size of the release. A few members behave slightly differently. For example, `RegistryMonitor` also reports a change that happens while your observer runs. The [upgrading guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/upgrading.md#from-210) lists them.

The rest of this section is for an upgrade from version 2.0.0. The [upgrading guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/upgrading.md) lists the changes since that version by feature, with the code to change. Update all packages of the family together, and rebuild every assembly that was compiled against 2.0.0, because some enumeration values changed.

Two dependencies were replaced to support Native AOT:

- **log4net.** The packages now write to `Microsoft.Extensions.Logging`. A log4net configuration no longer affects them, so assign [`WindowsLogging.LoggerFactory`](#logging) to receive the same diagnostics.
- **System.Management.** WMI access now uses generated COM bindings. `WindowsManagement.ObserveChanges` and `BrightnessPanel.SetBrightness` report `WindowsManagementException` or `UnauthorizedAccessException` where they reported `ManagementException`.

If your application used either library through these packages, add your own reference to it.

Most applications also meet some of these changes:

- **`ReactiveUI.Primitives` 11.2.0.** The packages need this version or a later one. Update your own reference if you have one.
- **Exceptions in observers.** An exception that your observer throws in a polling stream or a WMI stream ends the process. In a stream of Windows events, such as a hook, it ends your subscription and is logged. Handle exceptions inside your observer.
- **`MonitorFrom`.** The members now do what their names say. To keep the earlier result, use `DefaultToNearest` in place of `DefaultToPrimary`, and `DefaultToPrimary` in place of `DefaultToNull`.
- **`ApplicationRestartManager.ObserveEndSessionMessages`.** The handlers are now called. Return `true` from `onQuerySession` to let the session end, and `false` to refuse.
- **`RawInputMonitor.ObserveRawInput`.** The stream has only the events of the devices that you name.
- **`InstallationInformation.InstalledSoftware`.** The result also has 32-bit programs and the programs of the current user, and can contain a program more than once.
- **`NativeSize` as text.** The converter writes `width,height`. Text that 2.0.0 saved has the height first.

## Fluent operations and observable results

`WindowsOperation.From` wraps a synchronous function or action in an operation that runs later. Each call and each subscription runs it once.

| API | Purpose |
| --- | --- |
| `WindowsOperation.From(...)` | Create an operation from a function that returns a value, or from an action. |
| `Capture()` | Run the operation immediately and return its result. Exceptions are thrown. |
| `Observe()` | Return a cold `IObservable<T>` that runs the operation for each subscriber. Exceptions reach `OnError`. |
| `Select(...)`, `Do(...)` | Transform the result, or add an action. |
| `WindowsOperation.FromTask(...)` | Create an operation from a function that returns a task. It emits the result of the task. |
| `ExecuteAsync(...)` | Run a task-based operation and await its result. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Operations;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

var readMemory = WindowsOperation.From(MemoryMonitoring.Capture)
    .Select(memory => memory.UsedPhysicalBytes)
    .Do(bytes => Console.WriteLine($"Used memory: {bytes:N0} bytes"));

ulong usedBytes = readMemory.Capture();

using var subscription = readMemory.Observe().Subscribe(
    bytes => Console.WriteLine(bytes),
    error => Console.Error.WriteLine(error.Message));
```

A subscription is a request to run the operation. If you subscribe twice to a command, it runs twice. To follow a value that changes, use an `Observe...` stream such as `WindowsSystem.Monitor()` instead of running an operation repeatedly.

Dialogs, input, the clipboard, and the system monitoring commands have ready-made operations: `AsOperation()` on the dialog builders, `InputOperations`, `ClipboardObservation.Read` and `Write`, and methods such as `SetBrightnessOperation` and `StartOperation`:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs;
using ReactiveUI.Primitives;

// Subscribe on the STA UI thread of the application.
var chooseFile = new FileOpenDialogBuilder()
    .AddFilter("Text files", "*.txt")
    .AsOperation();

using var selection = chooseFile.Observe().Subscribe(
    result => Console.WriteLine(result.WasCancelled ? "Cancelled" : result.SelectedPath),
    error => Console.Error.WriteLine(error.Message));
```

A task-based operation gets a `CancellationToken`. Pass it on, so that disposing the subscription cancels the work. Convert a `ValueTask<T>` with `AsTask()`.

```csharp
using CP.ReactiveUI.Primitives.Windows.Operations;
using ReactiveUI.Primitives;
using System.IO;

var readHosts = WindowsOperation.FromTask(static token =>
    File.ReadAllTextAsync(@"C:\Windows\System32\drivers\etc\hosts", token));

string hosts = await readHosts.ExecuteAsync();

// Keep the subscription until the text has arrived. Disposing it cancels the read.
IDisposable reading = readHosts.Observe().Subscribe(
    text => Console.WriteLine(text.Length),
    error => Console.Error.WriteLine(error.Message));
```

A synchronous operation runs on the thread that calls `Capture()` or subscribes. A task-based operation can continue on another thread. Operations don't switch to a UI thread and don't run a message loop. Objects that you pass to an operation, and disposable results that it returns, are yours to dispose.

## Windows system monitoring and Task Manager applications

The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` reads CPU, memory, process, network, disk, GPU, hardware, thermal, battery, power plan, brightness, and Windows service information. It also gives access to English performance counters and to WMI queries and events.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

var monitor = WindowsSystem.Monitor()
    .WithCpu().WithMemory().WithProcesses()
    .WithNetwork().WithStorage().WithGraphics()
    .WithPower().WithHardware().WithServices()
    .Every(TimeSpan.FromSeconds(1));

using var subscription = monitor.Observe().Subscribe(snapshot =>
{
    if (snapshot.Memory.IsAvailable)
    {
        Console.WriteLine(snapshot.Memory.Value.UsedPhysicalBytes);
    }
});

Console.WriteLine("Press Enter to exit.");
Console.ReadLine();
```

- Each category of a snapshot is a `MonitoringResult<T>`. Check `IsAvailable` before you use `Value`. `Status` and `Error` tell why a value is missing. A category that fails does not affect the others. A category that reads WMI is available also when its query failed, see [Failed WMI queries](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/windows-system-monitoring.md#failed-wmi-queries).
- Each subscriber has its own sampler and rate history. Samples are read on the thread pool and never overlap. The interval starts when the previous sample was delivered.
- Rates, such as the CPU load, need two samples. They are missing in the first snapshot.
- The hardware inventory is read every five minutes, and thermal zones and services every thirty seconds. `RefreshHardwareEvery` and `RefreshThermalsEvery` change the first two.
- An exception in your observer is unhandled and ends the process, so catch it there.

The same namespace has streams for [one service, event logs, and sessions](#services-event-logs-sessions-credentials-and-printers), for the [internet access, networks, and Wi-Fi](#audio-networks-and-wi-fi), for the [free space of a folder](#files-and-shell), and for the [start and end of processes](#processes).

Each category can also be read alone, for example with `MemoryMonitoring.Capture()` or `CpuMonitoring.Observe(interval)`. `CpuTopologyMonitoring.Capture()` returns the CPU sets of Windows 10 and later: processor group, logical processor, core, cache and NUMA indices, efficiency class, and parking state. On older systems its status is `Unavailable`.

The [monitoring guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/windows-system-monitoring.md) describes all categories, the commands for processes, services, power plans, and brightness, WMI access, performance counters, sensor providers, and the limits of the hardware information. The [WPF Task Manager example](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/src/CP.ReactiveUI.Primitives.Windows.Example.TaskManager/README.md) shows per-core graphs, memory history, a sortable process table, hardware, GPU, network and disk views, and power plan selection:

```powershell
dotnet run --project src/CP.ReactiveUI.Primitives.Windows.Example.TaskManager/CP.ReactiveUI.Primitives.Windows.Example.TaskManager.csproj --framework net10.0-windows10.0.19041.0
```

## Package API

The sections below describe each feature with its main members and a sample.

The [complete function reference](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api-reference-generated.md) lists every public member of the four packages with its signature, a description, and a C# example, grouped by namespace. Its index is [part of this page](#public-callable-api-reference). The examples expect that you supply valid receivers, handles, callbacks, and buffers. The [inventory manifest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api-reference-manifest.json) contains the same members for tools.

### Core Native Primitives

Package: `CP.ReactiveUI.Primitives.Windows.Core`. The other three packages install it. The namespaces in the table start with `CP.ReactiveUI.Primitives.Windows`.

Core provides reusable interop building blocks:

| Area | Namespace | Main APIs |
| --- | --- | --- |
| Geometry | `.Native.Structs`, `.Native.Extensions` | `NativePoint`, `NativeSize`, `NativeRect`, and their `Float` variants. They convert implicitly to the `System.Drawing` and WPF types, and from `Point`, `Size`, and `Rectangle` of `System.Drawing`. Extension methods such as `Contains`, `Intersect`, `Union`, `Offset`, and `Inflate` return a new value. |
| Text for settings files | `.Native.TypeConverters` | `NativePointTypeConverter` (`x,y`), `NativeSizeTypeConverter` (`width,height`), `NativeRectTypeConverter` (`x,y,width,height`). The text does not depend on the culture. |
| Pixels | `.Native`, `.Native.Structs.PixelFormats` | `BitmapAccessor<TPixel>` with `Bgra32`, `Bgr24`, or `Indexed8` pixels, and the `Bitmap` extension method `ProcessPixelRows<TPixel>(...)`. |
| Win32 status | `.Native`, `.Native.Extensions` | `Win32.GetLastErrorCode()`, `Win32.GetMessage(...)`, `Win32.GetHResult(...)`, and `Succeeded()`, `Failed()`, and `ThrowOnFailure()` for an `HResult`. |
| Windows version | `.Native` | `WindowsVersion.WinVersion`, `IsWindows10OrLater`, `IsWindows11OrLater`, `IsWindows10BuildOrLater(int)`. They report the real version, whatever the application manifest says. `IsWindows10` is also true on Windows 11. |
| Kernel32 | `.Native.Kernel` | `Kernel32Api.GetProcessPath(int)` (null when the process cannot be opened), `PreventDllHijacking()`, `AttachConsole()`, `AllocConsole()`, `FreeConsole()`, `PackageInfo.CurrentPackageFullName` (null for an application without a package), and `PsApi`. |
| Restart Manager | `.Native.Kernel` | `RestartManager` finds, closes, and restarts the applications that use a file. |
| Registry and security | `.Native.Security` | `RegistryMonitor.ObserveChanges(...)`, and `Advapi32Api.CurrentSessionId`, which returns the security identifier (SID) of the logon session. |
| User32 | `.Native.UserInterface` | `User32Api.EnumDisplays()`, `GetSystemMetrics(...)`, `GetCursorLocation()`, `GetText(IntPtr)`, `GetTextFromWindow(IntPtr)`, `TrySendMessage(...)`, `SetWindowDisplayAffinity(...)`. |
| Shell32 | `.Native.Shell` | `Shell32Api.TaskbarPosition`, `TaskbarState`, `SetTaskbarState(...)`, `RegisterAppBar(...)`, `UnregisterAppBar(...)`, `GetIconCount(...)`. |
| GDI and GDI+ | `.Native.Gdi` | `Gdi32Api`, `GdiPlusApi.ApplyBlur(...)` and `DrawWithBlur(...)`, and the `Graphics` extension methods `BitBlt(...)` and `StretchBlt(...)`. The blur methods return false when GDI+ cannot apply the blur. Windows 10 and later need a radius of at least 20. |
| Safe handles | `.Native.Gdi.SafeHandles`, `.Native.Shell.SafeHandles`, `.Native.UserInterface.SafeHandles` | Handles that release bitmaps, regions, device contexts, selected objects, and icons when you dispose them. |
| COM | `.Interop.Com` | `DisposableCom.Create(comObject)` releases a COM object on `Dispose`. `OleAut32Api.GetActiveObject(progId)` returns a running COM server, or null. `Ole32Api`, `IOleWindow`, `IOleCommandTarget`, `ComProgIdAttribute`. |

Read the Windows version, the last Win32 error, and the monitors. Call `GetLastErrorCode()` directly after the native call that failed:

```csharp
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Extensions;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

Console.WriteLine($"Windows {WindowsVersion.WinVersion}, Windows 11 or later: {WindowsVersion.IsWindows11OrLater}");

Win32Error error = Win32.GetLastErrorCode();
Console.WriteLine($"{error}: {Win32.GetMessage(error)}");

int screenWidth = User32Api.GetSystemMetrics(SystemMetric.SM_CXSCREEN);

NativeRect selection = new(left: 100, top: 100, width: 800, height: 600);
foreach (DisplayInfo display in User32Api.EnumDisplays())
{
    NativeRect visible = display.WorkingArea.Intersect(selection);
    Console.WriteLine($"{display.DeviceName}: {display.Bounds}, shows {visible.Size} of the selection");
}
```

`BitmapAccessor<TPixel>` locks the bitmap until you dispose it. The constructor throws `NotSupportedException` when the pixel format of the bitmap does not match the pixel type: `Bgra32` needs a 32-bit format, `Bgr24` needs `Format24bppRgb`, and `Indexed8` needs `Format8bppIndexed`. Pass `readOnly: true` when you only read. Do not use a row after the accessor is disposed.

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

using Bitmap bitmap = new(200, 100);
using BitmapAccessor<Bgra32> accessor = new(bitmap);

accessor.ProcessRows(static (_, row) => row.Fill(new Bgra32(r: 255, g: 0, b: 0)));
```

`RegistryMonitor.ObserveChanges(...)` reports that something changed in a key or in one of its subkeys. It does not say which value changed, so read the values again. The changes arrive on a thread-pool thread. The next change is watched before your observer runs. A change that happens while your observer runs is reported after it returns, and calls of your observer never overlap. The stream ends with a `Win32Exception` when the key cannot be opened. Its `NativeErrorCode` is 2 when the key does not exist.

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using Microsoft.Win32;
using ReactiveUI.Primitives;

IDisposable changes = RegistryMonitor.ObserveChanges(
    RegistryHive.CurrentUser,
    @"Software\MyCompany\MyApp",
    RegistryNotifyFilter.ChangeName | RegistryNotifyFilter.ChangeLastSet)
    .Subscribe(
        _ => Console.WriteLine("A key or a value changed."),
        error => Console.WriteLine($"The key cannot be watched: {error.Message}"));
```

`RestartManager` lists the applications and services that use a file. `Shutdown()` closes them and `Restart()` starts them again. Both calls block until they finish. Another thread can stop them with `CancelCurrentTask()`. All methods throw `Win32Exception` when Windows reports an error. Dispose the session to end it.

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs;

using RestartManager session = RestartManager.CreateSession();
session.RegisterFile(@"C:\Program Files\MyApp\MyApp.Plugin.dll");

foreach (RmProcessInfo application in session.GetProcessesUsingResources())
{
    Console.WriteLine($"{application.ApplicationName} (process {application.Process.ProcessId}) uses the file.");
}

// These calls close and start real applications.
// session.Shutdown(percent => Console.WriteLine($"{percent} %"));
// session.Restart();
```

Read the position and the state of the taskbar. To observe them, use [`TaskbarMonitor`](#taskbar-and-jump-lists):

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Shell;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;

AppBarData taskbar = Shell32Api.TaskbarPosition;
bool hidesItself = Shell32Api.TaskbarState.HasFlag(AppBarStates.AutoHide);

Console.WriteLine($"The taskbar is at the {taskbar.AppBarEdge} edge: {taskbar.Bounds}, auto-hide: {hidesItself}");
```

### Desktop Windows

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

The [windows guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/appearance-and-windows.md) describes the foreground window, the placement, virtual desktops, topmost windows, and screen captures. The [lifecycle guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/application-lifecycle.md#react-to-time-and-region-changes) describes the changes of the time and the region.

### Store App Visibility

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

### Display And DPI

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

#### DPI in your own window procedure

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

### Appearance And Accessibility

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

The [appearance guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/appearance-and-windows.md) describes all values, a complete form that follows the theme, the title bar and its materials, and the members for the placement, the virtual desktop, and the capture of a window.

### Notifications And App Bars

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

The [notification guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/notifications-and-app-bars.md) describes all events of the icon, your own menu, the content of a balloon, and app bars with Windows Forms and WPF.

### Taskbar And Jump Lists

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

The [taskbar guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/taskbar-and-jump-lists.md) describes thumbnail buttons, the progress of a stream, the identity of windows and processes, and your own categories of the jump list.

### Messaging And Session State

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Messaging`

Receive window messages without a window of your own, listen to the messages of a WPF or Windows Forms window, and observe session changes such as lock and unlock.

| API | Purpose |
| --- | --- |
| `SharedMessageWindow.WindowMessageEvents` | Observe all messages of a hidden top-level window. The window is created for the first subscriber and destroyed after the last one. |
| `SharedMessageWindow.ObserveWindowMessages(onSetup, onTeardown)` | The same stream, with two callbacks that receive the window handle. `onSetup` runs when the window is ready, `onTeardown` when the window is destroyed or you unsubscribe. Use them to register and unregister native notifications. An exception in a callback ends the stream with `OnError`. |
| `SharedMessageWindow.Handle`, `ObserveHandleChanges()` | The current window handle, or 0 when there is no window. The stream emits the current handle first. It does not create the window. |
| `Window.ObserveWindowMessages()`, `HwndSource.ObserveWindowMessages()`, `Control.ObserveWindowMessages()` | Observe the messages of a WPF window or a Windows Forms control as `WindowMessageInfo` values. The stream completes when the window or control is gone. |
| `WinProcHandler.Instance`, `WinProcHandlerHook` | Add an `HwndSourceHook` to a hidden WPF message window. `Subscribe(hook)` returns an `IDisposable` that removes it. |
| `WinProcListener` | Add an `HwndSourceHook` to a Windows Forms control. Dispose the listener to remove it. |
| `WindowsSessionListener` | Observe lock and unlock, logon and logoff, and other changes of your session. Pass `SessionListenerScope.AllSessions` for the sessions of all users. |
| `WindowsMessage.RegisterWindowsMessage(name)`, `GetWindowsMessage(id)` | Register a message name and get its id, or get the name of an id. `GetWindowsMessage` returns the number as text for a system message without a name, and `null` for a registered id (`0xC000` and higher) that does not exist. |
| `MessageLoop.ProcessMessages(cancellationToken)` | Run a message loop on the calling thread until you cancel the token, on any thread or in a callback. Other overloads run until the thread gets `WM_QUIT` or your handler returns `false`. A console application needs a loop for [hooks](#keyboard-and-mouse-hooks). |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using ReactiveUI.Primitives;

IDisposable messages = SharedMessageWindow.WindowMessageEvents
    .Where(message => message.Msg == WindowsMessages.WM_SETTINGCHANGE)
    .Subscribe(
        message => Console.WriteLine(message.Msg),
        error => Console.Error.WriteLine(error.Message));

IDisposable handleChanges = SharedMessageWindow.ObserveHandleChanges()
    .Subscribe(hwnd => Console.WriteLine($"Message window: {hwnd}"));
```

`WindowMessage` contains `Hwnd`, `Msg`, `WParam`, and `LParam`. Set `Handled` to `true` and `Result` to a value while your observer runs, to answer the message in place of the default window procedure.

`WindowsSessionListener` delivers events as soon as a stream has a subscriber:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using ReactiveUI.Primitives;

using WindowsSessionListener listener = new();

using IDisposable lockChanges = listener.ObserveSessionLockChanges().Subscribe(
    session => Console.WriteLine($"{session.EventType} for session {session.SessionId}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to exit.");
Console.ReadLine();
```

- `ObserveSessionChanges()` emits all session changes, `ObserveSessionLogonChanges()` only logon and logoff.
- `Pause()` drops events until `Resume()`. `Stop()` drops events until `Start()`. The subscribers stay connected. `Start()` also keeps the session registered while there is no subscriber.
- `Dispose()` completes the streams. After that, `Start()` and the `ObserveSession...` methods throw an `ObjectDisposedException`.
- When Windows rejects the registration, subscribers get an `InvalidOperationException` whose `InnerException` is the `Win32Exception`.
- To read who uses the computer and the state of each session, use [`SessionMonitoring`](#services-event-logs-sessions-credentials-and-printers).

### Clipboard

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard`

Read and write the clipboard, observe its changes, and supply content only when another application asks for it.

| API | Purpose |
| --- | --- |
| `ClipboardNative.HasFormat(...)`, `HasOwner`, `SequenceNumber` | Read the state of the clipboard without opening it. |
| `ClipboardNative.Access(...)`, `AccessAsync(...)` | Open the clipboard and return an `IClipboardAccessToken`. Other applications cannot use the clipboard until you dispose the token. |
| `ClipboardNative.ClipboardUpdateEvents` | Observe changes of the clipboard. The first subscriber gets the current formats at once. |
| `ClipboardNative.ClipboardRenderFormatRequests` | Observe the requests for content that you announced with `SetDelayedRenderedContent`. |
| `ClipboardObservation.ObserveText()`, `Observe(...)` | Observe the text, or a value that you read, after each change. |
| `ClipboardObservation.Read(...)`, `Write(...)` | Create a [deferred operation](#fluent-operations-and-observable-results) that opens the clipboard, reads or writes, and closes it. |
| `ClipboardStringExtensions` | `GetAsUnicodeString`, `SetAsUnicodeString`. |
| `ClipboardByteExtensions`, `ClipboardStreamExtensions` | `GetAsBytes`, `SetAsBytes`, `GetAsStream`, `TryGetAsStream`, `SetAsStream`. |
| `ClipboardFileExtensions` | `GetFileNames`, `SetFileNames` for file drop lists. |
| `ClipboardFormatExtensions` | Register and map formats, and list the available formats. |
| `ClipboardCloudExtensions` | Exclude content from the clipboard history, the cloud clipboard, or clipboard monitors. |
| `ClipboardMiscExtensions` | `ClearContents`, `SetDelayedRenderedContent`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

using (IClipboardAccessToken clipboard = ClipboardNative.Access())
{
    clipboard.ThrowWhenNoAccess();

    clipboard.ClearContents();
    clipboard.SetAsUnicodeString("Hello from CP.ReactiveUI.Primitives.Windows");
}

using (IClipboardAccessToken clipboard = ClipboardNative.Access())
{
    if (ClipboardNative.HasFormat((uint)StandardClipboardFormats.UnicodeText))
    {
        Console.WriteLine(clipboard.GetAsUnicodeString());
    }

    // The formats are read while you enumerate them, so do it before the token is disposed.
    Console.WriteLine(string.Join(", ", clipboard.AvailableFormats()));
}
```

`Access()` does not throw when the clipboard is in use. It waits up to 200 ms for another thread of your process and tries five more times, 100 ms apart, when another application has the clipboard open. After that it returns a token whose `CanAccess` is `false`, and each read or write throws a `ClipboardAccessDeniedException`. Overloads change the number of retries and the times. `AccessAsync` adds cancellation: it throws an `OperationCanceledException`. It waits on the calling thread, so don't call it from a thread that must stay responsive.

Dispose the token on the thread that opened it. Don't `await` other work while the token is open.

Call `ClearContents()` before you write, unless you add formats to your own content. Reading a format that is not on the clipboard throws a `Win32Exception`; check `HasFormat` first or use `TryGetAsStream`. The `Win32Exception` is also thrown when Windows rejects a write.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

using CancellationTokenSource cancellation = new(TimeSpan.FromSeconds(2));
using IClipboardAccessToken clipboard = await ClipboardNative.AccessAsync(cancellation.Token);

uint customFormat = ClipboardFormatExtensions.RegisterFormat("com.example.payload");
clipboard.ClearContents();
clipboard.SetAsBytes([1, 2, 3], customFormat);
byte[] payload = clipboard.GetAsBytes(customFormat);
```

Observe the clipboard:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using ReactiveUI.Primitives;

IDisposable updates = ClipboardNative.ClipboardUpdateEvents.Subscribe(
    update => Console.WriteLine($"Clipboard #{update.Id}: {string.Join(", ", update.Formats)}"),
    error => Console.Error.WriteLine(error.Message));

// Reports the text after the next change, or null when the clipboard has no text then.
IDisposable text = ClipboardObservation.ObserveText().Subscribe(
    value => Console.WriteLine(value ?? "(no text)"),
    error => Console.Error.WriteLine(error.Message));
```

`ObserveText()` and `Observe(...)` use `ClipboardUpdateEvents`. While another subscription is active in the process, a new one does not get the current content and waits for the next change. Read the current text yourself when you need it:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

string current = ClipboardObservation.Read(static clipboard =>
    ClipboardNative.HasFormat((uint)StandardClipboardFormats.UnicodeText) ? clipboard.GetAsUnicodeString() : null)
    .Capture();
```

The events arrive on the thread of the shared message window. An update is skipped and logged when another application keeps the clipboard open. `ObserveText()` and `Observe(...)` end with `OnError` when they cannot read the clipboard.

Announce a format and create its content only when an application pastes it:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using ReactiveUI.Primitives;

IDisposable rendering = ClipboardNative.ClipboardRenderFormatRequests.Subscribe(
    request =>
    {
        if (request.IsDestroyClipboard)
        {
            // The clipboard was emptied, so your content is not needed any more.
            return;
        }

        if (request.RenderAllFormats)
        {
            // The window that owns your content is closing. This token holds the clipboard open, so dispose it.
            using (request.AccessToken)
            {
                request.AccessToken.SetAsUnicodeString("Rendered on demand");
            }
        }
        else if (request.RequestedFormatId == (uint)StandardClipboardFormats.UnicodeText)
        {
            request.AccessToken.SetAsUnicodeString("Rendered on demand");
        }
    },
    error => Console.Error.WriteLine(error.Message));

using (IClipboardAccessToken clipboard = ClipboardNative.Access())
{
    clipboard.ClearContents();
    clipboard.SetDelayedRenderedContent(StandardClipboardFormats.UnicodeText);
}
```

Write the content inside the observer, because the other application waits for it. Keep the subscription for as long as you own the clipboard.

Keep a password out of the clipboard history and the cloud clipboard:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

using IClipboardAccessToken clipboard = ClipboardNative.Access();
clipboard.ClearContents();
clipboard.SetAsUnicodeString("secret");
clipboard.SetCloudClipboardOptions(
    canIncludeInHistory: false,
    canUploadToCloud: false,
    excludeFromMonitoring: true);
```

The exclusion from clipboard monitors is removed only by `ClearContents()`, not by a later call with `false`.

### Devices And Raw Input

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Devices`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input`

Observe devices and drives that are connected or removed, read raw keyboard, mouse, and HID input, and send input.

| API | Purpose |
| --- | --- |
| `DeviceNotification.DeviceNotificationEvents` | Observe all device notifications. |
| `DeviceNotification.ObserveDeviceNotifications(deviceClass)` | Observe the device interfaces of one `DeviceInterfaceClass`, and the events that belong to no class, such as those of drives. |
| `ObserveDeviceArrivals(...)`, `ObserveDeviceRemovals(...)` | Observe devices that are connected or removed. Without an argument they use `DeviceNotificationEvents`. |
| `ObserveVolumeChanges(...)`, `ObserveVolumeAdditions(...)`, `ObserveVolumeRemovals(...)` | Observe drives that are added or removed. |
| `RawInputMonitor.ObserveRawInput(devices)` | Observe the input of the given kinds of devices, also while your application is in the background. |
| `RawInputDeviceMonitor.GetDevicesSnapshot()` | Get the raw input devices by handle. |
| `RawInputDeviceMonitor.ObserveDeviceChanges(devices)` | Observe raw input devices that are connected or removed. |
| `RawInputApi` | Register raw input for a window of your own, and read raw input data and device information. |
| `NativeInput.SendInput(...)`, `LastInputTimeSpan`, `LastInputDateTime` | Send input records and return the number that were sent; get the time since the last user input. |
| `InputOperations` | [Deferred operations](#fluent-operations-and-observable-results) that send keys, move the mouse, or read the raw input devices. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
using CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums;
using ReactiveUI.Primitives;

IDisposable arrivals = DeviceNotification.ObserveDeviceArrivals().Subscribe(
    change => Console.WriteLine($"Arrived: {change.Device.DisplayName}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable usbRemovals = DeviceNotification
    .ObserveDeviceRemovals(DeviceNotification.ObserveDeviceNotifications(DeviceInterfaceClass.UsbDevice))
    .Subscribe(
        change => Console.WriteLine($"USB device removed: {change.Device.FriendlyDeviceName}"),
        error => Console.Error.WriteLine(error.Message));

IDisposable volumes = DeviceNotification.ObserveVolumeAdditions().Subscribe(
    change => Console.WriteLine($"Drive added: {change.Volume.Drives}"),
    error => Console.Error.WriteLine(error.Message));
```

A device can belong to several classes, so one device can cause several events. Use `ObserveDeviceNotifications(deviceClass)` to select a class, as in the sample. All device streams share one registration with Windows.

`DeviceNotificationEvents` also emits events that describe no device, such as `DevNodesChanged`. The `TryGetDevBroadcast...` methods of the event return `false` for them.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using ReactiveUI.Primitives;

foreach (RawInputDeviceInformation device in RawInputDeviceMonitor.GetDevicesSnapshot().Values)
{
    Console.WriteLine(device.DisplayName);
}

IDisposable keys = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).Subscribe(
    input => Console.WriteLine($"{input.RawInput.Device.Keyboard.VirtualKey}, foreground: {input.IsForeground}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable gamePad = RawInputMonitor.ObserveRawInput(RawInputDevices.GamePad).Subscribe(
    input => Console.WriteLine($"{input.HidData.Length} bytes"),
    error => Console.Error.WriteLine(error.Message));

IDisposable keyboards = RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.Keyboard).Subscribe(
    change => Console.WriteLine($"{(change.Added ? "Added" : "Removed")}: {change.DeviceInformation.DisplayName}"),
    error => Console.Error.WriteLine(error.Message));
```

- `ObserveRawInput` and `ObserveDeviceChanges` throw an `ArgumentNullException` for `null`, an `ArgumentException` when no device is given, and a `NotSupportedException` for an unknown device. A registration that Windows rejects reaches `OnError` as a `Win32Exception`.
- Calls with the same devices share one stream. The devices are registered for the first subscriber and released after the last one.
- Windows keeps one raw input registration per device kind and process. Don't combine these streams with your own `RawInputApi.RegisterRawInput` call for the same device.
- `HidData` holds all report bytes of a game pad, joystick, or other HID device. It is empty for a mouse or keyboard. `RawInput.Device.HID` tells the number and the size of the reports, and its `GetData()` returns at most the first 16 bytes.
- A removed device can be unknown to Windows. Its `DeviceInformation` then contains only the handle, and it is reported whatever devices you asked for.

### Keyboard And Mouse Hooks

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums` for the key and button names

See keyboard and mouse input of all applications, suppress it, react to key combinations, and generate input. For a few key combinations, use [`HotKeys`](#hot-keys-touch-pen-and-controllers), which needs no message loop.

| API | Purpose |
| --- | --- |
| `KeyboardHook.KeyboardHookEvents` | Observe all key presses and releases. |
| `KeyCombinationHandler`, `KeySequenceHandler`, `KeyOrCombinationHandler` | Detect keys that are pressed together, one after the other, or one of several combinations. |
| `KeyboardHookExtensions.Where(handler)` | Emit an event only when the handler detects its keys. |
| `MouseHook.MouseHookEvents` | Observe mouse moves, buttons, and the wheel. |
| `KeyboardInputGenerator` | Send keys: `KeyPresses`, `KeyCombinationPress`, `KeyDown`, `KeyUp`. |
| `MouseInputGenerator` | Send mouse input: `MouseClick`, `MouseDown`, `MouseUp`, `MoveMouse`, `MoveMouseWheel`, `MoveMouseHorizontalWheel`. |
| `KeyHelper` | Get the display name of a key in the language of the keyboard, and parse key names. |

Subscribe on a thread that runs a message loop, such as the UI thread of a WPF or Windows Forms application. The observer runs on that thread. Return quickly, because Windows waits for each hook before it delivers the input. All subscribers share one hook, which is removed after the last subscriber.

A console application runs the message loop itself:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using ReactiveUI.Primitives;

using CancellationTokenSource stop = new();
using IDisposable keyboard = KeyboardHook.KeyboardHookEvents.Subscribe(
    args =>
    {
        if (args.IsKeyDown && args.Key == VirtualKeyCode.F12)
        {
            // Hide the key from all other applications, and end the message loop.
            args.Handled = true;
            stop.Cancel();
        }
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press F12 to stop.");

// A WPF or Windows Forms application does not need this call.
MessageLoop.ProcessMessages(stop.Token);
```

React to key combinations and sequences:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

KeyCombinationHandler quickOpen = new(VirtualKeyCode.Control, VirtualKeyCode.Shift, VirtualKeyCode.KeyP);

IDisposable combination = KeyboardHook.KeyboardHookEvents.Where(quickOpen)
    .Subscribe(_ => Console.WriteLine("Ctrl+Shift+P"));

KeySequenceHandler copyLine = new(
    new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyK),
    new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyC))
{
    Timeout = TimeSpan.FromSeconds(2),
};

IDisposable sequence = KeyboardHook.KeyboardHookEvents.Where(copyLine)
    .Subscribe(_ => Console.WriteLine("Ctrl+K, Ctrl+C"));
```

`Control`, `Shift`, and `Menu` (Alt) match the left and the right key. A `KeyCombinationHandler` has these options, which are all `false` unless noted:

- `IsPassThrough`: other applications also get the last key of the combination.
- `IgnoreInjected` (default `true`): ignore keys that a program generated, including those of `KeyboardInputGenerator`.
- `CanRepeat`: trigger again while the keys are held down.
- `TriggerOnKeyUp`: trigger when the first key of the combination is released.

A `KeySequenceHandler` starts again when the pause between two steps is longer than `Timeout`, which is one second by default. It goes on to the next step when the keys of a step are released. Modifier keys can stay down, so in the sample the user can hold or release Ctrl between Ctrl+K and Ctrl+C. It needs at least one step, otherwise it throws an `ArgumentException`.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using ReactiveUI.Primitives;

// WheelDelta is 120 for each click of the wheel, positive when it is turned away from the user.
IDisposable wheel = MouseHook.MouseHookEvents
    .Where(args => args.WindowsMessage == WindowsMessages.WM_MOUSEWHEEL)
    .Subscribe(
        args => Console.WriteLine($"{args.WheelDelta} at {args.Point.X}, {args.Point.Y}"),
        error => Console.Error.WriteLine(error.Message));

KeyboardInputGenerator.KeyCombinationPress(VirtualKeyCode.Control, VirtualKeyCode.KeyC);
```

- `IsInjectedByProcess` tells whether a program generated the event.
- The generators return the number of input events that Windows accepted. Windows ignores generated input for a window of an application with higher rights, and the number does not tell you that.
- A hook that Windows rejects ends the stream with a `Win32Exception`.

### Hot Keys, Touch, Pen, And Controllers

React to global hot keys, touch, pen, media keys, and game controllers, and know when the user is away.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Input` and `.Input.Enums`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard` for hot keys, lock keys, and keyboard layouts
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers` for touch and pen
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers` for game controllers

| API | Purpose |
| --- | --- |
| `HotKeys.Observe(hotKey)` | Observe a key combination in all applications. It needs no window and no message loop. |
| `HotKey.Parse(text)`, `ToString()`, `ToDisplayText()` | Read a hot key from your settings, store it, and show it with the key names of the user's keyboard. |
| `LockKeys.Observe()`, `KeyboardLayouts.ObserveActive()` | Observe Caps Lock, Num Lock, and Scroll Lock, or the active keyboard layout. |
| `NativeInput.ObserveUserActivity(idleAfter)`, `ObserveIdleTime(interval)` | Observe when the user leaves and comes back, or the time since the last input. |
| `control.ObservePointerInput()` | Observe touch and pen on a Windows Forms control, with pressure and tilt. |
| `control.ObserveAppCommands()` | Observe media keys, and the back and forward buttons of a mouse, in Windows Forms. |
| `GameControllers.Observe(index)`, `GetState(index)`, `TrySetVibration(...)` | Observe or read one of four controllers, and let it vibrate. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

HotKey show = HotKey.Parse("Ctrl+Alt+F5");

// The stream ends with a Win32Exception when another application has the keys.
using IDisposable hotKey = HotKeys.Observe(show).Subscribe(
    pressed => Console.WriteLine($"{pressed.ToDisplayText()} pressed"),
    error => Console.Error.WriteLine($"{show.ToDisplayText()} is not available: {error.Message}"));

using IDisposable activity = NativeInput.ObserveUserActivity(idleAfter: TimeSpan.FromMinutes(5)).Subscribe(
    state => Console.WriteLine(state == UserActivityState.Idle ? "The user is away" : "The user is active"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to release the keys.");
Console.ReadLine();
```

Touch, pen, and media keys belong to a control. Subscribe on its UI thread. Both streams complete when the control is disposed:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
using ReactiveUI.Primitives;

IDisposable pointers = myForm.ObservePointerInput().Subscribe(
    input => Console.WriteLine($"{input.Device} {input.PointerId}: {input.Action} at {input.Position}, pressure {input.Pressure}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable commands = myForm.ObserveAppCommands().Subscribe(
    input => Console.WriteLine($"{input.Command} from {input.Source}"),
    error => Console.Error.WriteLine(error.Message));
```

The [input guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/input.md) describes a control in which the user chooses a hot key, a signature control, all commands, and game controllers.

### Shell Dialogs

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
| `AsOperation(...)` | Return the dialog of a builder as a [`WindowsOperation<FileDialogResult>`](#fluent-operations-and-observable-results). |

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

### Icons, Cursors, And Shell Images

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
| `FileThumbnail.GetBitmap(path, size)`, `GetBitmapSource(path, size)` | Get the preview that Explorer shows for a file, or its icon. See [Previews of files](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/files-and-shell.md#previews-of-files). |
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

### Desktop Composition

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

The [appearance guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/appearance-and-windows.md#title-bar-border-and-material) shows a window with Mica and its own colors.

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

### Power, Timers, And Multimedia

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Power`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Media`, which also has the types for [audio devices](#audio-networks-and-wi-fi)

Observe the power state, start power commands, keep the system awake, wait for timers that can wake the system, and play sounds.

| API | Purpose |
| --- | --- |
| `PowerBroadcastListener.PowerBroadcastEvents` | Observe all `WM_POWERBROADCAST` events. |
| `SystemSuspendingEvents`, `SystemResumedFromSuspendEvents`, `SystemAutomaticResumeEvents`, `PowerStatusChanges` | Observe one kind of these events. |
| `PowerSettingListener.Observe()` | Observe the power source, battery percentage, and battery saver. The current values arrive first. |
| `PowerSettingListener.Observe(settings)` | Observe the settings that you select, for example the display, energy saver, the lid, and whether the user is present. |
| `PowerRequest.KeepSystemAwake(reason)`, `KeepDisplayOn(reason)` | Keep the system or the display awake until you dispose the result, on any thread. Both also exist as methods of a stream. |
| `PowerManagementApi.Sleep(...)`, `Hibernate(...)`, `Shutdown(...)`, `Restart(...)`, `LogOff(...)` | Start a power command. They return `false` when Windows rejects it. |
| `PowerManagementApi.SetSuspendState(...)`, `ExitWindowsEx(...)`, `EnableShutdownPrivilege()` | The native calls with all their options, and the privilege they need. |
| `SystemStateApi.PreventSleep()`, `PreventSystemSleep()`, `AllowSleep()` | Keep the system and the display awake, only the system, or neither. |
| `WaitableTimer` | A timer that signals once, at a given time, or periodically, and can wake the system. |
| `WinMm.PlaySystemSound(...)`, `Play(...)`, `StopPlaying()` | Play system sounds, resources, files, and sound data in memory. |
| `WinMm.TryPlaySystemSound(...)`, `TryPlay(...)` | The same, but they return whether the sound was started. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using ReactiveUI.Primitives;

IDisposable suspending = PowerBroadcastListener.SystemSuspendingEvents.Subscribe(
    _ => Console.WriteLine("System is suspending."),
    error => Console.Error.WriteLine(error.Message));

IDisposable resumed = PowerBroadcastListener.SystemResumedFromSuspendEvents.Subscribe(
    _ => Console.WriteLine("System resumed."),
    error => Console.Error.WriteLine(error.Message));

// Each change describes one setting. The properties of the other settings are null.
IDisposable settings = PowerSettingListener.Observe().Subscribe(
    change =>
    {
        if (change.Source is { } source)
        {
            Console.WriteLine($"Power source: {source}");
        }

        if (change.BatteryPercentage is { } percentage)
        {
            Console.WriteLine($"Battery: {percentage} %");
        }
    },
    error => Console.Error.WriteLine(error.Message));
```

#### Power commands

These commands act at once. Use them only when the user asked for it.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using System.ComponentModel;
using System.Runtime.InteropServices;

if (!PowerManagementApi.Restart(force: false))
{
    Console.Error.WriteLine(new Win32Exception(Marshal.GetLastWin32Error()).Message);
}
```

`Sleep`, `Hibernate`, `Shutdown`, and `Restart` enable the shutdown privilege first. Call `EnableShutdownPrivilege()` yourself before `SetSuspendState(...)` and before a shutdown or restart with `ExitWindowsEx(...)`. It returns `false` when the account does not hold the privilege. `force` closes applications without giving them time to save.

Keep the system awake while a task runs. A `PowerRequest` belongs to the object and not to a thread, so you can use it around an `await`:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;

using (PowerRequest.KeepSystemAwake("Copying files"))
{
    await Task.Delay(TimeSpan.FromMinutes(1)); // Your task.
}
```

The state of `SystemStateApi` belongs to the thread, so call `AllowSleep()` on the thread that called `PreventSystemSleep()`:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;

SystemStateApi.PreventSystemSleep();
try
{
    SaveDocuments();
}
finally
{
    SystemStateApi.AllowSleep();
}
```

The [lifecycle guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/application-lifecycle.md#keep-the-computer-awake) describes power requests, and how to react to the display and to the presence of the user.

#### Waitable timers

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using ReactiveUI.Primitives;

using WaitableTimer once = new();
once.SetOnce(TimeSpan.FromSeconds(10));

using CancellationTokenSource cancellation = new(TimeSpan.FromMinutes(1));
await once.WaitAsync(cancellation.Token);

// The first signal comes after one second, the next ones every 5000 milliseconds.
using WaitableTimer periodic = new();
periodic.SetPeriodic(TimeSpan.FromSeconds(1), 5000);

using IDisposable signals = periodic.ObserveSignals().Subscribe(
    time => Console.WriteLine($"Signal at {time:T}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop the timer.");
Console.ReadLine();
```

- `SetOnce`, `SetAt`, `SetPeriodic`, and `Cancel` return `false` when Windows rejects the call. The first three have an overload with `wakeSystem`.
- Each signal releases one waiter. Use a separate timer for each waiter, or `new WaitableTimer(manualReset: true)` for a signal that releases all waiters and stays set until you set the timer again.
- `Wait(timeout)` and `WaitAsync(...)` return `true` for a signal and `false` when the timeout expires. A canceled wait throws an `OperationCanceledException`.
- `ObserveSignals()` emits on a thread pool thread. With a timeout, it completes when no signal arrives in that time.
- Disposing the timer ends a running wait with an `ObjectDisposedException`, which `ObserveSignals()` reports through `OnError`.

#### Sounds

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using CP.ReactiveUI.Primitives.Windows.Desktop.Media.Enums;
using System.IO;

// Without SoundSettings.Async, the call returns after the sound.
if (!WinMm.TryPlay(@"C:\Windows\Media\chimes.wav", SoundSettings.Filename | SoundSettings.NoDefault))
{
    Console.WriteLine("The file could not be played.");
}

// These calls return at once and play in the background.
WinMm.PlaySystemSound(SystemSounds.SystemAsterisk);
await Task.Delay(TimeSpan.FromSeconds(2));

byte[] sound = File.ReadAllBytes(@"C:\Windows\Media\chord.wav");
WinMm.Play(sound);
await Task.Delay(TimeSpan.FromSeconds(2));
```

- A sound in the background ends when the next one starts, when you call `StopPlaying()`, and when the process ends.
- When Windows does not find a sound, it plays its default sound, and `TryPlay` returns `true`. Pass `SoundSettings.NoDefault` to get `false`.
- `Play(name)` without settings plays a sound resource of your executable, not a file.
- `Play(byte[])` copies the data, so you can change the array afterwards.

### Application Restart And End Session

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle`

Let Windows restart your application after a crash or an update, and save your data before the user logs off or the system shuts down.

| API | Purpose |
| --- | --- |
| `ApplicationRestartManager.RegisterForRestart(...)` | Register the process for a restart by Windows. |
| `UnregisterForRestart()` | Remove the registration. |
| `WasRestartRequested()` | Check whether the command line contains `/restart`, `-restart`, or `--restart`. |
| `GetRestartCommandLineArgs()` | Get the command-line arguments without the executable. |
| `ObserveEndSessionMessages(...)` | Answer or observe `WM_QUERYENDSESSION` and `WM_ENDSESSION`. |
| `ShutdownBlockReason.Create(...)`, `Query(...)` | Set or read the reason that Windows shows to the user while your application refuses the end of the session. |

The same namespace has `SingleInstance`, `StartupRegistration`, and `CrashDump`. See [Application Lifecycle And Console](#application-lifecycle-and-console).

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.Enums;

// WasRestartRequested() looks for this argument in the restarted process.
ApplicationRestartManager.RegisterForRestart("--restart", ApplicationRestartFlags.RestartNoReboot);

if (ApplicationRestartManager.WasRestartRequested())
{
    string[] arguments = ApplicationRestartManager.GetRestartCommandLineArgs();
    Console.WriteLine($"Restarted with: {string.Join(" ", arguments)}");
}
```

Pass the arguments without the name of the executable. `RegisterForRestart` throws an `ArgumentException` when they are longer than 1024 characters, and a `Win32Exception` when the registration fails. The flags exclude reasons for a restart: a crash, a hang, an update, or a reboot. After a crash or a hang, Windows restarts only an application that has run for at least 60 seconds.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using ReactiveUI.Primitives;

// Dispose the subscription when the application closes.
IDisposable endSession = ApplicationRestartManager.ObserveEndSessionMessages(
    onQuerySession: reason =>
    {
        SaveDocuments();
        return true;
    },
    onEndSession: reason =>
    {
        FlushTelemetry();
        return true;
    })
    .Subscribe(
        _ => { },
        error => Console.Error.WriteLine(error.Message));
```

- The handlers are called only while the stream has a subscriber. They run on the thread of the shared message window.
- `onQuerySession` returns `true` to let the session end, or `false` to refuse. One refusal is enough when there are several handlers.
- `onEndSession` is called when the session really ends, not when the end was canceled. Its return value has no effect.
- A message that a handler answered is not emitted. Without handlers, `ObserveEndSessionMessages()` emits an `EndSessionMessage` for each message, with its `Msg` and `EndSessionReason`.

Without handlers, answer through the `EndSessionMessage`. Refuse the end of the session while there are unsaved changes, or delay it until your data is saved:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using ReactiveUI.Primitives;

bool hasUnsavedChanges = true;
IDisposable endSession = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(
    message =>
    {
        if (message.Msg == WindowsMessages.WM_ENDSESSION)
        {
            // The session really ends. Windows waits until this call returns, but only for a few seconds.
            SaveDocuments();
        }
        else if (hasUnsavedChanges)
        {
            // Refuse WM_QUERYENDSESSION.
            message.Handled = true;
            message.Result = 0;
        }
    },
    error => Console.Error.WriteLine(error.Message));
```

- Set `Handled` to `true` to answer. `Result` starts with the default answer of Windows: 1 for `WM_QUERYENDSESSION`, which lets the session end, and 0 for `WM_ENDSESSION`.
- One refusal is final. No observer, handler, or stream can take it back, also not the one that refused. Set `Result` to 0 only after you decided.
- Answer before your observer returns. An operator that changes the thread, such as `ObserveOn`, delivers the message too late for an answer.
- Return quickly from `WM_QUERYENDSESSION`. After five seconds Windows shows the user which applications block the end of the session, and the user can end it anyway. Windows does not accept a refusal from an application without a visible window.

Tell the user why your application refuses. Set the reason for your main window when the first change is made, and remove it after saving:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;

IDisposable blockReason = null;

// Call both methods on the thread that created the window.
void OnDocumentChanged() => blockReason ??= ShutdownBlockReason.Create(myForm.Handle, "A document is not saved.");

void OnDocumentsSaved()
{
    blockReason?.Dispose();
    blockReason = null;
}
```

- Call `Create` and `Query`, and dispose the result, on the thread that created the window. Microsoft documents that Windows refuses other threads. `Create` then throws a `Win32Exception`, `Query` returns `null`, and the reason stays when you dispose the result. Some versions of Windows accept other threads, but do not rely on it.
- Do not set the reason in the observer of `ObserveEndSessionMessages()`. It runs on the thread of the shared message window, not on the thread of your main window.
- Windows shows the reason only when your application refuses the end of the session and has a visible window. So also answer the `EndSessionMessage` as above.
- A window has one reason, and a new one replaces it. Disposing the result of the earlier call then does nothing.
- The reason belongs to the handle of the window. Windows Forms creates a new handle when you change some properties, such as `ShowInTaskbar`. Set the reason again after that.
- Keep the text short, because the user reads it in a hurry. Windows cuts off a long text.

### Application Lifecycle And Console

Control how your application starts, runs, and ends.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Terminal` for consoles

| API | Purpose |
| --- | --- |
| `SingleInstance.TryAcquire(...)`, `ObserveActivations()` | Keep one instance running, and get the arguments of each later start. |
| `StartupRegistration.ForCurrentUser(name)` | Start the application at sign-in, and see when the user turns this off. |
| `CrashDump.WriteOnUnhandledException(...)`, `Write(...)` | Write a dump of the process when it crashes, or at any time. |
| `ConsoleControl.ObserveSignals()` | React to Ctrl+C, Ctrl+Break, and the end of the console window. |
| `ConsoleWindow.TryAttachToParent(...)`, `Create(title)` | Give an application with windows a console. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using ReactiveUI.Primitives;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (!SingleInstance.TryAcquire("Contoso.Editor", args, out SingleInstance instance))
        {
            return 0; // The running instance has the arguments.
        }

        // A dump contains the memory of the process, so ask the user before you send it.
        string dumps = Path.Combine(Path.GetTempPath(), "Contoso.Editor");
        using IDisposable crashDumps = CrashDump.WriteOnUnhandledException(dumps, CrashDumpKind.Heap, maximumFileCount: 5);

        using (instance)
        using (instance.ObserveActivations().Subscribe(
            start => Console.WriteLine($"{start.WorkingDirectory}: {string.Join(" ", start.Arguments)}"),
            error => Console.Error.WriteLine(error.Message)))
        {
            Console.ReadLine(); // Run the application here.
        }

        return 0;
    }
}
```

A console application saves its work before it ends. Set `Handled` before your observer returns:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
using ReactiveUI.Primitives;

using ManualResetEventSlim stop = new();
using IDisposable signals = ConsoleControl.ObserveSignals().Subscribe(
    message =>
    {
        SaveDocuments();
        message.Handled = true; // Without this, Windows ends the process after Ctrl+C.
        stop.Set();
    },
    error => Console.Error.WriteLine(error.Message));

stop.Wait();
```

The [lifecycle guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/application-lifecycle.md) describes these features, how to bring the running instance to the front, how to keep the computer awake, and how to react to the display, the presence of the user, and changes of the time and the region.

### Processes

Open files and web pages, run commands, keep processes together, and work with administrator rights. Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Processes`. The streams of `ProcessMonitoring` are in `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring`.

| API | Purpose |
| --- | --- |
| `ShellLauncher.Open(path)`, `OpenWebPage(address)`, `ShowInExplorer(path)` | Open a file, folder, or web page with its default application, or select a file in Explorer. |
| `ShellLaunchBuilder` | Open a target with another action, such as `print`, or with arguments and an owner window. |
| `ProcessCommand` | Run a program without a window, and get its output line by line or as one result. |
| `ProcessJob` | Keep processes together, limit their number, their memory, and their share of the processors, and end them with your application. |
| `ProcessElevation.IsElevated`, `TryRestart(...)`, `ShellLauncher.RunAsAdministrator(...)` | Check for administrator rights, and start a program with them. |
| `ProcessMonitoring.ObserveExit(processId)`, `ObserveLifetime(interval)` | Observe the end of one process, or the start and end of all. |
| `CommandLineArguments.Join(arguments)` | Build one command line from separate arguments. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using ReactiveUI.Primitives;

ShellLaunchResult opened = ShellLauncher.Open(@"C:\Reports\June.pdf");
if (opened.Status == ShellLaunchStatus.NoAssociation)
{
    Console.WriteLine("Install a PDF reader first.");
}

ProcessCommand build = ProcessCommand.ForExecutable("dotnet").WithArguments("build", "--nologo");

// The program ends when you dispose the subscription.
using IDisposable running = build.Observe().Subscribe(
    message => Console.WriteLine(message.Kind switch
    {
        ProcessMessageKind.Started => $"Process {message.ProcessId} started.",
        ProcessMessageKind.Exited => $"Exit code: {message.ExitCode}",
        _ => message.Line,
    }),
    error => Console.Error.WriteLine(error.Message));

ProcessResult version = await ProcessCommand.ForExecutable("dotnet").WithArguments("--version").RunAsync();
Console.WriteLine(version.Output[0]);

Console.ReadLine();
```

`CommandLineArguments.Join(...)` adds quotes and backslashes where they are necessary, so the program gets the same arguments again. Use it for `ProcessStartInfo.Arguments` on .NET Framework, and for shortcuts and other places that keep a command line as one text:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

string arguments = CommandLineArguments.Join("--open", @"C:\My files\", "say \"hi\"");
Console.WriteLine(arguments); // --open "C:\My files\\" "say \"hi\""
```

`cmd.exe` and batch files (`.bat`, `.cmd`) split a command line by other rules. Do not pass text that you do not trust to them.

The [process guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/processes.md) describes the results of a launch, input and limits of a command, process jobs with their events, and the levels of rights.

### Files And Shell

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

The [file guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/files-and-shell.md) describes the options and results of all these members, and the changes that Explorer reports.

### Audio, Networks And Wi-Fi

Observe and change the volume, and react to the network of the user.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Media` for audio
- `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` for networks and Wi-Fi

| API | Purpose |
| --- | --- |
| `AudioDevices.GetDevices()`, `ObserveDevices()`, `ObserveChanges()` | List the playback and recording devices, and observe their changes. |
| `AudioTarget.DefaultOutput`, `DefaultInput`, `ForDevice(deviceId)` | Select a device. The default targets follow the selection of the user. |
| `ObserveVolume()`, `TrySetVolume(level)`, `TrySetMuted(isMuted)` of the target | Observe and change the volume. |
| `ObservePeak(interval)`, `GetSessions()`, `TrySetSessionMuted(...)` of the target | Measure the sound level, and list or mute the sound of single applications. |
| `NetworkMonitoring.ObserveConnectivity()`, `ObserveNetworks()` | Observe the internet access and its cost, and the names and categories of the connected networks. |
| `WirelessMonitoring.Capture()`, `Scan(...)`, `GetNetworks(...)`, `Connect(...)` | Read the Wi-Fi adapters, scan for networks, and connect with a saved profile. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using ReactiveUI.Primitives;

AudioTarget speaker = AudioTarget.DefaultOutput;

using IDisposable volume = speaker.ObserveVolume().Subscribe(
    value => Console.WriteLine(value is { } current ? $"{current.Percent} %, muted: {current.IsMuted}" : "No sound device"),
    error => Console.Error.WriteLine(error.Message));

speaker.TrySetVolume(0.4f);

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using IDisposable connectivity = NetworkMonitoring.ObserveConnectivity().Subscribe(
    network => Console.WriteLine(network switch
    {
        { HasInternet: false } => "Offline: changes are saved locally",
        { IsMetered: true } => "Metered connection: large downloads wait",
        _ => "Online",
    }),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

The [audio and network guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/audio-and-networks.md) describes the devices and their roles, the sound of single applications, the cost of a connection, and the location permission that a Wi-Fi scan needs.

### Services, Event Logs, Sessions, Credentials, And Printers

Follow the state of Windows, and store the passwords of the user.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` for services, event logs, and sessions
- `CP.ReactiveUI.Primitives.Windows.Desktop.Security` for credentials and the Security Center
- `CP.ReactiveUI.Primitives.Windows.Desktop.Printing` for printers

| API | Purpose |
| --- | --- |
| `ServiceMonitoring.GetStatus(name)`, `ObserveStatus(name)` | Read or observe one service. `ObserveStatus` needs Windows 8 or later. |
| `EventLogMonitoring.Read(...)`, `Observe(filter)`, `ObserveAfter(filter, bookmark)` | Read an event log, observe new events, or continue after a stored position. |
| `SessionMonitoring.GetSessions()`, `ObserveCurrentSession()` | Read who uses the computer, and observe lock, sign-in, and Remote Desktop. |
| `CredentialStore.Write(...)`, `Read(...)`, `Delete(...)` | Keep passwords and tokens in Windows Credential Manager. |
| `CredentialPrompt.Show(options)` | Show the dialog of Windows for a user name and a password. |
| `SecurityCenter.Capture()`, `Observe()` | Read or observe the state of the antivirus, the firewall, and other protection. |
| `PrinterMonitoring.GetPrinters()`, `ObserveQueue(name)`, `ControlJob(...)` | List printers, observe a queue, and control print jobs. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using IDisposable service = ServiceMonitoring.ObserveStatus("Spooler").Subscribe(
    status => Console.WriteLine($"{status.ServiceName}: {status.State}"),
    error => Console.Error.WriteLine(error.Message));

EventLogFilter errors = EventLogFilter.ForSeverity("Application", EventLogSeverity.Error);
using IDisposable events = EventLogMonitoring.Observe(errors).Subscribe(
    item => Console.WriteLine($"{item.ProviderName} {item.EventId}: {item.Message}"),
    error => Console.Error.WriteLine(error.Message));

using IDisposable session = SessionMonitoring.ObserveCurrentSession().Subscribe(
    current => Console.WriteLine($"{current.State}, locked: {current.IsLocked}, remote: {current.IsRemote}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

Store a password. Windows encrypts it for the user, but every program of the same user can read it:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;

const string Target = "Contoso.OrderClient/api";
CredentialStore.Write(new StoredCredential(Target, "ada", "correct horse"));

if (CredentialStore.Read(Target) is { } credential)
{
    string password = credential.GetPassword();
    Console.WriteLine($"{credential.UserName}: {password.Length} characters");
}

CredentialStore.Delete(Target);
```

The [system and security guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/system-and-security.md) describes the filters of event logs, the values of a session, the safe use of secrets, the Security Center, and print jobs.

### Software Inventory

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Software`

`InstallationInformation.InstalledSoftware()` reads the uninstall entries of the registry and returns a `SoftwareDetails` for each entry.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Software;

foreach (SoftwareDetails software in InstallationInformation.InstalledSoftware().OrderBy(entry => entry.DisplayName))
{
    Console.WriteLine($"{software.DisplayName} {software.DisplayVersion} ({software.Publisher})");
}
```

The method returns the 64-bit and 32-bit programs of the computer and the programs of the current user. A program that is registered in several places is returned once for each. The registry is read while you enumerate the result. An entry that cannot be read is skipped and [logged](#logging). `DisplayName` is the name of the registry key when the entry has no name.

### Shell Dialog, Window, And UI Framework Extensions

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

Other features add methods to a form or a window: [`DockToEdge(...)`](#notifications-and-app-bars), [`CreateTaskbarButton()`](#taskbar-and-jump-lists), and in Windows Forms [`ObservePointerInput()` and `ObserveAppCommands()`](#hot-keys-touch-pen-and-controllers).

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

### Optional Integrations

Citrix sessions and the legacy `WebBrowser` control. Package: `CP.ReactiveUI.Primitives.Windows.Integrations`. It references Core only, so you can use it without a desktop package.

Namespace: `CP.ReactiveUI.Primitives.Windows.Integrations.Citrix`

`WinFrame` wraps Citrix WFAPI session information. It uses `WFAPI64.dll` in a 64-bit process and `WFAPI.dll` in a 32-bit process. Citrix installs both with the Virtual Delivery Agent. The library is loaded from the Windows system directory or from a folder of the `PATH` variable of the computer. Folders that only the `PATH` of the user or of the process contains are not used. Check `IsAvailable` first: the other members throw `DllNotFoundException` when the DLL is missing.

| API | Purpose |
| --- | --- |
| `WinFrame.IsAvailable` | Returns whether WFAPI answers queries about the current session. It does not throw. The value can also be true in a session that is not an ICA session. |
| `GetClientIpAddress()` | Citrix client IPv4 address, or null when the query fails or the client has no IPv4 address. |
| `QueryClientAddress()` | Citrix client address, or null. Its `ToIPAddress()` method returns an `IPAddress` for IPv4 and for IPv6, and null for another address family. |
| `GetClientName()` | Citrix client name, or null when the query fails. |
| `QueryClientDisplay()` | Citrix client display size and color depth, or null. |
| `QueryClientLatency()` | Citrix client latency, or null. |
| `QueryAppInfo()` | Initial program, working directory, and published application name of the session, or null. |
| `QueryClientInfo()` | Name, directory, build number, product ID, hardware ID, and address of the client, or null. The address is the same type that `QueryClientAddress()` returns. |
| `QueryUserInfo()` | User name, domain, and connection name of the session, or null. |
| `QuerySessionTime()` | Connect, disconnect, last input, logon, and current time of the session in UTC, or null. A single time is null when WFAPI gives no valid time. |
| `QueryOsVersion()` | Version that WFAPI reports for the server, or null. Citrix describes it in one place as the version of the operating system and in another as the version of the Virtual Delivery Agent. |
| `QuerySessionConnectState()` | Current Citrix connection state, or null. |
| `QuerySessionInformation(InfoClasses)` | Raw string query by Citrix info class, or null. Use it for classes that hold text, such as `InfoClasses.UserName`. |
| `WaitSystemEvent(EventMask)` | Block the calling thread until a Citrix system event occurs, and return the events. Throws `Win32Exception` when the wait fails. Citrix documents inconsistent results for a WS VDA. |
| `FlushSystemEvents()` | Release the `WaitSystemEvent` calls that are in progress. Throws `Win32Exception` when the request fails. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;

if (WinFrame.IsAvailable)
{
    Console.WriteLine(WinFrame.GetClientName());
    Console.WriteLine(WinFrame.QueryClientAddress()?.ToIPAddress()); // IPv4 or IPv6
    Console.WriteLine(WinFrame.QuerySessionConnectState());
    Console.WriteLine(WinFrame.QuerySessionInformation(InfoClasses.UserName));
}
```

The other Citrix APIs are in their own namespaces:

| Namespace | Main APIs |
| --- | --- |
| `.Citrix.Lifecycle` | `CitrixLifecycleObservables.OnConnect()`, `OnDisconnect()`, `OnLogin()`, `OnLogoff()`, and `OnSessionStateChange()`. |
| `.Citrix.Host` | `CitrixHostSessionManagement`: session information, disconnect, and logoff through the Citrix CCM SDK, and WTS session notifications for a window. |
| `.Citrix.Telemetry` | `CitrixMonitorTelemetry`: polling streams for sessions, machine resource utilization, connection failures, and application failures. |
| `.Citrix.Ipc` | `CitrixVirtualChannelIpc`: open, write to, and close a virtual channel, and observe its data and events. |

All of them work with an interface or a delegate that you can replace in tests.

#### Citrix session events

Each subscription waits for WFAPI events on its own background thread and calls your code on that thread. The stream ends with an error when WFAPI fails or is not installed. WFAPI does not say which session an event belongs to. The events contain the time and the connection state of the current session, whose `SessionId` is always -1. The user name, domain name, client name, and client address of the event are null. Read them with `WinFrame`. Citrix documents that the wait gives inconsistent results for a WS VDA.

```csharp
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;
using ReactiveUI.Primitives;

IDisposable connected = CitrixLifecycleObservables.OnConnect().Subscribe(
    connect => Console.WriteLine($"{connect.Timestamp}: connected"),
    error => Console.WriteLine($"No session events: {error.Message}"));

IDisposable stateChanges = CitrixLifecycleObservables.OnSessionStateChange().Subscribe(
    change => Console.WriteLine($"{change.PreviousState} -> {change.CurrentState}"),
    error => Console.WriteLine($"No session events: {error.Message}"));
```

WFAPI does not report windows or ICA files. For `OnWindowCreated()`, `OnWindowDestroyed()`, and `OnICAFileParse()`, implement `ICitrixLifecycleEventSource`, or pass your own stream of events to `CitrixObservableLifecycleEventSource`. `OnWindowDistroyed()` is an alias of `OnWindowDestroyed()`.

#### Citrix sessions of the client

`CCMGetSessionInformation(...)`, `CCMDisconnectSession(...)`, and `CCMLogoffSession(...)` run when you subscribe, on the subscribing thread. They report one result and complete. A CCM error is a result with `Succeeded` set to false. The overloads without an adapter load the CCM SDK for the process architecture from the registered Citrix Workspace installation. An installation for all users is used before one of the current user. The stream ends with a `FileNotFoundException` when the SDK is missing. For several calls, create one `NativeCitrixCcmHostSessionApi`, pass it to each call, and dispose it.

```csharp
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;
using ReactiveUI.Primitives;

using IDisposable session = CitrixHostSessionManagement.CCMGetSessionInformation(sessionId: 1).Subscribe(
    result => Console.WriteLine(result.Succeeded ? "Session found" : $"CCM error {result.ResultCode}"),
    error => Console.WriteLine($"The CCM SDK cannot be used: {error.Message}"));

// Windows sends WM_WTSSESSION_CHANGE to the form until you dispose the subscription.
IDisposable notifications = CitrixHostSessionManagement
    .WTSRegisterSessionNotification(myForm.Handle, WtsSessionNotificationScope.ThisSession)
    .Subscribe(registration => Console.WriteLine($"Registered: {registration.Succeeded}"));
```

#### Citrix Monitor telemetry

You supply the transport that sends the request and returns the JSON text. Each subscription sends its first request at once and then one per `CitrixMonitorTelemetryOptions.PollingInterval`, which is one minute by default. The snapshots arrive on the thread on which your transport ends, normally a thread pool thread. A failed request ends the stream with that error. Disposing the subscription cancels the request in progress. A snapshot is one page. Citrix returns at most 1000 records and an `@odata.nextLink` for the next ones. Limit the result with the query options, such as `SessionsQuery`, or follow the link in your transport.

```csharp
using System.Net.Http;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry;
using ReactiveUI.Primitives;

// Your HttpClient adds the authentication that your Citrix Monitor service needs: Windows authentication on your own servers,
// or the headers "Authorization: CWSAuth bearer=<token>" and "Citrix-CustomerId" for Citrix Cloud.
HttpClient http = new();
CitrixMonitorTelemetryUriBuilder monitor = new(new Uri("https://monitor.example.com/Citrix/Monitor/OData/v4/Data/"));
CitrixMonitorTelemetry telemetry = new(new DelegateCitrixMonitorTelemetryTransport(
    (request, cancellationToken) => http.GetStringAsync(monitor.CreateRequestUri(request), cancellationToken)));

IDisposable sessions = telemetry.Sessions.Subscribe(
    snapshot => Console.WriteLine(snapshot.Json),
    error => Console.WriteLine($"Polling stopped: {error.Message}"));
```

#### Citrix virtual channels

You supply an `ICitrixVirtualDriverAdapter` over the Citrix Virtual Channel SDK. `DriverWrite` and `VdRegisterFeature` are names of this library. Your adapter maps them to the functions of the SDK. A channel name has at most seven ASCII characters. `DriverOpen(...)` reports one `CitrixVirtualChannelSession` on a thread-pool thread. Check `IsOpen`: a refused channel is reported as a session that is not open. The session belongs to you. Dispose it to close the channel. Disposing the subscription does not close a session that you have received.

```csharp
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;
using ReactiveUI.Primitives;

CitrixVirtualChannelSession channel = null;

// "driver" is your ICitrixVirtualDriverAdapter.
IDisposable opening = CitrixVirtualChannelIpc.DriverOpen(driver, new CitrixVirtualChannelOpenRequest("MYCHAN")).Subscribe(
    session =>
    {
        channel = session;
        if (!session.IsOpen)
        {
            Console.WriteLine($"The channel is not open: {session.OpenResult.Status}");
            return;
        }

        CitrixVirtualChannelIpc.DriverWrite(driver, new CitrixVirtualChannelWriteRequest(session.Channel, new byte[] { 1, 2, 3 }))
            .Subscribe(written => Console.WriteLine(written.Status));
    },
    error => Console.WriteLine(error.Message));

// Close the channel together with the form.
myForm.FormClosed += (_, _) => channel?.Dispose();
```

#### WebBrowser control

Namespace: `CP.ReactiveUI.Primitives.Windows.Integrations.Browser`

`InternetExplorerVersion` configures the emulation mode of the legacy WinForms `WebBrowser` control. `ChangeEmbeddedVersion(...)` writes the mode of your executable to the registry of the current user. Pass the name without `.exe`, and call it before you create the first `WebBrowser`. When the registry key cannot be written because access is denied, the method does nothing.

`ExtendedWebBrowser` is a `WebBrowser` that does not show script error dialogs. Create it on the UI thread. It does not work in trimmed or Native AOT applications.

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Integrations.Browser;

// Version is 0 when Internet Explorer is not installed.
int installedMajor = InternetExplorerVersion.Version;
int emulationVersion = InternetExplorerVersion.GetEmbVersion(ignoreDoctype: true);

InternetExplorerVersion.ChangeEmbeddedVersion(
    applicationName: "MyDesktopApp",
    browserVersion: emulationVersion);

var browser = new ExtendedWebBrowser
{
    Dock = DockStyle.Fill,
    ScriptErrorsSuppressed = true
};
```

## Reactive Package Variant

Use `CP.ReactiveUI.Primitives.Windows.Reactive` when your project already uses System.Reactive.

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows.Reactive
```

It contains the same desktop API as `CP.ReactiveUI.Primitives.Windows`, compiled from the same source. Install one of the two packages in a project, not both. Two things are different:

| `CP.ReactiveUI.Primitives.Windows` | `CP.ReactiveUI.Primitives.Windows.Reactive` |
|---|---|
| Namespaces `CP.ReactiveUI.Primitives.Windows.Desktop.*` | Namespaces `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.*` |
| `ReactiveUI.Primitives.RxVoid` for a stream without a value, such as `BlockMove()` | `System.Reactive.Unit` |

Both packages use the same Core package, so its types and namespaces do not change:

- `WindowsLogging` in `CP.ReactiveUI.Primitives.Windows`, and `WindowsOperation` in `CP.ReactiveUI.Primitives.Windows.Operations`.
- Everything in `CP.ReactiveUI.Primitives.Windows.Native` and `CP.ReactiveUI.Primitives.Windows.Interop.Com`. `RegistryMonitor.ObserveChanges(...)` returns `IObservable<RxVoid>` in both variants.
- The message types in `CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations`, `.Structs`, and `.Native`, such as `WindowsMessages`.

All streams are ordinary `IObservable<T>` values. Import `System.Reactive.Linq` and use the System.Reactive operators:

```csharp
using System.Reactive.Linq;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;

using var timer = new WaitableTimer();
using var subscription = timer
    .ObserveSignals()
    .Take(1)
    .Select(static elapsedAt => $"Timer elapsed at {elapsedAt:O}")
    .Subscribe(Console.WriteLine);

if (!timer.SetOnce(TimeSpan.FromSeconds(1)))
{
    throw new InvalidOperationException("The Windows waitable timer could not be armed.");
}

// The timer signals on a thread-pool thread. Keep it until then.
await Task.Delay(TimeSpan.FromSeconds(2));
```

## What The Library Leaves Out

These features of Windows are near the ones on this page, but the packages do not have them. The table names the way to use them.

| Feature | Reason | What you can do |
| --- | --- | --- |
| Toast notifications | They need the [Windows App SDK](https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-quickstart), or a shortcut in the Start menu, and a COM server for clicks after your application ended. An installer must register them. | Show a balloon with [`NotificationIcon`](#notifications-and-app-bars) for a title, a text, and a picture. Add the package `Microsoft.WindowsAppSDK` for buttons, input fields, and progress in a notification. |
| Creating and switching virtual desktops | Windows has no documented interface for this. The internal one changes between versions of Windows. | Move your own window with [`TryMoveToVirtualDesktop(...)`](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/appearance-and-windows.md#virtual-desktops). The user switches the desktops. |
| Changing the default application of the user | Windows allows this only in its Settings. | Register your application with [`ApplicationAssociations`](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/files-and-shell.md#register-your-application-for-file-types), and open the page of Settings with its method `OpenSettings()`. |
| Bluetooth, location, and other devices of the Windows Runtime (WinRT) | The Windows SDK already has .NET types for them. | On .NET 10 and later, set a target framework with a version of Windows, such as `net10.0-windows10.0.19041.0`. On .NET Framework, add the package `Microsoft.Windows.SDK.Contracts`. Then use the types in `Windows.Devices.Bluetooth` or `Windows.Devices.Geolocation`. Microsoft describes both ways in [Call Windows Runtime APIs in desktop apps](https://learn.microsoft.com/windows/apps/desktop/modernize/desktop-to-uwp-enhance). |
| Drag and drop | WPF and Windows Forms have it. | Set `AllowDrop` on the control, and handle its event `Drop` (WPF) or `DragDrop` (Windows Forms). In Windows Forms, also set `Effect` in the event `DragEnter`. Without this, `DragDrop` never occurs. |

The Windows App SDK shows no notifications of an application that runs with administrator rights.

## Quality Gates For Contributors

The solution is `src\CP.ReactiveUI.Primitives.Windows.slnx`. You need the .NET 11 SDK. The solution builds on Windows, Linux, and macOS. The tests need Windows, the .NET 10 runtime, and .NET Framework 4.8.1.

```powershell
.\build.cmd Compile --Configuration Release
```

This NUKE target restores and builds the solution. Every compiler and analyzer warning is an error. The direct build does the same:

```powershell
dotnet build .\src\CP.ReactiveUI.Primitives.Windows.slnx -c Release
```

### What CI Runs

The workflow [`BuildOnly.yml`](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/.github/workflows/BuildOnly.yml) runs for every push to a branch other than `main`. It compiles the solution, and then runs the tests, checks the coverage and the .NET Framework references of the packages, tests Native AOT, and signs a test package. The [signing guide](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/.github/workflows/README.md) describes how the release workflow signs the packages.

The tests run five times. The Reactive runs compile the test sources against the `.Reactive` package.

| Run | Framework | Desktop package | Measures coverage |
| --- | --- | --- | --- |
| `net10` | .NET 10 | `CP.ReactiveUI.Primitives.Windows` | Yes |
| `reactive-net10` | .NET 10 | `CP.ReactiveUI.Primitives.Windows.Reactive` | Yes |
| `net11` | .NET 11 | `CP.ReactiveUI.Primitives.Windows` | No |
| `net481` | .NET Framework 4.8.1 | `CP.ReactiveUI.Primitives.Windows` | Yes |
| `reactive-net481` | .NET Framework 4.8.1 | `CP.ReactiveUI.Primitives.Windows.Reactive` | Yes |

### Run The Tests And The Coverage Check

Run the same steps from the repository root in PowerShell. Delete the folder `src\TestResults` first, because the coverage check reads every report in it.

```powershell
.\build.cmd Compile --Configuration Release

$name = 'CP.ReactiveUI.Primitives.Windows.Tests'
foreach ($framework in 'net10.0-windows', 'net481') {
  dotnet build ".\src\$name\$name.csproj" -c Release -f $framework -p:ReactiveTestShim=true
}

$bin = ".\src\$name\bin\Release"
$runs = [ordered]@{
  'net10'           = "$bin\net10.0-windows\$name.dll"
  'reactive-net10'  = "$bin\net10.0-windows\reactive-shim\net10.0-windows\$name.dll"
  'net11'           = "$bin\net11.0-windows\$name.dll"
  'net481'          = "$bin\net481\$name.exe"
  'reactive-net481' = "$bin\net481\reactive-shim\net481\$name.exe"
}

foreach ($run in $runs.Keys) {
  $options = '--minimum-expected-tests', '1', '--config-file', '.\testconfig.json', '--results-directory', ".\src\TestResults\$run"
  if ($run -ne 'net11') {
    $options += '--coverage', '--coverage-output', "$run.cobertura.xml", '--coverage-output-format', 'cobertura'
  }

  if ($runs[$run].EndsWith('.dll')) { dotnet $runs[$run] @options } else { & $runs[$run] @options }
}
```

The tests are TUnit tests on Microsoft Testing Platform. `testconfig.json` turns parallel tests off and has the coverage settings, including the files that coverage leaves out. Do not add `--coverage-settings`.

[`tools/check-coverage.cs`](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/tools/check-coverage.cs) merges the coverage reports. A line counts as covered when one of the runs reaches it. The script prints the line and branch coverage of each package with the parts that are not covered, and fails when a package is missing or has less than 100% line or branch coverage.

```powershell
dotnet run .\tools\check-coverage.cs -- .\src\TestResults
```

### Run The Native AOT Test

A second CI job publishes `src/CP.ReactiveUI.Primitives.Windows.Tests.NativeAot` for .NET 10 and .NET 11 and runs the native executables. A trim or AOT warning fails the job, so new code must not depend on runtime reflection, built-in COM interop, or runtime code generation. The publish step needs the "Desktop development with C++" workload of Visual Studio.

```powershell
$project = 'CP.ReactiveUI.Primitives.Windows.Tests.NativeAot'
foreach ($framework in 'net10.0-windows', 'net11.0-windows') {
  dotnet publish ".\src\$project\$project.csproj" -c Release -f $framework -r win-x64 -o ".\artifacts\native-aot\$framework"
  & ".\artifacts\native-aot\$framework\$project.exe"
}
```

### Rules For Changes

- Fix warnings. Do not suppress diagnostics.
- Write tests with TUnit, and use only TUnit assertions.
- Core generates its internal [CsWin32](https://github.com/microsoft/CsWin32) bindings from `src/CP.ReactiveUI.Primitives.Windows.Core/NativeMethods.txt`. Add native functions to that list, and keep the generated types behind the managed API of the library.
- Package versions are in `Directory.Packages.props`.
- Add a `Reference` item to the project when a public member uses a type of another .NET Framework assembly. NuGet writes it into the package. CI packs the libraries and checks this with `dotnet run ./tools/check-package-references.cs -- <packages folder>`.
- Run `pwsh ./tools/Update-ApiReference.ps1` after a change to the public API. It writes the API reference again and compiles its examples.

<!-- BEGIN GENERATED API REFERENCE -->
# Public callable API reference

Every public method, overload, constructor, operator, conversion, delegate invocation, property and indexer has an exact signature, description and compiled C# example in the linked reference pages. Availability is recorded for each target framework. Examples accept valid existing typed inputs and are compiled without execution; retain native resources for their required lifetime. Observable sources subscribe directly; operation adapters observe their result before subscribing. Subscription examples return an IDisposable that the caller retains and disposes to control the subscription lifetime. Synchronous desktop methods support deferred fluent observation. Native buffer, pointer, span and by-reference methods retain direct calls.

Regenerate: `pwsh ./tools/Update-ApiReference.ps1`.

## CP.ReactiveUI.Primitives.Windows.Core

### CP.ReactiveUI.Primitives.Windows

- [CP.ReactiveUI.Primitives.Windows.WindowsLogging](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/77c478a6eeb4.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations

- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2cf081ec3bab.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessagesExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/499ea87d0c89.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WtsSessionChangeEvents](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0c2bc78d6c93.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Native

- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Native.WndProc](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/539d4cf6a64e.md) — 5 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Structs

- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Structs.Msg](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e05f8454f37c.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Structs.WindowMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0de1d2a3a88a.md) — 7 callable members.

### CP.ReactiveUI.Primitives.Windows.Interop.Com

- [CP.ReactiveUI.Primitives.Windows.Interop.Com.ComProgIdAttribute](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ebccf0099889.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Interop.Com.DisposableCom](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f050cd85f8f9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Interop.Com.IDisposableCom<T>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8896458d7eb4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Interop.Com.IOleCommandTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6916915ef95e.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Interop.Com.IOleWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a07b4bb66a66.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Interop.Com.Ole32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7f54299001e3.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Interop.Com.OleAut32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/02c1b378cab9.md) — 4 callable members.

### CP.ReactiveUI.Primitives.Windows.Native

- [CP.ReactiveUI.Primitives.Windows.Native.BitmapAccessor<TPixel>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bedd72fbe4c9.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.BitmapAccessor<TPixel>.ProcessRowDelegate<TRowPixel>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/903a74804804.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.BitmapAccessorExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1a15fcc51968.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Win32](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2b2db3f5a9f4.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.WindowsVersion](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/536b4464d39b.md) — 16 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Enums

- [CP.ReactiveUI.Primitives.Windows.Native.Enums.AdjacentTo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/08c43bab4e54.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Enums.HResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4b3ffbd1eaa5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Enums.Win32Error](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/467d54215bf2.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Extensions

- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.EnumExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/042189dd27df.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.HResultExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c529088acf3f.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.NativePointExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fd60733b4cbd.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.NativePointFloatExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f73be8ab4325.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.NativeRectExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6699d3b8d801.md) — 31 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.NativeRectFloatExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2272271a220e.md) — 31 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.NativeSizeExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f691aeea2ecc.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Extensions.NativeSizeFloatExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b3e7ce397505.md) — 3 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Gdi

- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Gdi32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/689c43fb36d6.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/10c13f2df83a.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a07b075273ed.md) — 3 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums

- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.BitmapCompressionMethods](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/71ab7197e8eb.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.ColorSpace](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/625bb485c4ff.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.DeviceCaps](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3ceefd54bcb0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.DibColors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a3e3c6e91d6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.GdiPlusStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e03d89f441fe.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.GpUnit](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b3449925d4fa.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.RasterOperations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/93300528c710.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles

- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeCompatibleDcHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/737a79251d91.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeDibSectionHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/62a0f98e32ba.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeGraphicsDcHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a5beb50b9fba.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeHBitmapHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d3ba5d6017c6.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeNonDisposableObjectHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9c04cd06a0cb.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeRegionHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/21656a9dbe1c.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeSelectObjectHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/92f5fc502dd1.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles.SafeWindowDcHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ad5e679102a2.md) — 8 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs

- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.BitfieldColorMask](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/62ac2e258f0b.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.BitmapFileHeader](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/edcfea9bc9e9.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.BitmapInfoHeader](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c32033b1e41c.md) — 21 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.BitmapV4Header](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f657b72fef6e.md) — 30 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.BitmapV5Header](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7bff0e3230c7.md) — 34 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.BlurParams](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/caec2331bb2a.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.CieXyz](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/466a12ce66a0.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.CieXyzTriple](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7b5994ac6489.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.GdiBitmap](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/609fdee79873.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs.RgbQuad](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d7470fd951c2.md) — 10 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Kernel

- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Kernel32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/46eb5f44d720.md) — 51 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Kernel32ApiExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7034b84ab6d9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.PackageInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/547d4fd85ec7.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.PsApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9b66a5074834.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.RestartManager](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6a9a21d06376.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.RestartManagerApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af854a4900ab.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.RmStatusCallback](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2dcfa58617f2.md) — 5 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums

- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.DefaultDllDirectories](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/15e32245b754.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.GlobalMemorySettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ae3e8dff6a31.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.ProcessAccessRights](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/33276baf3b43.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.RmAppStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f99aff0b136e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.RmAppType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f38ee5e717da.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.RmRebootReason](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0a62b6aa7c63.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.RmShutdownType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/379d3342b611.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.ThreadAccess](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/65279dd1e806.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.WindowsProducts](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2a90b8255bf3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.WindowsProductTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c95c1a3fe671.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums.WindowsSuites](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9bb029ddd5c4.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs

- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs.OsVersionInfoEx](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e71f8164030a.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs.RmProcessInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3ff29615d076.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs.RmUniqueProcess](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c3dfd91f285e.md) — 9 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Security

- [CP.ReactiveUI.Primitives.Windows.Native.Security.Advapi32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4ccf7d79d006.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Security.RegistryMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e4eefe9f45ea.md) — 4 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Security.Enums

- [CP.ReactiveUI.Primitives.Windows.Native.Security.Enums.RegistryKeySecurityAccessRights](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/462b6104a66d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Security.Enums.RegistryNotifyFilter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/98d4394204ab.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Security.Enums.RegistryOpenOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bcc3250b6991.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Security.Enums.TokenInformationClasses](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6c95c1e7d8fe.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Shell

- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Shell32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3432d5fce17d.md) — 16 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums

- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c5753f215fc6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarMessages](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4805b2d422fc.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/20e3d798d3e6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.ShellFileAttributeFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f4f7363918a9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.ShellGetFileInfoFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7f8e621fe6ff.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles

- [CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/648ca7a71caa.md) — 6 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs

- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs.AppBarData](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/58ed7912ebb9.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs.ShellFileInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/511278719998.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Structs

- [CP.ReactiveUI.Primitives.Windows.Native.Structs.NativePoint](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/013cc49f0dca.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.NativePointFloat](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/071d16bedec7.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d1d5e0d6e6d2.md) — 40 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRectFloat](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/85ec8e5d8b47.md) — 46 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeSize](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d089f4919591.md) — 30 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeSizeFloat](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4becf0a65dc9.md) — 35 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats

- [CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats.Bgr24](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ac04c9305663.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats.Bgra32](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5dfd1a7316ae.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats.Indexed8](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b1ef488190bf.md) — 9 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.TypeConverters

- [CP.ReactiveUI.Primitives.Windows.Native.TypeConverters.NativePointFloatTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ca5e10e91bb6.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.TypeConverters.NativePointTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/304695a128a7.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.TypeConverters.NativeRectFloatTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4f6f01e0074.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.TypeConverters.NativeRectTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f282eadcda03.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.TypeConverters.NativeSizeFloatTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/de25fa645857.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.TypeConverters.NativeSizeTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e4f04d3e3c58.md) — 5 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.UserInterface

- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.DisplayInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/828f5b8d09ee.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.User32Api](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8ad32c22b8ed.md) — 149 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.User32Api.EnumWindowsProc](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a1b58f0f38a5.md) — 7 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums

- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ClassLongIndex](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e69c6046e7a4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.CursorInfoFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/de52ee71db44.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.DesktopAccessRight](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ec2f3671f402.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ExtendedWindowStyleFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/282e67d38679.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.GetWindowCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3d18ae7fe6eb.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.MonitorFrom](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c997b4fa106e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.MonitorInfoFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f820bc30b49b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ObjectIdentifiers](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4e3a68972402.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ObjectStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/becb1d62606b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.PrintWindowFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e2d4a52acaab.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.RegionResults](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1bf2a7a99be9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ScrollBarCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/096965c1c336.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ScrollBarStateIndexes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3e4e52c96ef5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ScrollBarTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/078e177a3c58.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ScrollInfoMask](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b4778e73e53b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ScrollModes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8705f8501a0e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.SendMessageTimeoutFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d093a52f0e55.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.ShowWindowCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b76603271c87.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.SysCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/46e80610fcc3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.SystemColorIndex](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0b1b863bea6b.md) — 40 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.SystemMetric](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f127cce27129.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.SystemParametersInfoActions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7167c8e12718.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.SystemParametersInfoBehaviors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7dd40b8b3f7d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.TitleBarInfoIndexes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/84f66cc67f55.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.WindowDisplayAffinity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d77ba7eb9323.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.WindowLongIndex](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/76ae0f0403bd.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.WindowPlacementFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/20f366ef4be4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.WindowPos](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/248f34b94b8e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.WindowsClassStyles](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5236c1c5430a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums.WindowStyleFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e6f20592833a.md) — 27 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles

- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles.SafeCurrentInputDesktopHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/79c1f493f9fa.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles.SafeCursorReferenceHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cf0b947fac81.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles.SafeMonitorHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c76ce59645af.md) — 3 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs

- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.AnimationInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c93fbc3c9c31.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.CursorInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5e017dfc489e.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.MonitorInfoEx](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ecbce1452f0a.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.ScrollBarInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6c23c6129071.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.ScrollInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6d129ba591a1.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.TitleBarInfoEx](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7f86f467c606.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.WindowInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/040435cbe426.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs.WindowPlacement](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/290aa8191096.md) — 13 callable members.

### CP.ReactiveUI.Primitives.Windows.Native.UserInterface.TypeConverters

- [CP.ReactiveUI.Primitives.Windows.Native.UserInterface.TypeConverters.WindowPlacementTypeConverter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0624db128a96.md) — 5 callable members.

### CP.ReactiveUI.Primitives.Windows.Operations

- [CP.ReactiveUI.Primitives.Windows.Operations.WindowsAsyncOperation<T>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f63719be3b08.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0831277ff95c.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation<T>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/17eca6807c62.md) — 4 callable members.

## CP.ReactiveUI.Primitives.Windows.Integrations

### CP.ReactiveUI.Primitives.Windows.Integrations

- [CP.ReactiveUI.Primitives.Windows.Integrations.IntegrationOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7856522c415c.md) — 15 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Browser

- [CP.ReactiveUI.Primitives.Windows.Integrations.Browser.ExtendedWebBrowser](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ff2055f379ac.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Browser.InternetExplorerVersion](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8569876cbc58.md) — 9 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.WinFrame](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2da8c03a27a6.md) — 16 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums.ConnectStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6fe0b14ae608.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums.EventMask](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4f328091bf5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums.InfoClasses](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d7f06c4bd388.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.CcmHostOperationResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/73461aeb0111.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.CcmHostSessionInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e1b4795ac78c.md) — 40 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.CcmHostSessionInformationResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4e47662a1d1c.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.CitrixHostSessionManagement](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c50f270c83f7.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.DelegatingCitrixCcmHostSessionApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/728716cf7839.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.DelegatingWtsSessionNotificationApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d72671c15660.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.ICitrixCcmHostSessionApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/884cd90feb72.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.IWtsSessionNotificationApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/51d9263463c9.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.NativeCitrixCcmHostSessionApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c87a1716b088.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.WtsSessionNotificationRegistration](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a95e55a4c04b.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.WtsSessionNotificationScope](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0aeb19e05d2d.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelCloseResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/16fe2004e239.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelData](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8c9bfe560a7b.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc8047e257c0.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelEventKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/58779c86d458.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelFeature](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7bd6dffbf419.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelFeatureRegistration](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/04455733a282.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6d74ea4ac18a.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelIpc](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3c31f686c752.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelOpenRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/90576e6df796.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelOpenResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aadfde401cad.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelSession](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d0e44228c151.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/52333b4d4a4f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelWriteRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4b1f78e5cf18.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.CitrixVirtualChannelWriteResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/26f299d13c2a.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc.ICitrixVirtualDriverAdapter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4cf29ca98c12.md) — 6 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixConnectEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7178637a4eab.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixDisconnectEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f563a962baf9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixICAFileInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/254db8968d5d.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixICAFileParseEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3bece47b7d47.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixLifecycleEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e945bb583adc.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixLifecycleExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8b3e937130d6.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixLifecycleObservables](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0d9f92c68cc9.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixLoginEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8c851e983ac0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixLogoffEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/096df60965d4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixObservableLifecycleEventSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9d8b4e0fee19.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixSessionInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0ac399a40687.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixSessionLifecycleEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3f5107a8c9b9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixSessionStateChangeEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/26e2a87fb799.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixWindowCreatedEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f2ab9ef92876.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixWindowDestroyedEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c081c7c31af5.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixWindowInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b0fb240f1513.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.CitrixWinFrameLifecycleEventSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/81a22bbf7d2c.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle.ICitrixLifecycleEventSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/587d9d476e0c.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.AppInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d2b98b70e34b.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.ClientAddress](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4aba73c1c1ba.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.ClientDisplay](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0d17a984984a.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.ClientInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/159c19086c1e.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.ClientLatency](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e28b9dd5467c.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.OsVersionInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d7d62aa1b67e.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.SessionTime](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f5d4cc057fb2.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs.UserInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6cc36529f726.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry

- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixApplicationFailureTelemetryEntity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eef983f1022b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixMachineResourceUtilizationTelemetryEntity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/07b5c8b05a58.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixMonitorTelemetry](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/55a2a9c43472.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixMonitorTelemetryOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/084e1d09a894.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixMonitorTelemetryRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aab84466fbd3.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixMonitorTelemetrySnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9becf60b9ff9.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.CitrixMonitorTelemetryUriBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/70e2f7b8041e.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.DelegateCitrixMonitorTelemetryTransport](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fe831b5825f4.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry.ICitrixMonitorTelemetryTransport](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a226a8b235ac.md) — 1 callable members.

## CP.ReactiveUI.Primitives.Windows.Reactive

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccentPalette](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0e6ba6bc9b40.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilityMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4f3c732eee42.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4ad7e8dae12.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.ThemeMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/03f9a1c44ac5.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.ThemeSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d0d84743701b.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.WindowsColorMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3b9219c9d1a6.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Apps

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Apps.AppQueryExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e4930b2b1e7f.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardAccessDeniedException](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/73462c39930d.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardByteExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/000d1abb6cc0.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardCloudExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eaab28489254.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aaafbcc5140b.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFormatExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e310bd76ba0f.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardMiscExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/32976518a9e0.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardNative](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8fa9e5939f2a.md) — 27 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardObservation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/08e7f5cb1150.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardRenderFormatRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8eec2d69aa42.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardStreamExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d20da702192a.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardStringExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/80958bc275ef.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardUpdateInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eac9cdc5a0b1.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/be31ea83ce42.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.StandardClipboardFormats](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fcf5dec3f920.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.DwmApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/856edf7d040e.md) — 52 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums.DwmBlurBehindFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/de17838084c0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums.DwmSetIconicLivePreviewFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aedaf8c43b2b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums.DwmSystemBackdropType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e49768a352e1.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums.DwmThumbnailPropertyFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aa823da67670.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums.DwmWindowAttributes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8597aff539bd.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Enums.DwmWindowCornerPreference](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f12c47781124.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Structs

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Structs.DwmBlurBehind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e1a61dd8f6c6.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Structs.DwmMargins](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9d4869780209.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Structs.DwmThumbnailProperties](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7105877ca428.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.DeviceInterfaceChangeInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e90de83f1df1.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.DeviceNotification](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/228afd813663.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.DeviceNotificationEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b52e16ea6891.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.VolumeInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4595e2b45150.md) — 3 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Enums.DeviceBroadcastDeviceType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3c41a9978458.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Enums.DeviceChangeEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0f3da537eec6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Enums.DeviceInterfaceClass](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/973a689077f9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Enums.DeviceNotifyFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6b6d0413f259.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs.DevBroadcastDeviceInterface](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f66d98013f8d.md) — 23 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs.DevBroadcastHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af020073c217.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs.DevBroadcastHeader](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a38063928394.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs.DevBroadcastPort](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1e2f1ffa1ff4.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs.DevBroadcastVolume](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/39cef5f7f404.md) — 9 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayPath](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/01ea6cf52829.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayRotation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0b609bddb408.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayTopology](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bc8b01c30bb9.md) — 5 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.BitmapScaleHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fb9f1d71db52.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/40534641540c.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/70ff418d0b62.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiCalculator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d63207ee80c9.md) — 30 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiChangeInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ad091ecd0cbc.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4b1705fdc824.md) — 37 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.NativeDpiMethods](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5d5a2933d188.md) — 47 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.DialogDpiChangeBehaviors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4c9cdb3db133.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.DialogScalingBehaviors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e72ded9c4d60.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.DpiAwareness](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9ab4102698b6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.DpiAwarenessContext](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/89bb890aef2f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.DpiHostingBehavior](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b5c8280d8e84.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.MonitorDpiType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fd324cdbdfbf.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5558d9e32432.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.DpiUnawareFormBehavior](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/169b82f45587.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a07fe374dbdd.md) — 4 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Wpf

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Wpf.WindowDpiExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fb2b23f995b6.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.AppCommandFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/823c31d774b4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.InputOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/35b05363b6ac.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.InputOperations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/48c4e32ef542.md) — 24 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.NativeInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f3ef2b2697de.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.RawInputApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/860b37aa8ebb.md) — 20 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.RawInputDeviceChangeEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9063c8851607.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.RawInputDeviceInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7516ed275831.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.RawInputDeviceMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5ac84c14ad30.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.RawInputEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/06334e316492.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.RawInputMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a15035a49e6.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllerBattery](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e77c8f2327fd.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllerBatteryLevel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/63fc89f1a145.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllerBatteryType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fddafdfdea72.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllerButtons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c3b5b18897ae.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllers](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9be391c13eb9.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllerState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0b305448eebb.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers.GameControllerStick](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/698c829a112a.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.AppCommand](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/823ea576dbf5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.AppCommandSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/60f8b8f443d3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.ExtendedKeyFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7e93eb421431.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.ExtendedMouseFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0ef0195e156e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.HidUsagePages](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0897d48fde3c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.HidUsagesConsumer](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/40db543ca357.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.HidUsagesGeneric](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0a8987323a7d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.HookTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4b4723b89f54.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.InputTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f19c426f4377.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.KeyEventFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fa6400d08078.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.MouseButtons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/95aa590c2000.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.MouseButtonStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dbbfadf80953.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.MouseEventFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4f962dfe0b94.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.MouseStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/120a17adbdc6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.RawInputDataCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/91edf8ef0067.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.RawInputDeviceFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/34ecc0b9ac43.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.RawInputDeviceInfoCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8d1975046d00.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.RawInputDevices](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8798ba436180.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.RawInputDeviceTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d04a566826d9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.RawKeyboardFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c70c5d1c6d29.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.UserActivityState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f1b043379c7f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d92eb45b66ac.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1a50bea64afe.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/76acb6de4e30.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeys](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/06d34a75a6af.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.IKeyboardHookEventHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/56b304b61f95.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyboardHandlerExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ab0e6175f8ed.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyboardHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7207b6ffe22e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyboardHookEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8c34c449ba20.md) — 30 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyboardHookExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3264882ce1c3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyboardInputGenerator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2a79521b6478.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyboardLayouts](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/52b924989cd7.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyCombinationHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/579816142837.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyHelper](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0311dd9e0f2b.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeyOrCombinationHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f7263cf9d240.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.KeySequenceHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/600dc15505b2.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.LockKeys](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/71b9d5a9cdc0.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.VirtualKeyCodeExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6dbcc84ce006.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse.MouseHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0fd5aae2277d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse.MouseHookEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e4b355c71d6b.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse.MouseInputGenerator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f9f36c89c67b.md) — 17 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PenButtons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/edb156a6c20b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerAction](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/75cef96589e6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerDeviceKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9ffa82f2d40d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/387a518feb96.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInputFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/13febfd2d4bb.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.AppCommandInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/113354015e84.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.HardwareInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/172ac1893651.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.Input](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/afb3513499e4.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.InputUnion](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c349a75e2174.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6bcfb8a34abe.md) — 17 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4bcd7afe7f08.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLowLevelHookStruct](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6a7333e9fe24.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LastInputInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/333243d3edf9.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a1f1daa7d1c7.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.MouseInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/475e6fa6a5b0.md) — 26 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.MouseLowLevelHookStruct](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2b988d18b13e.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7843b8787876.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawHID](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2194fcabc587.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/337cac7c3211.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/59ad24c706da.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputDeviceInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/918ab1e87df9.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputDeviceInfoHID](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/510555a13488.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputDeviceInfoKeyboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1223894827b3.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputDeviceInfoMouse](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/907f8be9f24e.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputDeviceList](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6ba251ae1160.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawInputHeader](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3884ea7b2fb4.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawKeyboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7e61cdce7a68.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.RawMouse](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/feb3fff1e45a.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.ApplicationRestartManager](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a8fb4920b90f.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ec4ebab253bf.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bdda34720829.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b817bf0deee5.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.InstanceActivation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9f55d87c4253.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.ShutdownBlockReason](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fcb3af055464.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.SingleInstance](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/728349d15909.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.SingleInstanceScope](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0a3531bbfcad.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.StartupRegistration](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/176eef5724a2.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.StartupState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc1a14786797.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.ApplicationRestartFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/59eee43728fe.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/98fe47ca0497.md) — 27 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e92208dd9aa8.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioDeviceChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/72d119cb8a9a.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioDeviceChangeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f118c1abed2f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioDeviceKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/50cafb8c0aff.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioDevices](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/89ee9c6c3b7a.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioDeviceStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a3b07d78819b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioFormFactor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a64383d3ad36.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioRole](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4a51fd1ef14.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioSession](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/93de9c205cee.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioSessionState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/483b49c4bcd9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d50868084b56.md) — 17 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioVolume](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4ba5ad3c435.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.WinMm](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3624e0399f44.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.Enums.SoundSettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/50460cae413a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.Enums.SystemSounds](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fcea4bb140c1.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.MessageLoop](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9ac2b31b98b5.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.MessageLoop.MessageProc](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/125a7b207f15.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.SessionChangeEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/52abcaf3c48a.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.SessionListenerScope](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/edd1338b270e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.SharedMessageWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d945639a635a.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WindowMessageInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/06f7a95e3bda.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WindowsMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/788d22585fac.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WindowsSessionListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b3a8a0d0caca.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WinProcFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/29a7eb327fec.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WinProcHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9897d01f4c8e.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WinProcHandlerHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/56e6fb80ccf8.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WinProcListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/208071362219.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging.WinProcWindowsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b202b1ce865f.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.DisplayPowerState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/78e54cd2ace2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.EnergySaverMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/def8826800e5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerBroadcastListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ea4df67468df.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerManagementApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c2de32f97108.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0f0ed72c332d.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerRequestExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a5d7b1ae541c.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerSettingChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/abb8917ee435.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerSettingListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c2156a87d107.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.PowerSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/be8ab357e9f0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.SystemStateApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3d2092853b12.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.UserPresence](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a096a8dfee01.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.WaitableTimer](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d7ae510fb59d.md) — 21 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.Enums.ExitWindowsFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/44611dbe08d2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.Enums.PowerBroadcastEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a7d72860ca16.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.Enums.ThreadExecutionStateFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/742c79d6dd38.md) — 27 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrinterConditions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4579f132207.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrinterInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cd28642da750.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrinterMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e6a6fa121848.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobCommand](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b4a43222018b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b800b298ab80.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2b9dda5ca95f.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintQueueSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b238f59feb99.md) — 4 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.CommandLineArguments](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/480d0c0cd1f2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessCommand](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/285ed8f5a305.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessElevation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/259f6acdda70.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessElevationKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af436e769df3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessElevationState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc06333e8349.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessIntegrityLevel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2e6dd44a09a0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessJob](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2dc89a24b06c.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessJobEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6441dc5972fe.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessJobEventKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1364f642bd32.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessJobLimits](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9bce907a15d8.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessJobStatistics](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/32f8475ea077.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/919db0805d62.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessMessageKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b14e0b06ab0a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ProcessResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dd6e9389be30.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ShellLaunchBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aade94a27e33.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ShellLauncher](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7ac075ab8ed6.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ShellLaunchResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2f6e64cec34c.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes.ShellLaunchStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/06999b42103e.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5a82a13430f3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialPersistence](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/86835dedcd76.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialPrompt](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e033f104325e.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialPromptOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/109b71521f6f.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialPromptResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1f835e43f468.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialStore](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/678c3376f9ad.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.SecurityCenter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fd94bd9325c2.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.SecurityCenterStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f151b866bfd9.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.SecurityHealth](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c5cbef503d17.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2cb5dbc7d68d.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.ApplicationAssociations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2d9285e58f44.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileAssociation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1cbe6e20ff27.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileAssociations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7f4178400413.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b54fc4ab7a6b.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.UriSchemeAssociation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6ce01c4908ac.md) — 6 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.FileDialog](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d9a0851950a1.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.FileDialogOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a6eb2f692ebb.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.FileDialogResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1769dedde7fd.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.FileOpenDialogBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0ca72c94306c.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.FileSaveDialogBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bac92a04f64a.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.FolderPickerBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6b22d1edf130.md) — 6 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ExistingFiles](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3dae3dc2e690.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e54562511849.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemChangeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/59d35d7206fe.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4eb7a7d1c7b3.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c4afc759fab1.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.KnownFolder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aaadd68452ee.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.KnownFolderOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/57d08d918d85.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.KnownFolderPaths](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ff03c1228ee4.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBin](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f1c02bf7199c.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinEmptyOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/52a5f1e8d029.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fa1c1c328eed.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/beccab86423c.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChangeKinds](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/67e82088fc27.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChangeMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3e22381fc497.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/754e946cd4bc.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileAction](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e0b3713b3cec.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a50f9b1ad7db.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc0f9ed3d6cf.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/690b7b8d8eb1.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationProgress](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/11e825d0082d.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationProgressKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3504463dd4c2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/53b07adc0def.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileProperties](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a216d7f7f6d2.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellShortcut](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8ec78149d737.md) — 20 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f75e7d3fbb1f.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.CapturedCursor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b473c69dca04.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.CursorHelper](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0187fea7601f.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.FileImageKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d9f58afb3686.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.FileThumbnail](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/626bd1c36139.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.IconExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bf04dcb116c7.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.IconFileWriter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/53f2d26e0db5.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.IconHelper](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/746e182e6dc2.md) — 26 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.IconStreamExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e07308fe7035.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.NativeIconMethods](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/df5b5a380b7f.md) — 16 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.CopyImageFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b45a393da8b9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.DrawIconExFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7ec51bacc7c7.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.FolderIconType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/04b48b171567.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.IconMetricSize](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/32c8f74c8a0d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.IconSize](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/62c43b928447.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.ImageType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c140e07bfe1a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums.LoadImageFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/81eb0f6b6481.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs.GrpIconDir](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5f478fc2e177.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs.GrpIconDirEntry](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/234022707c5f.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs.IconDir](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/51b6fc398ef2.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs.IconDirEntry](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/47e1af12edd3.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs.IconInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/337a250de39e.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs.IconInfoEx](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/463312b37630.md) — 18 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/312d7a2dabbf.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloonIcon](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b5957ced2bcf.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/15feb7dfacf1.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5d23a4818f66.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEventKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/947b667fb2df.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4d935f090e3b.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.UserNotificationMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7b03f2f44d43.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.UserNotificationState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/92c0b62f9542.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.AppBarExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2e396fc8785c.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.AppBarPlacement](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b47030137410.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.AppUserModelId](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e570c3465d88.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpList](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/50d89af05d27.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListCategory](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6fe1c55f9c77.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aec6dff6b34c.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListDocuments](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1dd522e5ef12.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListItem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9771f1bbec79.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListUpdate](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/84cc85f503bc.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarButton](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/936a8a6bafd9.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarButtonFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3f695d8e3373.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarButtonWindowsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc877d9a869a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f6e9404f1703.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarProgressExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8c374fe97700.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarProgressState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/42c960676dfa.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2e6d1ef9defa.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.ThumbnailButton](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9219d990097d.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.WindowAppIdentity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/34bdf45eb367.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.WindowAttention](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/54dc8b259d66.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.WindowFlashParts](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/882318b90e66.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software.InstallationInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5412044e292a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software.SoftwareDetails](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/10e50f70d4a2.md) — 29 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.BrightnessDisplay](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b0df249e61fa.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.BrightnessMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ebb8afac5fab.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.BrightnessPanel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f866f6e92d1c.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.BrightnessSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/be104d821ad2.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.BrightnessSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6337dd0c713d.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.BrightnessTransport](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/638c3b83c049.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.CpuMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5e716a482f48.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.CpuSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f119094cfafe.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.CpuSetInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c7d095ac51e2.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.CpuTopologyMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/81212f215855.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.CpuTopologySnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ea9c7e681ab8.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.CpuUtilization](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a2c65ccb0b1.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.EventLogFilter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bc62fd671598.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.EventLogItem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2a042cb16496.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.EventLogMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc273d78cb43.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.EventLogSeverity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/938b3c2ba3d3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.GraphicsAdapter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/92094b180928.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.GraphicsEngineSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/12f305072fa5.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.GraphicsMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aecdc5881dde.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.GraphicsSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ff8f064b0cdc.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareBaseboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a7d0650875ac.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareBios](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/718487488913.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareDisk](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/50ccd3f206f7.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareMachine](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c4c0174b05f3.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareMemoryArray](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/59db47253080.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareMemoryModule](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8c03e7f3067a.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a32e5971b51.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareOperatingSystem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/113a044cf944.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwarePhysicalDisk](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/906314d7b075.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwarePnpDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f51e3c1270ae.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareProcessor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/42cd1defede4.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.HardwareSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/12aa9462e906.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.IThermalSensorProvider](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6ad9ebacdd0a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.LogicalProcessorSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/28649362479f.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.MemoryMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dd1891fd2ed7.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.MemorySample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/686b60a0ce2d.md) — 17 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.MonitoringOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a1ca2a63f8f.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.MonitoringResult<T>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/09d6da1a588d.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.MonitoringSections](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/148e7863fa8c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.MonitoringStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b4a9115cdf47.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkCategory](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4d7af2de7d50.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkConnectionsSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6f2b22dabcb2.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkConnectivity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d430b9f22508.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkCostLevel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/659834687636.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkInterfaceSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7f19058c0595.md) — 27 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7018932c354a.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkProfile](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ad0acf548f66.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkProtocolStatistics](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/76cdbacc7a70.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkReach](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c54c4eba028e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3e44349c1b64.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NetworkTcpConnection](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/20031da81541.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.NvidiaSensorProvider](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4ae749e31872.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PerformanceCounterMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/75bfe737e72a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PerformanceCounterQuery](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/24dbaa8bc432.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PerformanceCounterSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/14d9b79df1e6.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerBatteryFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3652e2dcafa2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerConnection](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b3b57c45673c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/82dbaaf9feec.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerPlan](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8626281dbe0b.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerPlans](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/992325b866ff.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/941e238abff4.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.PowerSettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/41884d0cf64e.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessExit](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c7529c727ed5.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/670f117db9b6.md) — 26 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aad5ebee97e9.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d5514accad9e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/469dd46d3170.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ef7995ac35a0.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ae6c3de7f6c0.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceControlResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fe349a513dcf.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e9f1fb5ec930.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e2cf13c919f7.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bb784f8198e0.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceStartMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a5887080a11b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e1cab0592f18.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1bd856bcfe30.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ServiceTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4ca383f8027f.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.SessionMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/30b23811c3a1.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.StorageDiskSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/070ffe6f596b.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.StorageDriveSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b1057afbaf84.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.StorageMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/efdfb7843eef.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.StorageSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/00b29de45223.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.StorageSpace](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4623784b0dd5.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.SystemMonitorBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4a0530204a60.md) — 23 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.SystemSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ee973004876c.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ThermalMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/47b19004cb6f.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ThermalSensorSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c5fdbc4eb5f2.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ThermalSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d73f26709a8b.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f8ad7bd3faef.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagementException](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2edb32fa9938.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsSession](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4076c719033a.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsSessionState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4219f2dab28c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsSystem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/416f45ef28b3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/19d2c5a4adf6.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessChangeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f327679953c6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a05daf3dfbf6.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessInterface](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c088f67d721f.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessInterfaceState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6748d72cf7ed.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b4bcb0cc4293.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessNetwork](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af62de6e1e62.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c1456d2ebc07.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiQueryResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fa2cd19589df.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiQueryStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d8d572bcbfff.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiRow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fcd77033adcf.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal.ConsoleControl](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/384a472e99ba.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal.ConsoleControlKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f32baab2afa1.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal.ConsoleControlMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f2743061260b.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal.ConsoleWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/33656da70437.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.BitmapExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/695004bc172e.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.EnvironmentChangedEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b321f2f05ac7.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.EnvironmentMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/624540f3b3ca.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.FormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3c6b451e9019.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.IInteropWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2ea25f9be999.md) — 25 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2a772169f548.md) — 29 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindowExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/74b7e19be511.md) — 55 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindowFactory](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2cb7e4721871.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindowObservationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2d2906768d3c.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindowPlacementExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d10fd8e96ae6.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindowQueryExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6eeaa5194e41.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.InteropWindowStateExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ac8188b933fd.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.SafeNativeWindowHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d373c8c6949c.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.SafeWinEventHookHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0ab93d942b08.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.SystemTimeChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/80530ce4ac1c.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.VirtualDesktopExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/72c423edcde7.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WindowScroller](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/265ca526a033.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WindowsEnumerator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fdb3d181f0f4.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WindowsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/04321bdfc7e2.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WindowsMove](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fce9c9d9cdd0.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WindowsMoveBlockMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e5c2433927be.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WinEventHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/104051b9cbdd.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.WinEventInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/29bb4b069de6.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.Enums

- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.Enums.InteropWindowRetrieveSettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e107d516fbc7.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.Enums.WinEventHookFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0b6e6a24c512.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.Enums.WinEvents](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6f2895a417f3.md) — 1 callable members.

## CP.ReactiveUI.Primitives.Windows

### CP.ReactiveUI.Primitives.Windows.Desktop.Appearance

- [CP.ReactiveUI.Primitives.Windows.Desktop.Appearance.AccentPalette](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8d9520ead4ac.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Appearance.AccessibilityMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7726f2dd2c74.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Appearance.AccessibilitySnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c2c49bee323c.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Appearance.ThemeMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/631b6ded660b.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Appearance.ThemeSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f648d82be3fe.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Appearance.WindowsColorMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ec8537693cbb.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Apps

- [CP.ReactiveUI.Primitives.Windows.Desktop.Apps.AppQueryExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dac13e9af2cc.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard

- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardAccessDeniedException](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6900ad4e7acd.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardByteExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3989b339175d.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardCloudExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c55c90bee84a.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardFileExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/280ded5c2a55.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardFormatExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b05740b2c6fd.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardMiscExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bd1835557a11.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardNative](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/92ab593ec1a3.md) — 27 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardObservation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e47146e53efe.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardRenderFormatRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/24f380393feb.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardStreamExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5863c84aeb77.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardStringExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cbe4edf10c79.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.ClipboardUpdateInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e41c14736320.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.IClipboardAccessToken](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/31a94bdab7dd.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.StandardClipboardFormats](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d87d5492e3ad.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Composition

- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.DwmApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d19bf56e4cdf.md) — 52 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums.DwmBlurBehindFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9fc69ffdba4e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums.DwmSetIconicLivePreviewFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b12c21a2deb9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums.DwmSystemBackdropType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f99b180d0f11.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums.DwmThumbnailPropertyFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f6d6b1ccfd7d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums.DwmWindowAttributes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/80ef324cbcac.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums.DwmWindowCornerPreference](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e6137e274aba.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs

- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs.DwmBlurBehind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3cdf82bf79ca.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs.DwmMargins](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/09a2b3fde511.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs.DwmThumbnailProperties](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/108b0561b55b.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Devices

- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.DeviceInterfaceChangeInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/615b1cc02bc1.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.DeviceNotification](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0684ae916143.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.DeviceNotificationEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a9140dfea4e4.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.VolumeInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a81695674338.md) — 3 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums.DeviceBroadcastDeviceType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b3d519389eaf.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums.DeviceChangeEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/86ebe0eadb21.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums.DeviceInterfaceClass](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ea9f4d0cd8c2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums.DeviceNotifyFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9e7b18daea1a.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs

- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastDeviceInterface](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6fbf95ebbba8.md) — 23 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/52fe3c70c3a0.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastHeader](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fd1e3c18287b.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastPort](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9e9148995421.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastVolume](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a66cfb2d1ba7.md) — 9 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Display

- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayPath](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2f9647832db9.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayRotation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/35cba13c663a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayTopology](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/34ee41b785b2.md) — 5 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi

- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e98397f687db.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bcdcb57a51b4.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b7e59d391117.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiCalculator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d2bbce2afcdc.md) — 30 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiChangeInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/23f8279a92aa.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4810db616a4.md) — 37 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.NativeDpiMethods](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c2f2854905f7.md) — 47 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.DialogDpiChangeBehaviors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/487fb48643a6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.DialogScalingBehaviors](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/991089b2f409.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.DpiAwareness](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ba4f46665a41.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.DpiAwarenessContext](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2f44b7644b3a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.DpiHostingBehavior](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/df4a2403dd33.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.MonitorDpiType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/18b0266a655d.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms

- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8cda5b93fa5a.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiUnawareFormBehavior](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c429fc28b36f.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.FormsDpiExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/816d654b9902.md) — 4 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Wpf

- [CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Wpf.WindowDpiExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c6a407d507bc.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.AppCommandFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c03fcbd884b5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.InputOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9c1bc93f4010.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.InputOperations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a769aa9cb7ef.md) — 24 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.NativeInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1a6b9f812fcb.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.RawInputApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d435165faf94.md) — 20 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.RawInputDeviceChangeEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c8c661a343ac.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.RawInputDeviceInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3048e8faf071.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.RawInputDeviceMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/84403513f568.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.RawInputEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ed44fd1008b4.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.RawInputMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0ad80cf6193d.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllerBattery](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f6d712325d46.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllerBatteryLevel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a6457685559c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllerBatteryType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a4c8e4adc2bc.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllerButtons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/50a68954bad2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllers](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d8c500b5b4c3.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllerState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b265f898b0c1.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers.GameControllerStick](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f35139551b2a.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.AppCommand](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2c65fd4674b7.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.AppCommandSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/33358a9317b9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.ExtendedKeyFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/538cafa70e90.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.ExtendedMouseFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7a67129c5252.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.HidUsagePages](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0e9c19b60926.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.HidUsagesConsumer](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6f25d2c31a7e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.HidUsagesGeneric](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e7b390f1607c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.HookTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ec5b5d7b1a07.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.InputTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c3bf653443d7.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.KeyEventFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4b14a1c10646.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseButtons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aaae8649a743.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseButtonStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/61dc0c443949.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseEventFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c69c299f51db.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4b14d53d568a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.RawInputDataCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/91e2b62b7d36.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.RawInputDeviceFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/87ce9fd0f9b5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.RawInputDeviceInfoCommands](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f66f2b1e82d1.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.RawInputDevices](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/add68c6d4696.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.RawInputDeviceTypes](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b43863226566.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.RawKeyboardFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/30c480e9b456.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.UserActivityState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e7e0dd3bf17a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.VirtualKeyCode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1810ba78d5d2.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.HotKey](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e3d66e2a7471.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.HotKeyModifiers](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3d79dc6557e6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.HotKeys](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a4f357c6c26.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.IKeyboardHookEventHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cfb67567e8eb.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyboardHandlerExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/12c9af82ed8a.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyboardHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1b111112e33d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyboardHookEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0efe4adfeda9.md) — 30 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyboardHookExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4072fdea3a1a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyboardInputGenerator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/570373e9d6a4.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyboardLayouts](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3b70dc4e90da.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyCombinationHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ca178d42481e.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyHelper](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/654af6dc4d60.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeyOrCombinationHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8e927ac0e440.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeySequenceHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b50778b88629.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.LockKeys](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/72d94b09495d.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.VirtualKeyCodeExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c70fc86868aa.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9f1436d26742.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c7f0cafa99f8.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseInputGenerator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4d743dc992ab.md) — 17 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PenButtons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1ca05b627d3b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerAction](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c25e35aa392c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerDeviceKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d2a71afffdb5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0cab8f8cec8e.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInputFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c5d790f6efa2.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs

- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.AppCommandInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0c2cc88df3c0.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.HardwareInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f71a16d2f03b.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.Input](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/206b79b935ba.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.InputUnion](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c54ef6644a83.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.KeyboardInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/43c0aedabca9.md) — 17 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.KeyboardLayout](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eb980e871153.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.KeyboardLowLevelHookStruct](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9291f1ff4fef.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.LastInputInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eb64fba03161.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.LockKeyState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f4071d04b00e.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.MouseInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a61dacb8c6e0.md) — 26 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.MouseLowLevelHookStruct](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c8d927bf6f19.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/962d05637871.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawHID](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/15c99f489457.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInput](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d2040535061d.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/22d159c9b813.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputDeviceInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7faaf8cc4275.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputDeviceInfoHID](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e777defc5756.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputDeviceInfoKeyboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ebbda0ae57e5.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputDeviceInfoMouse](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2e97c6bfb50a.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputDeviceList](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/27bbbd1fab66.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawInputHeader](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/297d14bb419d.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawKeyboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/77f29679b1a9.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.RawMouse](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bd7ee0c4dd5a.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle

- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ApplicationRestartManager](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0cbab8d99ebf.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.CrashDump](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e78872a255c6.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.CrashDumpKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/965923107677.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.EndSessionMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5651fdab1d63.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.InstanceActivation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/94626b0ffd6b.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1b3ad32da9ae.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.SingleInstance](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e0821e937b01.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.SingleInstanceScope](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/968553355d49.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.StartupRegistration](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/50a707fd515d.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.StartupState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d807a1c3d8be.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.Enums.ApplicationRestartFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d1609b9b5aef.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.Enums.EndSessionReasons](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/091cab8b9a2a.md) — 27 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Media

- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cf1456f9941f.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioDeviceChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a3057818b6fe.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioDeviceChangeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/69a4445ac89d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioDeviceKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ca26f437e162.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioDevices](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3af9ebf57339.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioDeviceStates](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3dc32100bdb0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioFormFactor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/84709fc7da32.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioRole](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b4eb39d30b10.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioSession](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/847048480d4b.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioSessionState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/03b30b5b11a9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/347a739b3699.md) — 17 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioVolume](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5576d8da29ae.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.WinMm](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b436329080b9.md) — 12 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Media.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.Enums.SoundSettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8ad1fe5519ba.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Media.Enums.SystemSounds](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a8dea39301f2.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Messaging

- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.MessageLoop](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fcb36746e826.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.MessageLoop.MessageProc](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dd5db9325eee.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.SessionChangeEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af7d9d3b47ae.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.SessionListenerScope](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/49facf2b82d3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.SharedMessageWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/51512b94fb1a.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WindowMessageInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6ed54e685b85.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WindowsMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ecd541e5914e.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WindowsSessionListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/78d384b36ef2.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WinProcFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/83e98fc7139a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WinProcHandler](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1debbd1583e7.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WinProcHandlerHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eed464a6e4de.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WinProcListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/15a762a322b3.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WinProcWindowsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9fc2c4a91afb.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Power

- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.DisplayPowerState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1dd7df1b60bb.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.EnergySaverMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d507367acb27.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerBroadcastListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bd1d55e2045e.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerManagementApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7c65f00d0989.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerRequest](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1843f5e636b2.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerRequestExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8fe7be8e21f9.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerSettingChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7984e347f481.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerSettingListener](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e8de01943b57.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.PowerSource](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2177a19b6da8.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.SystemStateApi](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/17e82683d24a.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.UserPresence](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/87735800d932.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.WaitableTimer](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e0cfdd7ec1aa.md) — 21 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums.ExitWindowsFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f8f598f8b22b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums.PowerBroadcastEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5d0dc7c112aa.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums.ThreadExecutionStateFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/72b817cde3fa.md) — 27 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Printing

- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrinterConditions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/de92cdab787a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrinterInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5bb361d58485.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrinterMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fa1ac2052218.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrintJobCommand](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bae325bf5a6b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrintJobConditions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/199c1383228e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrintJobInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f3fff691ef7e.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Printing.PrintQueueSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1c26bcf465c1.md) — 4 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Processes

- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.CommandLineArguments](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5b14f993eb85.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessCommand](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/08d109fd7134.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/32dc1eaeaf53.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevationKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ef87441aad68.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevationState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/40e4e9056ef7.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessIntegrityLevel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d4ff2bff0883.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessJob](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/40e8d99b21f2.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessJobEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a7cd6e151a97.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessJobEventKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c7cbfe92e67a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessJobLimits](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9ab4ae160114.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessJobStatistics](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/78fb2038a395.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/17c6f2d9f488.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessMessageKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3baa4a60f247.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eae91d694ce3.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2802f7b773e6.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLauncher](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/92d7d4a85ba2.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af51dc2ce08a.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0d88515b9d63.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Security

- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dd3f4fd6759a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPersistence](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aa97012ae438.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dc4cbb39d31f.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/423ea0acc1bc.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1486b5ea1d9f.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialStore](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/22246e651744.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.SecurityCenter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/64d6d2a979ae.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.SecurityCenterStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/03b5005851d2.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.SecurityHealth](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a5c18704c035.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6abfb3710ade.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations.ApplicationAssociations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d82ae374c891.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations.FileAssociation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e01f7fa9c391.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations.FileAssociations](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0afdeb6b2653.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations.FileTypeAssociation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/29b8499499ff.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations.UriSchemeAssociation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0150a36ac773.md) — 6 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialog](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f050e584353e.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2352d6f92955.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6ef7c64f3fbd.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af6e8e0fec6b.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileSaveDialogBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/345175dcc950.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FolderPickerBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c0d0069e1d9d.md) — 6 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ExistingFiles](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9c4122e9e874.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.FileSystemChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5ba5e1d62ba0.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.FileSystemChangeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7df6f0750c70.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.FileSystemMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/64d67383b41c.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.FileSystemMonitorOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7d998204243f.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.KnownFolder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/81fdd24564f4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.KnownFolderOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6be42f343541.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.KnownFolderPaths](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/774d1d0cfa88.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.RecycleBin](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c158e02a7431.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.RecycleBinEmptyOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/506b58ad7d41.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.RecycleBinInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cfa39866e277.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7e0f2170c42d.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellChangeKinds](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c67b59accc17.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellChangeMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2e9e1680b1c8.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/309168768966.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileAction](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2812778cf2e4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileItemResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/27be8e480bb9.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dcd66b3ebfdb.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ce1f631b3b25.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationProgress](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7ef77426e1a8.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationProgressKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/07c3a0135ba5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8ad6abb30029.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileProperties](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/065403ee71fa.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellShortcut](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d210b0b56094.md) — 20 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.BitmapIconExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/28efb5befbdb.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.CapturedCursor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9f45c2e15358.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.CursorHelper](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8887ce04c5fd.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2f0db3447dd0.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af657bcff9a1.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.IconExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6ce189e5a59b.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.IconFileWriter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/91836a046b02.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.IconHelper](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fd73ddd1c6ae.md) — 26 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.IconStreamExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1b02c181b844.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.NativeIconMethods](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c75d146bb0be.md) — 16 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.CopyImageFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2a6fbdf51df9.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.DrawIconExFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e98c4ef4e249.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.FolderIconType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1ca56c0e7a9b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.IconMetricSize](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1e98429e903f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.IconSize](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2fcc1ab82ba1.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.ImageType](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6b81269f1f7e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums.LoadImageFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/62d277bb8386.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs.GrpIconDir](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ad4267fa5043.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs.GrpIconDirEntry](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/496555cc0a99.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs.IconDir](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/51da61d45e42.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs.IconDirEntry](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c8157e313cbd.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs.IconInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0e0026d6c95d.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs.IconInfoEx](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8aaec6105676.md) — 18 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationBalloon](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3d7322caad60.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationBalloonIcon](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fb7f1ee1d262.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationIcon](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/59f4640c07f9.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationIconEvent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9569ed6f3760.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationIconEventKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a1ebd7256f71.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e2fcdbf03c9a.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ee8be4fca4ac.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/39c72444d5f6.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar

- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/49888a84e6e7.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dd462efaf4ba.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppUserModelId](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/99111697077d.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpList](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a45e35c1829e.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpListCategory](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f3d2fff4c470.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpListContent](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/196624299bce.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpListDocuments](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cfc425a0c33a.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpListItem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c9ce57564816.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.JumpListUpdate](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6b2d7371969d.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButton](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2c66bff39142.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButtonFormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/af94bd52c139.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButtonWindowsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/98ae9dbfd8e4.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/657adc80ea36.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarProgressExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/27812e41cdd3.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarProgressState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b44ee5c6cb31.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6f73a6297efa.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.ThumbnailButton](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d1de814845c2.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.WindowAppIdentity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/79027ee2fa62.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.WindowAttention](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc1d1172de6d.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.WindowFlashParts](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a251ae50fc9d.md) — 1 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Software

- [CP.ReactiveUI.Primitives.Windows.Desktop.Software.InstallationInformation](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/bb9577972ecc.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Software.SoftwareDetails](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/facfb0f1f98b.md) — 29 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring

- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.BrightnessDisplay](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/33eaa4fe75ae.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.BrightnessMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0b24d3ae4924.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.BrightnessPanel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9cda2188931a.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.BrightnessSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/870518ea5d2d.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.BrightnessSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0d31345b16d2.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.BrightnessTransport](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a87eb827f76e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f0452510d823.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ddb88f099754.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuSetInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/46cc2da85707.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologyMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ceeb96ce467f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologySnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ac648e4844de.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuUtilization](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/06f8abf6079b.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/df9a846a1fae.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogItem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/55363276ccb6.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6cd1a798882e.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogSeverity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5e420351cf3d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.GraphicsAdapter](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2bb419565cf7.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.GraphicsEngineSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1c6bcd7a5275.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.GraphicsMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e62b5e2cfd51.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.GraphicsSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c8e3fac10246.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareBaseboard](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/78b88670efab.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareBios](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/310aea3cc4f5.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareDisk](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/41513a1bac81.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareMachine](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/00bd952c0b9c.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareMemoryArray](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/943d40ee83a3.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareMemoryModule](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/499e8d958dbb.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2dcb615d8e86.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareOperatingSystem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/32487dccf3f2.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fc1ca8c15ce4.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePnpDevice](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/041806aed722.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareProcessor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7eec3c003d5c.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwareSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/aab40a1ff0f2.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.IThermalSensorProvider](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f2d854378cd5.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.LogicalProcessorSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d7889d1865f7.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MemoryMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e8522a311ee5.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MemorySample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a465f0a9eb04.md) — 17 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MonitoringOperationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/dfee4f5bd422.md) — 19 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MonitoringResult<T>](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5a7d1aa32461.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MonitoringSections](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5e263ff56fed.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MonitoringStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/cd15af85a04e.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkCategory](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/049a4fd8d6b7.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkConnectionsSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1d459ae4116d.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkConnectivity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ab71b29a7646.md) — 18 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkCostLevel](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d6f451087a82.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkInterfaceSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2d8dfbc2efd7.md) — 27 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/207c8ed4b2df.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkProfile](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c1aa72e73d95.md) — 14 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkProtocolStatistics](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/35659947a38a.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkReach](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5ad445a9fd4b.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2d5f4cd1d68d.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NetworkTcpConnection](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/884b5f4fb16c.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.NvidiaSensorProvider](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1a28f5b0bd6f.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PerformanceCounterMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/75e282d37b75.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PerformanceCounterQuery](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4352382459a3.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PerformanceCounterSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/18ff167cee0f.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerBatteryFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/469c7b617684.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerConnection](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/74bc703be61f.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/78809c107068.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerPlan](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/27a3b8116c02.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerPlans](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1e39b7893ba8.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1e609403c5ff.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.PowerSettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a17fa8273e5b.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessExit](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ed6bfb4f0483.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/40bf72f9a5ca.md) — 26 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessLifetimeChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2bda4647dce6.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessLifetimeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e8ee273967ff.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/40b12f0ea559.md) — 9 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8ac0ec4cbdaa.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ProcessTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3a73701fef83.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceControlResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/abc688eb4e68.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/620d08370219.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/add01a13d70e.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7f253375eedf.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceStartMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9a07194413c6.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c250bb720332.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4f6e126c13ea.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ServiceTarget](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3faa56d05e72.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/eebe60b3be99.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageDiskSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9442da77856c.md) — 11 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageDriveSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d4d988669aa4.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7ffbae2abd90.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d4a0f5f56949.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ea574e19efbf.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SystemMonitorBuilder](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b397292f92a4.md) — 23 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SystemSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3ce4fe1b5552.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ThermalMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8a5d20b3cc2f.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ThermalSensorSample](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ed04a7f7f50c.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.ThermalSnapshot](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3e3df4efa1cc.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsManagement](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5ea07c0192ce.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsManagementException](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/85418b6ffc42.md) — 5 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b5ac436775ff.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSessionState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b316b2a92a30.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSystem](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b995515601c3.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/89d1aef4420f.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessChangeKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3f17a1b22fcc.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessConnection](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/187fd74356aa.md) — 15 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessInterface](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/a5b71c9e852d.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessInterfaceState](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1b4f7944727d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessMonitoring](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/3be12928f69a.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessNetwork](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4ca3da14435f.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WirelessSecurity](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/2a70360773e2.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WmiQueryResult](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/fd7c53a6cc9a.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WmiQueryStatus](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6f65bd489142.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WmiRow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/57f1748508d9.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Terminal

- [CP.ReactiveUI.Primitives.Windows.Desktop.Terminal.ConsoleControl](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/93deb1dc336d.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Terminal.ConsoleControlKind](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6315a1aa0e54.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Terminal.ConsoleControlMessage](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/c07211583556.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Terminal.ConsoleWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ef7218ebcd90.md) — 2 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Windows

- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.BitmapExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/47d062ac404d.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.EnvironmentChangedEventArgs](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b4efbfcd9fc0.md) — 6 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.EnvironmentMonitor](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/d56bec0b0b37.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.FormsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/e2a81596fd7b.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.IInteropWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/b154fd9efc97.md) — 25 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindow](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7a076401f9aa.md) — 29 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindowExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/f9fd17d527c2.md) — 55 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindowFactory](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0c6f767a69bf.md) — 3 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindowObservationExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5fba84ae21f4.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindowPlacementExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/59a53dd58b0b.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindowQueryExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/4638b93c7b60.md) — 13 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.InteropWindowStateExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5af2503bd802.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SafeNativeWindowHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1f822191f93e.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SafeWinEventHookHandle](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/082c70f7c77d.md) — 2 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/8eeb0e8e50aa.md) — 12 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.VirtualDesktopExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9dbc91795954.md) — 4 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WindowScroller](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/5279081a13ea.md) — 22 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WindowsEnumerator](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9d317935b8aa.md) — 16 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WindowsExtensions](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/0dffca382eb4.md) — 10 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WindowsMove](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1fc51f6c18b4.md) — 7 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WindowsMoveBlockMode](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/9c1dca44a146.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WinEventHook](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/6252b0d5d6c1.md) — 8 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.WinEventInfo](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/1293277fd9dc.md) — 11 callable members.

### CP.ReactiveUI.Primitives.Windows.Desktop.Windows.Enums

- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.Enums.InteropWindowRetrieveSettings](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/7fa708fa8f48.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.Enums.WinEventHookFlags](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/ba24f3a0018c.md) — 1 callable members.
- [CP.ReactiveUI.Primitives.Windows.Desktop.Windows.Enums.WinEvents](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api/98905557e9ab.md) — 1 callable members.
<!-- END GENERATED API REFERENCE -->
