<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Getting started

[Feature guide](README.md) · [API reference](api-reference-generated.md)

Use these Windows libraries to read system state, observe changes, and work with desktop APIs from .NET. Choose the package that matches your reactive stack, then try the console example below.

- [Install](#install)
- [Quick start](#quick-start)
- [Reactive Package Variant](#reactive-package-variant)

## Install

First set your project's target framework as described in [Requirements](#requirements). Then run one of these commands in the project directory, or install the corresponding package with Visual Studio's NuGet Package Manager.

For most applications, install the standard desktop package:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

If your application uses System.Reactive (`Unit`, `IScheduler`, and the `System.Reactive.Linq` operators), install the `.Reactive` desktop package instead:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows.Reactive
```

| Package | Use when | Main namespaces |
| --- | --- | --- |
| [`CP.ReactiveUI.Primitives.Windows`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows) | You need desktop features: clipboard, windows, displays, DPI, theme, accessibility, input, hot keys, devices, notifications, taskbar, dialogs, icons, files, shell, processes, audio, networks, power, lifecycle, multimedia, credentials, printers, messages, or system monitoring. Installs Core. | `CP.ReactiveUI.Primitives.Windows.Desktop` |
| [`CP.ReactiveUI.Primitives.Windows.Reactive`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Reactive) | You want the same desktop features for System.Reactive. Installs Core. | `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop` |
| [`CP.ReactiveUI.Primitives.Windows.Core`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Core) | You only need native value types, safe handles, COM contracts, registry monitoring, GDI, Kernel32, Shell32, or User32 helpers. | `CP.ReactiveUI.Primitives.Windows.Native`, `CP.ReactiveUI.Primitives.Windows.Interop` |
| [`CP.ReactiveUI.Primitives.Windows.Integrations`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Integrations) | You need the optional Citrix WFAPI helpers or the legacy WinForms `WebBrowser` integration. Installs Core. | `CP.ReactiveUI.Primitives.Windows.Integrations` |

Choose one desktop package per project. Both include Core as a dependency; add Integrations separately if you need its features. See [Reactive Package Variant](#reactive-package-variant) for the namespace and type differences.

### Requirements

- Windows. Some features need a newer version, and their descriptions name it.
- One of the target frameworks `net47`, `net471`, `net472`, `net48`, `net481`, `net10.0-windows`, or `net11.0-windows`.
- On .NET 10 and later, the [.NET Desktop Runtime](https://dotnet.microsoft.com/download/dotnet), because some features accept WPF and Windows Forms types. A self-contained or Native AOT application includes what it needs.

Set the target framework before you add the package. `dotnet new console` creates a project without `-windows`, such as `net10.0`. NuGet installs the package into that project, and into a project for .NET 8 or 9, with only the warning NU1701. The project then gets the assemblies for .NET Framework, which can fail when the application runs.

For example, a console application or service can use these project settings. A WPF or Windows Forms application also sets `UseWPF` or `UseWindowsForms` as usual.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

After setting the framework, run the appropriate install command above. The command adds a package reference with the selected version to your project. For .NET Framework, set `TargetFramework` to a value such as `net48` and add `<LangVersion>latest</LangVersion>`, because the examples use current C#. Two examples use methods that .NET Framework does not have: `File.ReadAllTextAsync`, and `HttpClient.GetStringAsync` with a cancellation token.

### Windows Forms With ReactiveUI

`ReactiveUI.WinForms` 28.1.0 and `ReactiveUI.WinForms.Reactive` 28.1.0 were built for version 10 of `ReactiveUI.Primitives`. The packages on this page need version 11.2.0 or later. A project with both compiles, but `this.WhenActivated(...)` in a form or a control throws a `TypeLoadException` for the type `KeepSignal<T>`. This happens on .NET Framework and on .NET 10 and later. Do not go back to version 10 of `ReactiveUI.Primitives`, because the packages on this page need version 11.

Only `WhenActivated` of a view is affected. Bindings, commands, and `WhenAnyValue` work. `ReactiveUI.WPF` is not affected.

Use one of these ways:

- Do the work of `WhenActivated` yourself. Create the bindings in `OnHandleCreated`, and dispose them in `OnHandleDestroyed`. When the view model has its own `WhenActivated` block, call `ViewModel.Activator.Activate()` in `OnHandleCreated`, and dispose the result in `OnHandleDestroyed`. The bindings then also stay active while the form is hidden. `WhenActivated` ends them when the form is hidden and creates them again when it is shown. The [Windows Forms example](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/src/CP.ReactiveUI.Primitives.Windows.Example.FormsExample/OperationsCenterForm.cs) connects its bindings this way.
- Keep `WhenActivated`, and register your own `IActivationForViewFetcher` when your application starts. Return a number above 10 from `GetAffinityForView` for your controls, so that ReactiveUI takes your class. Return a stream from `GetActivationForView` that reports `true` in the event `HandleCreated`, the value of `Visible` in the event `VisibleChanged`, and `false` in the event `HandleDestroyed`. Report a value only when it is different from the last one.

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

`using ReactiveUI.Primitives;` provides the `Subscribe` overloads that take delegates, and operators such as `Where` and `Select`. Every observable sample in these guides needs it. With the `.Reactive` package, import `System` and `System.Reactive.Linq` in its place.

The other samples in the feature guides are parts of a program:

- They need implicit usings, as in the project file above. With nullable reference types turned on, some of them give warnings.
- A console application must keep running while it observes something. Wait with `Console.ReadLine()` as above. Hooks and WinEvents need a [message loop](input-recipes.md#keyboard-and-mouse-hooks) in its place.
- `myForm` is a Windows Forms `Form` of your application, and `myWindow` is a WPF `Window`.
- When a sample stores a subscription in a variable without `using`, dispose it when you do not need it any more.

Each feature has its own namespace below `CP.ReactiveUI.Primitives.Windows.Desktop`:

| Feature | Namespace suffix |
| --- | --- |
| [Clipboard](messages-and-clipboard.md#clipboard) | `.Clipboard` |
| [Devices and raw input](input-recipes.md#devices-and-raw-input) | `.Devices`, `.Input` |
| [Keyboard and mouse hooks](input-recipes.md#keyboard-and-mouse-hooks) | `.Input.Keyboard`, `.Input.Mouse`, `.Input.Enums` |
| [Hot keys, touch, pen, and controllers](input-recipes.md#hot-keys-touch-pen-and-controllers) | `.Input`, `.Input.Keyboard`, `.Input.Pointers`, `.Input.Controllers` |
| [Display and DPI](window-recipes.md#display-and-dpi) | `.Display`, `.Display.Dpi` |
| [Theme and accessibility](window-recipes.md#appearance-and-accessibility) | `.Appearance` |
| [Windows and WinEvents](window-recipes.md#desktop-windows) | `.Windows` |
| [WPF windows and Windows Forms forms](window-recipes.md#shell-dialog-window-and-ui-framework-extensions) | `.Windows` |
| [Window messages and sessions](messages-and-clipboard.md#messaging-and-session-state) | `.Messaging` |
| [Notification icon](desktop-recipes.md#notifications-and-app-bars) | `.Shell.Notifications` |
| [Window attention and app bars](desktop-recipes.md#notifications-and-app-bars) | `.Shell.Taskbar` |
| [Taskbar and jump lists](desktop-recipes.md#taskbar-and-jump-lists) | `.Shell.Taskbar` |
| [Dialogs](shell-recipes.md#shell-dialogs) | `.Shell.Dialogs` |
| [Icons and cursors](shell-recipes.md#icons-cursors-and-shell-images) | `.Shell.Icons` |
| [Files and shell](shell-recipes.md#files-and-shell) | `.Shell.Files`, `.Shell.Associations` |
| [Processes](system-recipes.md#processes) | `.Processes` |
| [Power, timers, and multimedia](power-and-recovery.md#power-timers-and-multimedia) | `.Power`, `.Media` |
| [Audio](system-recipes.md#audio-networks-and-wi-fi) | `.Media` |
| [Restart and end session](power-and-recovery.md#application-restart-and-end-session) | `.Lifecycle` |
| [Single instance, start at sign-in, and crash dumps](power-and-recovery.md#application-lifecycle-and-console) | `.Lifecycle` |
| [Console](power-and-recovery.md#application-lifecycle-and-console) | `.Terminal` |
| [System monitoring](system-recipes.md#windows-system-monitoring-and-task-manager-applications) | `.SystemMonitoring` |
| [Networks and Wi-Fi](system-recipes.md#audio-networks-and-wi-fi) | `.SystemMonitoring` |
| [Services, event logs, and sessions](system-recipes.md#services-event-logs-sessions-credentials-and-printers) | `.SystemMonitoring` |
| [Credentials and Security Center](system-recipes.md#services-event-logs-sessions-credentials-and-printers) | `.Security` |
| [Printers](system-recipes.md#services-event-logs-sessions-credentials-and-printers) | `.Printing` |
| [Store apps](window-recipes.md#store-app-visibility) | `.Apps` |
| [Desktop composition](window-recipes.md#desktop-composition) | `.Composition` |
| [Installed software](system-recipes.md#software-inventory) | `.Software` |

Enumerations and structures are often one level deeper, in `.Enums` and `.Structs`. Values that several features use, such as `NativeRect`, are in the namespaces of the [Core package](core.md#core-native-primitives). The Citrix and `WebBrowser` helpers are in the [Integrations package](integrations.md#optional-integrations).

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
