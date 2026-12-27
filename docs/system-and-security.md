<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Services, event logs, sessions, credentials and printers

The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` observes single services, event logs, and the Windows sessions of the computer. The listener for all sessions is in `CP.ReactiveUI.Primitives.Windows.Desktop.Messaging`. Credentials and Windows Security Center are in `CP.ReactiveUI.Primitives.Windows.Desktop.Security`, and printers are in `CP.ReactiveUI.Primitives.Windows.Desktop.Printing`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Choose a NuGet package](#choose-a-nuget-package)
- [Status of one service](#status-of-one-service)
- [Event logs](#event-logs)
- [Windows sessions](#windows-sessions)
- [Session events of all users](#session-events-of-all-users)
- [Stored credentials](#stored-credentials)
- [Credential dialog](#credential-dialog)
- [Windows Security Center](#windows-security-center)
- [Printers and print jobs](#printers-and-print-jobs)
- [Threads](#threads)
- [Errors](#errors)
- [Limits](#limits)

The features of this guide need no window and no message loop of your own. Except the [credential dialog](#credential-dialog), they also work in services and in console applications.

## Choose a NuGet package

Install the desktop package in your Windows application:

```powershell
dotnet add package CP.ReactiveUI.Primitives.Windows
```

The examples use this package and `using ReactiveUI.Primitives;` for delegate subscriptions. For an application that uses System.Reactive, install `CP.ReactiveUI.Primitives.Windows.Reactive` instead, change the feature namespaces from `.Windows.Desktop` to `.Windows.Reactive.Desktop`, and replace `using ReactiveUI.Primitives;` with `using System;` and `using System.Reactive.Linq;`. Choose one desktop package per project. See [Install](getting-started.md#install) for target frameworks and application project settings.

Dispose subscriptions when their owning view or service stops. Console examples wait for Enter to keep monitoring active. Notifications can arrive on background threads; dispatch updates to your application's UI thread before changing controls. Account-specific APIs use the identity of the running process: a Windows service sees its own credentials and printer connections.

## Status of one service

`ServiceMonitoring.GetStatus(...)` reads the status of one service, and `ObserveStatus(...)` reports each change. Use them when your application depends on a service. `GetStatus` is much faster than `ServiceMonitoring.Capture()`, which reads the whole list of services.

| API | Purpose |
| --- | --- |
| `ServiceMonitoring.GetStatus(serviceName)` | Read the status of one service. The result is `null` when the service is not installed. |
| `ServiceMonitoring.ObserveStatus(serviceName)` | Observe the status without polling. The stream starts with the current status. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

if (ServiceMonitoring.GetStatus("Spooler") is not { } current)
{
    Console.WriteLine("The service is not installed.");
    return;
}

Console.WriteLine($"State: {current.State}");
using IDisposable subscription = ServiceMonitoring.ObserveStatus("Spooler").Subscribe(
    status => Console.WriteLine($"{status.State}, process {status.ProcessId}"),
    error => Console.Error.WriteLine(error.Message),
    () => Console.WriteLine("The service was deleted."));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

| Property of `ServiceStatus` | Meaning |
| --- | --- |
| `ServiceName` | The key name of the service. |
| `State` | A `ServiceState`: `Stopped`, `StartPending`, `StopPending`, `Running`, `ContinuePending`, `PausePending`, `Paused`, or `Unknown`. |
| `ProcessId` | The process that hosts the service, or `null` while it has none. |
| `CanStop`, `CanPauseAndContinue` | The requests that the service accepts at the moment. |
| `ExitCode` | The error with which the service stopped or failed to start, or 0. |
| `IsServiceSpecificExitCode` | The service defines the meaning of `ExitCode`. Otherwise it is a Windows error code. |

- Pass the key name of the service, for example `Spooler`, and not its display name.
- `ObserveStatus` ends with a `Win32Exception` with the error 1060 when the service is not installed. It completes when the service is deleted.
- `ObserveStatus` needs Windows 8 or Windows Server 2012. On an earlier version it ends with a `PlatformNotSupportedException`. Use `ServiceMonitoring.Observe(interval)` there.
- A state that lasts only a moment, for example `StartPending`, can be missed. Equal values in a row are delivered once.
- A standard user can read most services. A service that does not allow it gives a `Win32Exception` with the error 5.
- To start, stop, or configure a service, see [Control processes, services, and power plans](windows-system-monitoring.md#control-processes-services-and-power-plans).

## Event logs

`EventLogMonitoring` reads and observes the event logs of Windows. Each event has a bookmark, which is its position in the log. Store the bookmark after successfully handling an event to resume after that position when your application restarts.

| API | Purpose |
| --- | --- |
| `EventLogMonitoring.Read(filter, maximumCount)` | Read existing events, newest first. |
| `EventLogMonitoring.Observe(filter)` | Observe the events that are written after the subscription. |
| `EventLogMonitoring.ObserveAfter(filter, bookmark)` | Deliver the events after a stored position, oldest first, and then the new events. |
| `EventLogFilter.ForSeverity(logName, leastSevere)` | Select events of a severity and everything that is more severe. |
| `EventLogFilter.ForProvider(logName, providerName)` | Select the events of one provider. |
| `new EventLogFilter(logName)`, `new EventLogFilter(logName, query)` | Select all events of a log, or the events of your own query. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

EventLogFilter errors = EventLogFilter.ForSeverity("Application", EventLogSeverity.Error);
foreach (EventLogItem item in EventLogMonitoring.Read(errors, maximumCount: 10))
{
    Console.WriteLine($"{item.TimeCreated:g} {item.ProviderName}: {item.Message}");
}

// Continue after the last event that the previous run of the application handled.
string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contoso", "Monitor");
Directory.CreateDirectory(directory);
string path = Path.Combine(directory, "application.bookmark");
string? bookmark = File.Exists(path) ? File.ReadAllText(path) : null;
using IDisposable subscription = EventLogMonitoring.ObserveAfter(errors, bookmark).Subscribe(
    item =>
    {
        Console.WriteLine($"{item.ProviderName} {item.EventId}: {item.Message}");
        File.WriteAllText(path, item.Bookmark);
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

### Read and observe

- With `null` as the bookmark, `ObserveAfter` starts with the oldest event of the log.
- The bookmark can come from an event of another filter. When its event no longer exists, for example because the log was cleared, the stream continues with the next event. A text that is not a bookmark ends the stream with an error.
- Resume cannot recover events that Windows has cleared or overwritten. Handling an event and saving its bookmark are separate operations: a crash between them can replay the event. Make durable processing safe to repeat, and protect the bookmark file from partial writes when persisting it in production.
- Both streams deliver one event at a time and end only with an error. New events that arrive faster than your observer handles them wait in memory.
- `Read` works on the calling thread. `maximumCount` must be positive.
- The text of an event can take milliseconds. Set `IncludesMessages` to `false` when you do not need it, for example `errors with { IncludesMessages = false }`.
- Only Admin and Operational logs can be observed. Windows has no subscription for Analytic and Debug logs.

### Filters

- `EventLogSeverity` is `Critical`, `Error`, `Warning`, `Information`, or `Verbose`. The value `None` belongs to events without a level or with a level that the provider defined. Event Viewer shows an event without a level as information.
- `ForSeverity` with `Information` or `Verbose` also selects the events without a level. It throws an `ArgumentOutOfRangeException` for `None`.
- `LogName` is the name of the log, for example `Application`, `System`, or `Microsoft-Windows-PrintService/Operational`.
- `Query` is an XPath expression, for example `new EventLogFilter("System", "*[System[EventID=7036]]")`. Windows supports a part of XPath 1.0, and an expression can have about 20 terms.
- `Query` can also be a structured XML query, which you need for more terms or for several logs. Such a query names its own logs, and Windows then ignores `LogName`.
- `ForSeverity` and `ForProvider` check their arguments. The constructors do not: Windows checks the log and the query when you read or subscribe.

### Properties of an event

An `EventLogItem` is a copy that holds no native resources.

| Property | Meaning |
| --- | --- |
| `EventId`, `ProviderName` | The number of the event, and the provider that defines it. |
| `Severity`, `TimeCreated` | The severity and the time. |
| `Message` | The text, or `null` when you did not request it or this computer has no text for the event. |
| `Properties` | The values that the provider attached to the event. |
| `LogName`, `RecordId`, `MachineName` | The log, the number of the record in the log, and the computer. |
| `ProcessId`, `ThreadId`, `UserSid` | The process, the thread, and the user of the event, or `null`. |
| `Bookmark` | The position of the event. Pass it to `ObserveAfter`. |

## Windows sessions

`SessionMonitoring` shows who uses the computer and how. Use it to stop animations in a Remote Desktop session, to pause work while the session is locked, or to list the users of a terminal server.

| API | Purpose |
| --- | --- |
| `SessionMonitoring.GetSessions()`, `ObserveSessions()` | Read or observe all sessions of the computer. |
| `SessionMonitoring.GetCurrentSession()`, `ObserveCurrentSession()` | Read or observe the session of this process: sign-in, lock, unlock, and local and remote connections. |
| `SessionMonitoring.CurrentSessionId` | The id of the session of this process. Services run in session 0. |
| `SessionMonitoring.ConsoleSessionId` | The id of the session at the physical screen, or `null` while there is none. |
| `SessionMonitoring.IsRemoteSession` | Whether this process runs in a Remote Desktop session. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

foreach (WindowsSession session in SessionMonitoring.GetSessions())
{
    Console.WriteLine($"{session.SessionId} {session.State} {session.DomainName}\\{session.UserName}");
}

using IDisposable remote = SessionMonitoring.ObserveCurrentSession()
    .Select(session => session.IsRemote == true)
    .DistinctUntilChanged()
    .Subscribe(
        isRemote => Console.WriteLine(isRemote ? "Reduce animations." : "Use all effects."),
        error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

| Property of `WindowsSession` | Meaning |
| --- | --- |
| `SessionId`, `Name` | The id, and the name, for example `Console` or `RDP-Tcp#0`. |
| `State` | A `WindowsSessionState`, see below. |
| `UserName`, `DomainName` | The signed-in user, and the domain or computer of the user. |
| `IsRemote`, `IsLocked` | Whether the session uses a remote protocol, and whether it is locked. |
| `LogonTime`, `ConnectTime`, `DisconnectTime` | When the user signed in, and when a client last connected and disconnected. |
| `LastInputTime` | When the user last used the keyboard or the mouse. |
| `ClientName`, `ClientAddress`, `ClientWidth`, `ClientHeight` | The computer from which the user connected, its address, and the size of its display in pixels. They have a value only in a remote session. |

