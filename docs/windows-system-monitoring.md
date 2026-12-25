<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Windows system monitoring

The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` reads the state of the computer, once or periodically, and controls processes, services, power plans, and display brightness. The `.Reactive` package has the same API in `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring`.

- [Monitor several categories together](#monitor-several-categories-together)
- [Monitor one category](#monitor-one-category)
- [Subscriptions, threads, and errors](#subscriptions-threads-and-errors)
- [Control processes, services, and power plans](#control-processes-services-and-power-plans)
- [Display brightness](#display-brightness)
- [Network changes](#network-changes)
- [WMI queries and events](#wmi-queries-and-events)
- [Performance counters](#performance-counters)
- [Sensors](#sensors)
- [Limits](#limits)

## Monitor several categories together

`WindowsSystem.Monitor()` returns a `SystemMonitorBuilder`. Select the categories and the intervals, then call `Observe()` for a stream or `Capture()` for one snapshot.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

IObservable<SystemSnapshot> snapshots = WindowsSystem.Monitor()
    .WithCpu()
    .WithMemory()
    .WithProcesses()
    .WithNetwork()
    .WithHardware()
    .WithThermals()
    .Every(TimeSpan.FromSeconds(1))
    .RefreshHardwareEvery(TimeSpan.FromMinutes(10))
    .RefreshThermalsEvery(TimeSpan.FromSeconds(5))
    .Observe();

using IDisposable subscription = snapshots.Subscribe(
    snapshot =>
    {
        if (snapshot.Cpu.IsAvailable)
        {
            // TotalPercent is null in the first snapshot, because a rate needs two readings.
            Console.WriteLine($"CPU: {snapshot.Cpu.Value.Total.TotalPercent:F0} %");
        }
        else
        {
            Console.WriteLine($"CPU: {snapshot.Cpu.Status} {snapshot.Cpu.Error}");
        }
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

Disposing the subscription stops the monitoring, so a console application waits before it ends. A desktop application keeps the subscription in a field and disposes it when the window closes.

| Member | Purpose |
| --- | --- |
| `WithCpu()`, `WithMemory()`, `WithProcesses()`, `WithNetwork()`, `WithStorage()`, `WithGraphics()`, `WithPower()`, `WithHardware()`, `WithThermals()`, `WithServices()` | Add a category. |
| `WithAll()`, `WithSections(...)`, `WithoutSections(...)` | Add all categories, or add or remove several. |
| `WithProcesses(processId)` | Read only one process. A later `WithProcesses()` selects all processes again. |
| `WithExtendedProcessIdentity()` | Also read the parent process and the command line of each process. This runs a WMI query for each snapshot. |
| `WithThermals(factory)` | Add the readings of a [sensor provider](#sensors). |
| `Every(interval)` | Set the time between two snapshots. The default is one second. |
| `RefreshHardwareEvery(interval)` | Set how often the hardware inventory is read. The default is five minutes. |
| `RefreshThermalsEvery(interval)` | Set how often the sensors are read. The default is thirty seconds. |

The builder is immutable: each call returns a new builder. Services are read every thirty seconds, and the list of GPU adapters every five minutes.

Each category of a `SystemSnapshot` is a `MonitoringResult<T>`:

- `Status` is `NotRequested`, `Available`, `Unavailable`, `AccessDenied`, or `Failed`, and `IsAvailable` tells whether it is `Available`.
- `Value` is the result, and `Error` is the reason why there is none.
- `CapturedAt` is the time of the reading. It is older than the snapshot when a slow category is reused.

A category that fails does not stop the others.

## Monitor one category

Each class has a `Capture()` method that reads once and an `Observe(interval)` method that reads periodically, except where the table says otherwise.

| Class | Information |
| --- | --- |
| `CpuMonitoring` | Load of the computer and of each logical processor, and the processor frequency. |
| `CpuTopologyMonitoring` | Processor group, core, cache, NUMA node, efficiency class, and parking state of each logical processor. Only `Capture()`. Needs Windows 10. |
| `MemoryMonitoring` | Physical memory, commit charge, cache, kernel pools, and the number of processes, threads, and handles. |
| `ProcessMonitoring` | Identity, memory, CPU load, threads, handles, and I/O of all processes or of one process. |
| `NetworkMonitoring` | Addresses, traffic, throughput, and errors of each network interface. `CaptureConnections()` reads the TCP connections, the TCP and UDP listeners, and the protocol statistics. |
| `StorageMonitoring` | Capacity and free space of the drives; activity, throughput, and latency of the physical disks. |
| `GraphicsMonitoring` | GPU adapters, engine load, and GPU memory. |
| `HardwareMonitoring` | Computer, operating system, BIOS, baseboard, processors, memory modules, disks, and Plug and Play devices. It runs ten WMI queries, so use an interval of minutes. |
| `ThermalMonitoring` | ACPI thermal zones, and the readings of an optional [sensor provider](#sensors). |
| `PowerMonitoring` | Power source, battery charge and remaining time, battery saver, and the active power plan. |
| `BrightnessMonitoring` | Brightness of internal and external displays. |
| `ServiceMonitoring` | Name, state, start mode, account, executable, process id, and exit codes of the Windows services. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

PowerSample power = PowerMonitoring.Capture();
Console.WriteLine($"{power.Connection}, battery: {power.BatteryChargePercent} %");

using IDisposable busyProcesses = ProcessMonitoring.Observe(TimeSpan.FromSeconds(2)).Subscribe(
    snapshot =>
    {
        foreach (ProcessInfo process in snapshot.Processes.Where(process => process.CpuUsagePercent > 10))
        {
            Console.WriteLine($"{process.Name}: {process.CpuUsagePercent:F0} %");
        }
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

These streams of the same namespace report single changes. Other guides describe them:

| Information | Members | Guide |
| --- | --- | --- |
| The status of one service, without polling | `ServiceMonitoring.GetStatus(name)`, `ObserveStatus(name)` | [Status of one service](system-and-security.md#status-of-one-service) |
| The events of an event log | `EventLogMonitoring` | [Event logs](system-and-security.md#event-logs) |
| The users and sessions of the computer | `SessionMonitoring` | [Windows sessions](system-and-security.md#windows-sessions) |
| The internet access and its cost, and the connected networks | `NetworkMonitoring.ObserveConnectivity()`, `ObserveNetworks()` | [Internet access](audio-and-networks.md#internet-access), [Connected networks](audio-and-networks.md#connected-networks) |
| Wi-Fi adapters and networks | `WirelessMonitoring` | [Wi-Fi adapters and networks](audio-and-networks.md#wi-fi-adapters-and-networks) |
| The free space for one folder | `StorageMonitoring.CaptureSpace(directory)`, `ObserveSpace(...)`, `ObserveLowSpace(...)` | [Free space of a folder](files-and-shell.md#free-space-of-a-folder) |
| The start and end of processes | `ProcessMonitoring.ObserveExit(processId)`, `ObserveLifetime(interval)` | [Observe the start and end of processes](processes.md#observe-the-start-and-end-of-processes) |

A property is `null` when Windows does not supply the value. The CPU load, throughput, and other rates are calculated from two readings, so they are `null` in the first sample of a stream and after a single `Capture()`. Use a stream, or a [`PerformanceCounterQuery`](#performance-counters) that you keep, when you need them.

The snapshot for a process id that is not running has an empty `Processes` list. `ProcessInfo.Errors` lists the values that could not be read, for example because access was denied or the process ended.

## Subscriptions, threads, and errors

- Nothing is read before you subscribe. Each subscription has its own samples and its own rate history.
- The first sample is read at once. The interval starts again when a sample was delivered, so two readings never overlap. An interval shorter than one millisecond throws an `ArgumentOutOfRangeException`.
- Samples are read and delivered on a thread pool thread. Move to your UI thread before you update controls, as shown in [Threads](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/README.md#threads).
- An exception while reading a single category ends its stream with `OnError`. In a `SystemSnapshot` it becomes the `Status` and `Error` of that category, and the stream continues.
- An exception that your own `OnNext` throws is not caught. It is unhandled on the sampling thread and ends the process, so catch it in your observer.
- `Dispose()` does not wait for a reading that is still running. You can call it on the UI thread and inside `OnNext`. The result of that reading is discarded.

## Control processes, services, and power plans

These commands change the system when you call them. Monitoring only reads.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;

// processId is the id of a running process, and planId is the Id of one of PowerPlans.GetPlans().
ProcessTarget.ForId(processId)
    .WithPriority(System.Diagnostics.ProcessPriorityClass.BelowNormal);

PowerPlan.ForId(planId)
    .WithAcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState, 80)
    .Activate();

ServiceControlResult result = ServiceTarget.ForName("MyService").Start();
if (!result.IsAccepted)
{
    // Error is null when the service returned a code.
    Console.WriteLine(result.Error ?? $"The request was rejected with code {result.NativeCode}.");
}
```

