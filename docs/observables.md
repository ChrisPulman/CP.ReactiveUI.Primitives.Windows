<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Subscriptions, threading and logging

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Reactive Conventions](#reactive-conventions)
- [Lifecycle, Threading, And Errors](#lifecycle-threading-and-errors)
- [Logging](#logging)
- [Fluent operations and observable results](#fluent-operations-and-observable-results)
- [Native AOT And Trimming](#native-aot-and-trimming)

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

[Optional Integrations](integrations.md#optional-integrations) names the threads of the Citrix streams.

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
| 2500 | Warning | The connection of a later start of a [single-instance application](power-and-recovery.md#application-lifecycle-and-console) failed. |
| 2510 | Error | A crash dump could not be written, or an old one could not be deleted. |
| 3000 | Warning | `WinFrame.IsAvailable` returned `false`, because the Citrix API could not be used. This is normal on a computer without Citrix. |
| 3100 | Warning | A folder that `FileSystemMonitor` watches is no longer available. The monitor tries again. |
| 3300 | Debug | A connected network was left out of the list, because Windows could not describe it. This is normal when the network was removed at that moment. |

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

## Native AOT And Trimming

On .NET 10 and later all packages are marked as AOT compatible. Turn on Native AOT in your application project:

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
