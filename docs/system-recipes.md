<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Processes and system services

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Processes](#processes)
- [Windows system monitoring and Task Manager applications](#windows-system-monitoring-and-task-manager-applications)
- [Audio, Networks And Wi-Fi](#audio-networks-and-wi-fi)
- [Services, Event Logs, Sessions, Credentials, And Printers](#services-event-logs-sessions-credentials-and-printers)
- [Software Inventory](#software-inventory)

## Processes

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

The [process guide](processes.md) describes the results of a launch, input and limits of a command, process jobs with their events, and the levels of rights.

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

- Each category of a snapshot is a `MonitoringResult<T>`. Check `IsAvailable` before you use `Value`. `Status` and `Error` tell why a value is missing. A category that fails does not affect the others. A category that reads WMI is available also when its query failed, see [Failed WMI queries](windows-system-monitoring.md#failed-wmi-queries).
- Each subscriber has its own sampler and rate history. Samples are read on the thread pool and never overlap. The interval starts when the previous sample was delivered.
- Rates, such as the CPU load, need two samples. They are missing in the first snapshot.
- The hardware inventory is read every five minutes, and thermal zones and services every thirty seconds. `RefreshHardwareEvery` and `RefreshThermalsEvery` change the first two.
- An exception in your observer is unhandled and ends the process, so catch it there.

The same namespace has streams for [one service, event logs, and sessions](#services-event-logs-sessions-credentials-and-printers), for the [internet access, networks, and Wi-Fi](#audio-networks-and-wi-fi), for the [free space of a folder](shell-recipes.md#files-and-shell), and for the [start and end of processes](#processes).

Each category can also be read alone, for example with `MemoryMonitoring.Capture()` or `CpuMonitoring.Observe(interval)`. `CpuTopologyMonitoring.Capture()` returns the CPU sets of Windows 10 and later: processor group, logical processor, core, cache and NUMA indices, efficiency class, and parking state. On older systems its status is `Unavailable`.

The [monitoring guide](windows-system-monitoring.md) describes all categories, the commands for processes, services, power plans, and brightness, WMI access, performance counters, sensor providers, and the limits of the hardware information. The [WPF Task Manager example](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/src/CP.ReactiveUI.Primitives.Windows.Example.TaskManager/README.md) shows per-core graphs, memory history, a sortable process table, hardware, GPU, network and disk views, and power plan selection.

## Audio, Networks And Wi-Fi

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

The [audio and network guide](audio-and-networks.md) describes the devices and their roles, the sound of single applications, the cost of a connection, and the location permission that a Wi-Fi scan needs.

## Services, Event Logs, Sessions, Credentials, And Printers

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

The [system and security guide](system-and-security.md) describes the filters of event logs, the values of a session, the safe use of secrets, the Security Center, and print jobs.

## Software Inventory

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Software`

`InstallationInformation.InstalledSoftware()` reads the uninstall entries of the registry and returns a `SoftwareDetails` for each entry.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Software;

foreach (SoftwareDetails software in InstallationInformation.InstalledSoftware().OrderBy(entry => entry.DisplayName))
{
    Console.WriteLine($"{software.DisplayName} {software.DisplayVersion} ({software.Publisher})");
}
```

The method returns the 64-bit and 32-bit programs of the computer and the programs of the current user. A program that is registered in several places is returned once for each. The registry is read while you enumerate the result. An entry that cannot be read is skipped and [logged](observables.md#logging). `DisplayName` is the name of the registry key when the entry has no name.
