<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Citrix and WebBrowser

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

## Optional Integrations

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

### Citrix session events

Each subscription waits for WFAPI events on its own background thread and calls your code on that thread. The stream ends with an error when WFAPI fails or is not installed. WFAPI does not say which session an event belongs to. The events contain the time and the connection state of the current session, whose `SessionId` is always -1. The user name, domain name, client name, and client address of the event are null. Read them with `WinFrame`. Citrix documents that the wait gives inconsistent results for a WS VDA.

Dispose each subscription when it is no longer needed. Disposal asks WFAPI to release its waits, which can also wake other waiters. Marshal callbacks to the UI thread before updating controls. `PreviousState` is null until that subscription has observed a prior event; state queries can also fail and yield null.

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

```csharp
// events is an IObservable<CitrixLifecycleEvent> from your own integration.
ICitrixLifecycleEventSource source = new CitrixObservableLifecycleEventSource(events);
IDisposable windows = source.OnWindowCreated().Subscribe(
    window => Console.WriteLine(window.Timestamp),
    error => Console.WriteLine(error.Message));
IDisposable parsedFiles = source.OnICAFileParse().Subscribe(
    parsed => Console.WriteLine(parsed.Timestamp),
    error => Console.WriteLine(error.Message));
// Dispose windows and parsedFiles when your integration stops.
```

The source-specific filters also provide `OnConnect()`, `OnDisconnect()`, `OnLogin()`, `OnLogoff()`, and `OnSessionStateChange()`. They subscribe to the supplied source separately; sharing or replaying events is the source's responsibility.

### Citrix sessions of the client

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

Registration does not itself expose the messages as an observable: handle `WM_WTSSESSION_CHANGE` in the window's message procedure. Keep the registration alive while the window handle is valid and dispose it before that handle is destroyed or recreated. `ThisSession` and `AllSessions` select the Windows notification scope; a failed registration includes `LastError` and completes without owning a registration.

### Citrix Monitor telemetry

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

For example, configure polling and subscribe to any of the other streams:

```csharp
var options = new CitrixMonitorTelemetryOptions
{
    PollingInterval = TimeSpan.FromSeconds(30),
    PollImmediately = false,
    SessionsQuery = "$top=100",
    MachineResourceUtilizationEntity = CitrixMachineResourceUtilizationTelemetryEntity.ResourceUtilization,
    ApplicationFailureEntity = CitrixApplicationFailureTelemetryEntity.ApplicationFaults
};
var configured = new CitrixMonitorTelemetry(
    new DelegateCitrixMonitorTelemetryTransport(
        (request, cancellationToken) => http.GetStringAsync(monitor.CreateRequestUri(request), cancellationToken)),
    options);
IDisposable utilization = configured.MachineResourceUtilizations.Subscribe(
    snapshot => Console.WriteLine($"{snapshot.ObservedAt}: {snapshot.Entity}"),
    error => Console.WriteLine(error.Message));
IDisposable failures = configured.ConnectionFailureLogs.Subscribe(
    snapshot => Console.WriteLine(snapshot.Json),
    error => Console.WriteLine(error.Message));
IDisposable applicationFailures = configured.ApplicationFailureLogs.Subscribe(
    snapshot => Console.WriteLine(snapshot.Json),
    error => Console.WriteLine(error.Message));
// Dispose each subscription when polling should stop; dispose http after all subscriptions stop.
```

Options are copied when the telemetry object is constructed. `PollImmediately = false` delays the first request by one interval. The default entities are `ResourceUtilizationSummary` and `ApplicationErrors`; the example chooses their alternatives. Each stream has its own query option and each subscription polls independently. Snapshots carry raw JSON, the request name, entity and query, and the observation time; parsing and pagination belong to the application or transport.

### Citrix virtual channels

You supply an `ICitrixVirtualDriverAdapter` over the Citrix Virtual Channel SDK. `DriverWrite` and `VdRegisterFeature` are names of this library. Your adapter maps them to the functions of the SDK. A channel name has at most seven ASCII characters. `DriverOpen(...)` reports one `CitrixVirtualChannelSession` on a thread-pool thread. Check `IsOpen`: a refused channel is reported as a session that is not open. The session belongs to you. Dispose it to close the channel. Disposing the subscription does not close a session that you have received.

```csharp
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;
using ReactiveUI.Primitives;

// "driver" is your ICitrixVirtualDriverAdapter.
IDisposable opening = CitrixVirtualChannelIpc.DriverOpen(driver, new CitrixVirtualChannelOpenRequest("MYCHAN")).Subscribe(
    session =>
    {
        if (!session.IsOpen)
        {
            Console.WriteLine($"The channel is not open: {session.OpenResult.Status}");
            session.Dispose();
            return;
        }

        // Transfer ownership to application code that coordinates shutdown with this callback.
        UseChannel(session);
    },
    error => Console.WriteLine(error.Message));

```

Inside your channel owner, subscribe to its filtered streams and retain their subscriptions for disposal. `DriverWrite` and `VdRegisterFeature` are asynchronous one-result observables; retain their subscriptions until completion or cancellation. For example, with an open `session` and the same `driver`:

```csharp
IDisposable incoming = session.IncomingData.Subscribe(
    data => Console.WriteLine($"Received {data.CopyPayload().Length} bytes"),
    error => Console.WriteLine(error.Message));
IDisposable events = session.Events.Subscribe(
    item => Console.WriteLine($"{item.Kind}: {item.Status}"),
    error => Console.WriteLine(error.Message));
IDisposable write = CitrixVirtualChannelIpc.DriverWrite(
    driver, new CitrixVirtualChannelWriteRequest(session.Channel, new byte[] { 1, 2, 3 }))
    .Subscribe(result => Console.WriteLine(result.Status), error => Console.WriteLine(error.Message));
IDisposable feature = CitrixVirtualChannelIpc.VdRegisterFeature(
    driver, new CitrixVirtualChannelFeature("example", new Version(1, 0)))
    .Subscribe(result => Console.WriteLine(result.Status), error => Console.WriteLine(error.Message));
// At shutdown, dispose the subscriptions and then session after in-flight operations are coordinated.
```

`ObserveIncomingData` and `ObserveEvents` can also observe all channels or filter by handle. The adapter supplies those streams and controls their callback threads. `session.Close()` returns the close status and can be retried if closing fails; `Dispose()` attempts to close an open session. `DriverClose` is a separate low-level operation, so avoid closing the same channel independently while its session owns it. Coordinate completion of `DriverOpen` with shutdown: its callback runs on a thread-pool thread and may race with UI teardown.

### WebBrowser control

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