- `WindowsSessionState` is `Active` (signed in and connected), `Connected` (connected, but nobody signed in), `Disconnected` (signed in, but not connected), `ConnectQuery` (a client is connecting), `Shadow` (shows another session), `Idle` (waits for a client), `Listening` (a listener for new connections, not a session of a user), `Reset` (is being reset), `Down` (failed), or `Initializing` (is starting).
- The list contains session 0 of the services and the listeners. Only an entry with a `UserName` belongs to a person.
- A property is `null` when Windows has no value for it or does not tell it. This is usual for the details of other users, because they need the permission "Query Information". A standard user can list all sessions.
- `ClientAddress` is the address that the client reported, often a private one. Do not use it to identify or authenticate a user.
- The streams start with the current state, and equal states in a row are delivered once. A change of `LastInputTime` alone does not cause a new value. Call `GetCurrentSession()` to read it.
- `IsRemoteSession` can change while your application runs, because a user can continue the same session from another computer. Use `ObserveCurrentSession()` to follow it.
- When another user signs in with fast user switching, the state of the session becomes `Disconnected`, and `IsLocked` does not become `true`.
- `GetCurrentSession()` returns `null` when Windows does not list the session, and `ObserveCurrentSession()` then completes.

## Session events of all users

`SessionMonitoring` tells you the state of the sessions. `WindowsSessionListener` tells you each single event, for example lock and unlock. By default it reports the events of the session of this process. Pass a `SessionListenerScope` to get the events of all sessions, for example in a service.

