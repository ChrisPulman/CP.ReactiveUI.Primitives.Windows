<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Power, timers, sound and recovery

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Power, Timers, And Multimedia](#power-timers-and-multimedia)
- [Application Restart And End Session](#application-restart-and-end-session)
- [Application Lifecycle And Console](#application-lifecycle-and-console)

## Power, Timers, And Multimedia

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Power`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Media`, which also has the types for [audio devices](system-recipes.md#audio-networks-and-wi-fi)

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

### Power commands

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

The [lifecycle guide](application-lifecycle.md#keep-the-computer-awake) describes power requests, and how to react to the display and to the presence of the user.

### Waitable timers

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

### Sounds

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

## Application Restart And End Session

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

## Application Lifecycle And Console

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

The [lifecycle guide](application-lifecycle.md) describes these features, how to bring the running instance to the front, how to keep the computer awake, and how to react to the display, the presence of the user, and changes of the time and the region.