**Processes.** `ProcessTarget.ForId(id)` identifies the process by its id and its creation time. It throws an `ArgumentException` when no process has this id. `WithPriority`, `WithAffinity`, `CloseMainWindow`, and `Terminate` throw an `ArgumentException` when the process has ended, and an `InvalidOperationException` when another process uses its id.

**Services.** `Start`, `Stop`, `Pause`, `Resume`, and `WithStartMode` return a `ServiceControlResult` and don't throw when the request fails. `IsAccepted` is `true` when the service control manager accepted the request, which can be before the service reached the new state. Follow the state with [`ServiceMonitoring.ObserveStatus(name)`](system-and-security.md#status-of-one-service). A rejected request has a `NativeCode`, and a request that could not be sent has an `Error`. A call waits up to 40 seconds. Most services need an elevated process.

**Power plans.** `PowerPlans.GetPlans()` and `GetActive()` return the plans, and `PowerPlans.SetActive(id)` or `PowerPlan.Activate()` switches to one. `WithAcValue` and `WithDcValue` store a setting for external power and for the battery at once. `ReadAcValue` and `ReadDcValue` read it. `PowerSettings` contains the ids of common settings. Failures are thrown as a `Win32Exception`.

Each command also has a deferred form, such as `PriorityOperation`, `StartOperation`, or `ActivateOperation`. It returns a [`WindowsOperation`](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/README.md#fluent-operations-and-observable-results) that runs when you call `Capture()` or subscribe:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

var start = ServiceTarget.ForName("MyService").StartOperation()
    .Select(result => result.IsAccepted);

using IDisposable subscription = start.Observe().Subscribe(
    accepted => Console.WriteLine($"Accepted: {accepted}"),
    error => Console.Error.WriteLine(error.Message));
```

## Display brightness

Internal panels use a percentage. External monitors use DDC/CI and their own range of values.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;

foreach (BrightnessSample display in BrightnessMonitoring.GetDisplays())
{
    Console.WriteLine($"{display.Description}: {display.Current} ({display.Minimum} to {display.Maximum}) {display.Error}");

    // Only an internal panel is controlled through WMI. Its Id selects it.
    if (display.Transport == BrightnessTransport.Wmi)
    {
        BrightnessPanel.ForDisplay(display.Id).SetBrightness(50);
    }
}
```

`BrightnessPanel.SetBrightness` accepts 0 to 100 and throws:

- an `ArgumentOutOfRangeException` for a higher value,
- an `InvalidOperationException` when the display has no brightness control,
- an `UnauthorizedAccessException` when access is denied,
- a `WindowsManagementException` or a `Win32Exception` when the driver rejects the request.

For an external monitor, call `BrightnessDisplay.OpenForMonitor(monitorHandle)` with an `HMONITOR`. It returns a `BrightnessDisplay` for each physical monitor. `Capture()` reads the current value and the range, and `SetBrightness(value)` throws an `ArgumentOutOfRangeException` for a value outside it. Dispose every returned object.

## Network changes

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using IDisposable addresses = NetworkMonitoring.ObserveAddressChanges().Subscribe(
    snapshot => Console.WriteLine($"{snapshot.Interfaces.Count} interfaces"));

using IDisposable availability = NetworkMonitoring.ObserveAvailabilityChanges().Subscribe(
    available => Console.WriteLine(available ? "Online" : "Offline"));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

Both streams emit only when something changes, without a first value. All subscribers of a stream share one Windows notification. An address change is skipped when Windows cannot read the interfaces at that moment, for example while an adapter is being removed.

`ObserveAvailabilityChanges()` tells whether any network is connected, also one without internet access. To know whether the computer reaches the internet, and what the connection costs, use [`NetworkMonitoring.ObserveConnectivity()`](audio-and-networks.md#internet-access).

## WMI queries and events

`WindowsManagement` reads any WMI class of this computer. It works in trimmed and Native AOT applications.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

WmiQueryResult printers = WindowsManagement.Query(@"root\cimv2", "SELECT Name FROM Win32_Printer");
if (printers.Status != WmiQueryStatus.Available)
{
    Console.WriteLine($"{printers.Status}: {printers.Error}");
}

foreach (WmiRow printer in printers.Rows)
{
    if (printer.TryGet("Name", out string name))
    {
        Console.WriteLine(name);
    }
}

// This event class needs an elevated process.
using IDisposable processStarts = WindowsManagement
    .ObserveChanges(@"root\cimv2", "SELECT * FROM Win32_ProcessStartTrace")
    .Subscribe(
        row => Console.WriteLine(row.Properties["ProcessName"]),
        error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

To observe the start and end of processes without an elevated process, use [`ProcessMonitoring.ObserveLifetime(interval)`](processes.md#observe-the-start-and-end-of-processes).

- The namespace is `root` or one below it. Another namespace or an empty query throws an `ArgumentException`.
- `Query` waits up to ten seconds for the rows. An overload takes another timeout, of at most five minutes. A failure or timeout is reported in `Status` and `Error`; the rows that arrived before it stay in `Rows`.
- `TryGet<T>` returns `false` when the property is missing or has another type.
- `ObserveChanges` delivers the events in order on its own thread. `Subscribe` returns when WMI has accepted or rejected the query. A rejected query or a lost provider reaches `OnError` as a `WindowsManagementException`, or as an `UnauthorizedAccessException` when access is denied. The registration is released within about a quarter of a second after you dispose the subscription.
- `WindowsManagementException.HResult` is the native error code, and `Status` describes it with the same values as a query result.

## Performance counters

Read any Windows performance counter by its English path, in every display language of Windows. `*` selects all instances.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using PerformanceCounterQuery query = new(new[]
{
    @"\Processor Information(*)\% Processor Time",
    @"\Memory\Available Bytes",
});

query.Capture();
await Task.Delay(TimeSpan.FromSeconds(1));

foreach (PerformanceCounterSample sample in query.Capture())
{
    Console.WriteLine($"{sample.CounterPath} {sample.InstanceName}: {sample.Value}");
}

using IDisposable gpuEngines = PerformanceCounterMonitoring.Observe(
    new[] { @"\GPU Engine(*)\Utilization Percentage" },
    TimeSpan.FromSeconds(1)).Subscribe(
        samples => Console.WriteLine($"GPU: {samples.Sum(sample => sample.Value ?? 0):F0} %"),
        error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- A rate, such as `% Processor Time`, needs two calls of `Capture()` on the same query. Its `Value` is `null` in the first one, which does not mean zero.
- A counter that cannot be read has a `null` value and the native error in `Status`. Values are valid when `Status` is 0 or 1.
- The counters are opened by the first `Capture()` or by the subscription. An empty list of paths throws an `ArgumentException`.
- Which counters exist depends on the Windows version, the drivers, and the installed products.

Microsoft describes the [status codes](https://learn.microsoft.com/windows/win32/perfctrs/pdh-error-codes) and the [syntax of a counter path](https://learn.microsoft.com/windows/win32/perfctrs/specifying-a-counter-path).

## Sensors

Windows itself supplies only ACPI thermal zones. They describe zones of the firmware, not the temperature of a CPU core. Other sensors need an `IThermalSensorProvider`. `NvidiaSensorProvider` is included and reads the temperature, power, clocks, fan speed, load, and memory of NVIDIA GPUs.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;

// Subscribe to the stream as in the first sample. The readings are in SystemSnapshot.Thermals.
IObservable<SystemSnapshot> sensors = WindowsSystem.Monitor()
    .WithCpu().WithMemory().WithGraphics()
    .WithThermals(static () => new NvidiaSensorProvider())
    .RefreshThermalsEvery(TimeSpan.FromSeconds(5))
    .Observe();
```

- The factory is called for each subscription, and the provider is disposed with the subscription when it implements `IDisposable`. A provider that you pass to `ThermalMonitoring.Capture(provider)` or `Observe(interval, provider)` stays yours to dispose.
- `NvidiaSensorProvider` uses the `nvml.dll` that the NVIDIA driver installs in System32. It installs nothing and changes no settings. Power is in watts, and the fan speed is a percentage. A reading that the GPU or the driver does not support has a `null` value and a `Status`.
- To add another vendor, implement `IThermalSensorProvider.Capture()` and return a `ThermalSensorSample` for each reading.

## Limits

- Windows has no general API for core temperatures, fan speeds, voltages, the SMART health of NVMe drives, or overclocking.
- WMI reports the memory of a GPU with more than 4 GB incorrectly. Use the memory counters of `GraphicsSnapshot`.
- The GPU counters identify an adapter by its LUID, and WMI by its device id. Don't match them by their order.
- GPU counters need a driver that supports them.
- Brightness control of an external monitor depends on the monitor, the cable, and its DDC/CI support.