| API | Purpose |
| --- | --- |
| `new WindowsSessionListener()` | Report the events of the session of this process, like `SessionListenerScope.CurrentSession`. |
| `new WindowsSessionListener(SessionListenerScope.AllSessions)` | Report the events of all sessions. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using ReactiveUI.Primitives;

using WindowsSessionListener listener = new(SessionListenerScope.AllSessions);

using IDisposable logons = listener.ObserveSessionLogonChanges().Subscribe(
    session => Console.WriteLine($"{session.EventType} for session {session.SessionId}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- Listeners with different scopes can run at the same time. Each one reports only the sessions of its own scope.
- With `SessionListenerScope.AllSessions`, `SharedMessageWindow` gets `WM_WTSSESSION_CHANGE` for all sessions until the last `WindowsSessionListener` of the process ends. Compare `LParam`, which is the session id, when you read this message yourself.
- The linked guide describes the other members of the listener in [Messaging and session state](messages-and-clipboard.md#messaging-and-session-state).

## Stored credentials

`CredentialStore` keeps a password or a token of the current user in Windows Credential Manager, so your application does not have to store it in a file. Windows encrypts it for the user.

**Every program of the same user can read the stored credentials.** The store protects them from other users, not from other programs.

| API | Purpose |
| --- | --- |
| `CredentialStore.Write(credential)` | Store a `StoredCredential`. It replaces a credential with the same name and kind. |
| `CredentialStore.Read(targetName)`, `Read(targetName, kind)` | Read one credential. The result is `null` when it does not exist. |
| `CredentialStore.GetCredentials()`, `GetCredentials(filter)` | Read all credentials of the user, or those whose names start with a text. |
| `CredentialStore.Delete(targetName)`, `Delete(targetName, kind)` | Delete one credential. The result is `false` when it does not exist. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;

const string target = "Contoso.OrderClient/api";
CredentialStore.Write(new StoredCredential(target, "ada", "correct horse") { Comment = "Order service" });

if (CredentialStore.Read(target) is { } credential)
{
    Console.WriteLine($"Signing in as {credential.UserName}.");
    string password = credential.GetPassword();
    Console.WriteLine($"The password has {password.Length} characters.");
}

foreach (StoredCredential stored in CredentialStore.GetCredentials("Contoso.OrderClient/*"))
{
    Console.WriteLine($"{stored.TargetName}, written {stored.LastWritten:g}");
}

bool wasRemoved = CredentialStore.Delete(target);
```

### Names and values

- `TargetName` is the unique name. Start it with your company and product. Case is ignored.
- `UserName` and `Comment` can be `null`. `LastWritten` is `null` before the credential is stored.
- The secret is a password or an array of bytes, for example a token: `new StoredCredential(target, null, tokenBytes)`. The constructor copies the array. A password is stored as UTF-16, and `GetPassword()` reads the secret as UTF-16. Use `GetSecret()` for all other secrets.
- `Persistence` is a `CredentialPersistence` and tells how long Windows keeps the credential. `LocalMachine` is the default and keeps it on this computer until it is deleted. `Session` keeps it until the user signs out. `Enterprise` also stores it in the roaming profile of the user. Without such a profile it is the same as `LocalMachine`. Windows does not store a credential with `None`.
- `Kind` is a `CredentialKind`. The default is `Generic`, for credentials that only applications use. `DomainPassword` is a password that Windows sends to a server. You can write its secret, but you cannot read it: `GetSecret()` then returns an empty array. Windows does not store a credential with the kind `None`.
- The methods without a `kind` use `Generic`.
- `GetCredentials()` also returns the credentials of other programs, with their secrets. Prefer a filter. It is the start of the name, followed by `*`. The `Kind` of the credential of another program can be a number that `CredentialKind` does not name, for example for a certificate.

### Secrets in memory

- A `StoredCredential` keeps its secret in memory without encryption until the garbage collector frees the object. The memory can keep the content for some time after that. So read a credential only when you need it, and do not store the object.
- `GetSecret()` returns a copy of the bytes. Clear this array after use, for example with `Array.Clear`.
- You cannot clear the `string` that `GetPassword()` returns or that you pass to the constructor.
- `ToString()` returns the name and never the secret.

### Accounts

- Each Windows account has its own store. A service sees the credentials of its own account.
- An account without a loaded profile gets a `Win32Exception` with the error 1312.
- Windows does not report changes of credentials, so there is no stream.
- For larger data or for your own file, use the class `System.Security.Cryptography.ProtectedData` of .NET. It encrypts bytes for the user.

## Credential dialog

`CredentialPrompt` shows the dialog of Windows for a user name and a password. Your application gets the text that the user entered and decides what to do with it.

| API | Purpose |
| --- | --- |
| `CredentialPrompt.Show(options)` | Show the dialog and wait for the user. The result is `null` when the user cancels. |
| `CredentialPrompt.Show(options, ownerHandle)` | Show the dialog in front of your window. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;

CredentialPromptResult? result = CredentialPrompt.Show(new CredentialPromptOptions
{
    Caption = "Order service",
    Message = "Enter the account for the order service.",
    UserName = "ada",
    ShowsSaveOption = true,
});

if (result is { IsSaveSelected: true })
{
    CredentialStore.Write(new StoredCredential("Contoso.OrderClient/api", result.UserName, result.Password));
}
```

| Property of `CredentialPromptOptions` | Meaning |
| --- | --- |
| `Caption` | The title, up to 128 characters. Without it, Windows shows its own title. |
| `Message` | The text above the fields, up to 1024 characters. |
| `UserName` | The user name to show at the start. |
| `PreviousError` | The Windows error of the last sign-in, for example 1326 for a wrong user name or password. The dialog shows its text. |
| `ShowsSaveOption`, `IsSaveSelected` | Whether the dialog has the check box to remember the credentials, and whether it is selected at the start. |

- A `CredentialPromptResult` has the `UserName`, the `Password`, and `IsSaveSelected`. `DomainName` has a value only when Windows separated the domain from the user name. `IsSaveSelected` is `false` when you did not show the check box.
- The call blocks its thread until the user answers. The dialog runs its own message loop, so your thread needs none.
- In an application with windows, call `Show` on the UI thread and pass the handle of your window. The user cannot use that window while the dialog is open.
- Windows does not check the user name and the password, and does not store them. To ask again after a failed sign-in, set `PreviousError`. To remember them, use [`CredentialStore`](#stored-credentials).
- `Password` is a `string`, which cannot be cleared. It stays in memory until some time after its last use.
- The dialog offers no smart card and no Windows Hello, because they give no password.
- A service cannot show the dialog. The call then throws a `Win32Exception`.

## Windows Security Center

`SecurityCenter` reports whether the protection of the computer works, like the Windows Security application. Use it to warn a user before a sensitive operation.

| API | Purpose |
| --- | --- |
| `SecurityCenter.Capture()` | Read the current `SecurityCenterStatus`. |
| `SecurityCenter.Observe()` | Observe it. The stream starts with the current state. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;
using ReactiveUI.Primitives;

using IDisposable security = SecurityCenter.Observe().Subscribe(
    status =>
    {
        if (!status.IsAvailable)
        {
            Console.WriteLine("Windows Security Center does not answer.");
        }
        else if (status.Antivirus != SecurityHealth.Good || status.Firewall != SecurityHealth.Good)
        {
            Console.WriteLine($"Antivirus: {status.Antivirus}, firewall: {status.Firewall}");
        }
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- `SecurityCenterStatus` has the values `Firewall`, `Antivirus`, `AutomaticUpdates` (the settings of Windows Update), `InternetSettings` (the settings of the internet zone), and `UserAccountControl`. One value covers all products of a category together.
- `SecurityHealth` is `Good` (needs no attention), `NotMonitored` (Windows does not watch the category), `Poor` (the computer can be at risk), or `Snoozed` (the protection is paused). A value is `null` when Security Center gives no answer.
- Windows Server has no Security Center. There all values are `null` and `IsAvailable` is `false`. The stream delivers this one state and completes while `Subscribe` runs.
- On other editions, `IsAvailable` is also `false` for a short time after the start of Windows, until the service runs. The stream then delivers the state again.
- You need no administrator rights.

## Printers and print jobs

`PrinterMonitoring` lists the printers of the user and reports the progress of print jobs, for example to show "page 3 of 10" or "out of paper" in your application.

| API | Purpose |
| --- | --- |
| `PrinterMonitoring.GetPrinters()`, `ObservePrinters()` | Read or observe the list of printers and the default printer. |
| `PrinterMonitoring.GetDefaultPrinter()`, `SetDefaultPrinter(printerName)` | Read or change the default printer of the user. The name is `null` when there is none. |
| `PrinterMonitoring.GetQueue(printerName)`, `ObserveQueue(printerName)` | Read or observe the state of a printer and its print jobs. |
| `PrinterMonitoring.ControlJob(printerName, jobId, command)` | Pause, resume, restart, or delete a print job. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
using ReactiveUI.Primitives;

foreach (PrinterInfo printer in PrinterMonitoring.GetPrinters())
{
    Console.WriteLine($"{printer.Name}, default: {printer.IsDefault}, network: {printer.IsNetwork}");
}

if (PrinterMonitoring.GetDefaultPrinter() is { } name)
{
    using IDisposable queue = PrinterMonitoring.ObserveQueue(name).Subscribe(
        snapshot =>
        {
            Console.WriteLine($"{snapshot.PrinterName}: {snapshot.Conditions}");
            foreach (PrintJobInfo job in snapshot.Jobs)
            {
                Console.WriteLine($"{job.DocumentName}: page {job.PagesPrinted} of {job.TotalPages}, {job.StatusText ?? job.Conditions.ToString()}");
            }
        },
        error => Console.Error.WriteLine(error.Message));

    Console.WriteLine("Press Enter to stop.");
    Console.ReadLine();
}
```

### Lists and queues

- A `PrinterInfo` has the `Name`, `IsDefault`, and `IsNetwork`, which is `true` for a connection to a network printer. The name of such a printer starts with the name of its server.
- The methods that return a value can block for seconds, for example when a print server is offline. Do not call them on the UI thread. The streams do their work in the background.
- Both streams start with the current state, join fast changes, and deliver equal states in a row once. A finished job is missing in the next state.
- Each subscription to `ObserveQueue` has its own thread and its own registration at the print spooler. Share the stream when several observers need it.
- `ObservePrinters()` watches the print server of this computer and the default printer. A connection to a network printer that the user adds or removes can stay unnoticed until the next change.
- Windows can change the default printer back when the user turned on "Let Windows manage my default printer".

### State of a printer

A `PrintQueueSnapshot` has the `PrinterName`, the `Conditions`, `WorksOffline`, and the `Jobs` in the order of the queue.

- `WorksOffline` is `true` when "Use Printer Offline" is selected. Windows often shows a printer that is switched off only here.
- `Conditions` can contain several `PrinterConditions` at the same time, so test one with `HasFlag`. `None` means that the printer reports no condition and is ready.

| `PrinterConditions` | Group |
| --- | --- |
| `Printing`, `Processing`, `Busy`, `IoActive`, `Waiting`, `Initializing`, `WarmingUp`, `PowerSave` | The printer works, waits, or saves power. |
| `PaperOut`, `PaperJam`, `PaperProblem`, `ManualFeed`, `OutputBinFull` | Paper. `ManualFeed` waits for paper that the user feeds. |
| `TonerLow`, `NoToner` | Toner. |
| `UserIntervention`, `DoorOpen`, `Error`, `OutOfMemory`, `PagePunt` | The printer needs attention, or cannot print the current page (`PagePunt`). |
| `Paused`, `Offline`, `NotAvailable`, `PendingDeletion` | The printer does not print at the moment, or is being removed. |
| `ServerUnknown`, `ServerOffline`, `DriverUpdateNeeded` | The print server or the driver. |

### Print jobs

| Property of `PrintJobInfo` | Meaning |
| --- | --- |
| `JobId` | The id of the job in its queue. |
| `DocumentName`, `UserName`, `MachineName` | The document, and the user and the computer that printed it, or `null`. |
| `PagesPrinted`, `TotalPages` | The progress. The value 0 means that the number is not known. |
| `Conditions`, `StatusText` | The state of the job. A `StatusText` comes from the driver. When it is present, use it in place of `Conditions`. |
| `Position` | The position in the queue. The first job has 1. |
| `Submitted` | When the job was created, or `null`. |

- `PrintJobConditions` can also contain several values: `Paused`, `Error`, `Deleting`, `Deleted`, `Spooling` (the application still writes the job), `RenderingLocally`, `Printing`, `Printed`, `Complete` (the job was sent to the printer), `Retained` (the job stays in the queue after printing), `Restarted`, `Offline`, `PaperOut`, `UserIntervention`, and `Blocked` (the driver cannot print the job). `None` means that the job waits.

`ControlJob` sends a `PrintJobCommand` to one job:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Printing;

// Cancel your own jobs in the queue of the default printer.
if (PrinterMonitoring.GetDefaultPrinter() is { } printer)
{
    foreach (PrintJobInfo job in PrinterMonitoring.GetQueue(printer).Jobs.Where(job => job.UserName == Environment.UserName))
    {
        PrinterMonitoring.ControlJob(printer, job.JobId, PrintJobCommand.Delete);
    }
}
```

- The commands are `Pause`, `Resume`, `Restart`, and `Delete`. `Restart` prints the job again from the start, and Windows accepts it only for a job that was printing. `None` is not accepted.
- Users can control their own jobs. The jobs of other users need the permission to manage documents. Without it, the call throws a `Win32Exception` with the error 5.
- A job can end before your call. `ControlJob` then also throws a `Win32Exception`, so catch it.

## Threads

| Source | Thread of the observer |
| --- | --- |
| `ServiceMonitoring.ObserveStatus(...)`, `SessionMonitoring`, `PrinterMonitoring` | A thread pool thread, also for the first value, which arrives shortly after the subscription. |
| `EventLogMonitoring.Observe(...)` | A thread pool thread. There is no first value. |
| `EventLogMonitoring.ObserveAfter(...)` | A thread that belongs to the subscription for the stored events, and a thread pool thread for the new ones. |
| `SecurityCenter.Observe()` | A thread pool thread, also for the first value. Without a Security Center, the thread that subscribes. |
| `WindowsSessionListener` | The background thread of the shared message window. Return quickly, because a slow observer delays the other streams of this window. |

- Each subscription works on its own, except those of one `WindowsSessionListener`.
- An error can arrive on another thread than the values, also on the thread that subscribes.
- The methods run on the thread that calls them, and you can call them on every thread. `CredentialPrompt` belongs on the UI thread when it has an owner window.
- Use `ObserveOn` to continue on the UI thread, as shown in [Threads](observables.md#threads).

## Errors

A stream reports a failure through `OnError`, so pass an error handler to `Subscribe`. After an error, subscribe again.

| Situation | Result |
| --- | --- |
| A name is `null`, empty, or white space, a password or secret is `null`, or a provider name contains a double quote | `ArgumentException` |
| The service is not installed | `GetStatus` returns `null`. `ObserveStatus` ends with a `Win32Exception` with the error 1060. |
| The service does not allow you to read its status | `Win32Exception` with the error 5 |
| The event log does not exist | `EventLogNotFoundException` |
| The event log needs more rights, for example `Security` without an elevated process | `UnauthorizedAccessException` |
| The query of an event log filter is wrong | `EventLogException` |
| Remote Desktop Services do not run | The lists and streams of `SessionMonitoring` fail with a `Win32Exception`. |
| Windows rejects the registration of a `WindowsSessionListener` | `InvalidOperationException`. The `InnerException` is the `Win32Exception`. |
| A credential does not exist | `Read` returns `null`, and `Delete` returns `false`. |
| A credential value is too long, the filter of `GetCredentials` is not valid, or the account has no loaded profile (error 1312) | `Win32Exception` |
| The credential dialog cannot be shown, for example in a service | `Win32Exception` |
| The printer does not exist (error 1801), or the print spooler does not run (error 1722) | `Win32Exception`. The streams of `PrinterMonitoring` end with it. |
| The print job does not exist, or it belongs to another user (error 5) | `Win32Exception` |
| Windows does not know the new default printer, or a policy forbids the change | `Win32Exception` |
| A print job id or the `maximumCount` of `Read` is not positive, the severity of `ForSeverity` or the command of `ControlJob` is `None` or not defined, or the `SessionListenerScope` is not defined | `ArgumentOutOfRangeException` |

`EventLogNotFoundException` and `EventLogException` are in the namespace `System.Diagnostics.Eventing.Reader`.

When your own observer throws, only your subscription ends. The exception is [logged](observables.md#logging) with event id 2300 and passed to your `OnError` handler. Your handler does not get it when an operator such as `Where` or `Select` is between the stream and your observer. `ObserveSessionLockChanges()` and `ObserveSessionLogonChanges()` of `WindowsSessionListener` contain such an operator. See also [Exceptions in your observer](observables.md#exceptions-in-your-observer).

## Limits

- `ServiceMonitoring.ObserveStatus` needs Windows 8 or Windows Server 2012, and `SessionMonitoring` needs Windows 7 or Windows Server 2008 R2.
- A credential can have a secret of 2560 bytes, which are 1280 characters. Its name can have 32767 characters (337 for a `DomainPassword`), its user name 513, and its comment 256.
- When the first `WindowsSessionListener` for all sessions starts while another listener runs, a session event at that moment can be lost.
- Windows Server has no Security Center.
