<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Application lifecycle, power and console

This guide describes how to run one instance of an application, start it at sign-in, write crash dumps, keep the computer awake, react to changes of the power, the display, the time, and the region, and work with a console. The namespaces are `CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle`, `.Desktop.Power`, `.Desktop.Windows`, and `.Desktop.Terminal`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Keep a single instance](#keep-a-single-instance)
- [Explain a shutdown refusal](#explain-a-shutdown-refusal)
- [Start at sign-in](#start-at-sign-in)
- [Write crash dumps](#write-crash-dumps)
- [Keep the computer awake](#keep-the-computer-awake)
- [React to power, display, and presence](#react-to-power-display-and-presence)
- [React to time and region changes](#react-to-time-and-region-changes)
- [Observe console signals](#observe-console-signals)
- [Give an application with windows a console](#give-an-application-with-windows-a-console)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

The samples need implicit usings, as described in the [Quick start](getting-started.md#quick-start). `using ReactiveUI.Primitives;` provides the `Subscribe` overloads that take delegates. With the `.Reactive` package, import `System` and `System.Reactive.Linq` instead.

Related guides cover [restart by Windows and end of the session](power-and-recovery.md#application-restart-and-end-session), [suspend, resume, and power commands](power-and-recovery.md#power-timers-and-multimedia).

## Keep a single instance

`SingleInstance` keeps one instance of an application running. A later start gives its arguments to the running instance and ends. Use it for an application with one main window or a notification icon.

| Member | Purpose |
| --- | --- |
| `SingleInstance.TryAcquire(applicationId, arguments, out instance)` | Become the first instance of the application, or forward the arguments to the instance that runs. It waits up to ten seconds for the running instance. |
| `SingleInstance.TryAcquire(applicationId, arguments, scope, timeout, out instance)` | The same, with your own `SingleInstanceScope` and waiting time. |
| `ObserveActivations()` | Observe the later starts, in the order in which they arrive. |
| `Dispose()` | Release the name, and complete the stream. |
| `SingleInstanceScope` | `Session` (the default) allows one instance for the user in each Windows session. `User` allows one instance in all sessions of the user, for example the console and Remote Desktop. |
| `InstanceActivation` | A later start, with its `Arguments`, `WorkingDirectory`, and `ProcessId`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using ReactiveUI.Primitives;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (!SingleInstance.TryAcquire("Contoso.Editor", args, out SingleInstance? instance))
        {
            return 0; // The running instance has the arguments.
        }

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

`TryAcquire` returns `true` when this process is the first instance. It returns `false` when the running instance has the arguments. `instance` is then `null`, and this process can end.

An application with windows shows its main window for each later start. A later start that the user just made allows the running instance to come to the front with `Activate()`. After any other start, Windows only flashes the window in the taskbar. Call `Activate()` on the UI thread:

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (SingleInstance.TryAcquire("Contoso.Editor", args, out SingleInstance? instance))
        {
            using (instance)
            {
                Application.Run(new MainForm(instance));
            }
        }
    }
}

internal sealed class MainForm : Form
{
    private readonly IDisposable _starts;

    public MainForm(SingleInstance instance) => _starts = instance.ObserveActivations()
        .ObserveOn(new SynchronizationContextSequencer(SynchronizationContext.Current!))
        .Subscribe(Show, error => Text = error.Message);

    protected override void Dispose(bool disposing)
    {
        _starts.Dispose();
        base.Dispose(disposing);
    }

    private void Show(InstanceActivation start)
    {
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Activate();
        Text = string.Join(" ", start.Arguments);
    }
}
```

With the `.Reactive` package, pass the context itself: `.ObserveOn(SynchronizationContext.Current!)`.

- Call `TryAcquire` at the start of `Main`, before the first window. It needs no message loop and no window.
- The name belongs to the user, so two users of a computer do not disturb each other. It has at most 128 characters and no slash, backslash, or control character. Upper and lower case are the same.
- Every process of the same user on this computer can send arguments, also one with fewer rights. Windows refuses processes on other computers. Treat `Arguments` and `WorkingDirectory` as untrusted input. Relative paths in the arguments refer to `WorkingDirectory`.
- A character that is not valid Unicode, which Windows allows in the name of a file, arrives as U+FFFD.
- The arguments and the working directory of one start can have up to 1 MiB together. Longer ones throw an `ArgumentException`.
- Up to 100 starts wait until you subscribe. When there are more, the oldest ones are dropped. `Dispose()` drops the ones that nobody received.
- An application that restarts itself, for example [as an administrator](processes.md#elevation), must dispose the `SingleInstance` first. Otherwise the new process only forwards its arguments and ends.
- `TryAcquire` throws a `TimeoutException` when the running instance does not answer in time, an `UnauthorizedAccessException` when another user holds the name, and a `Win32Exception` when Windows cannot create the connection for later starts.

## Explain a shutdown refusal

`ShutdownBlockReason` supplies the text Windows shows when a visible application refuses sign-out or shutdown because work is unfinished. It does not refuse shutdown by itself: answer the query through `ApplicationRestartManager.ObserveEndSessionMessages` as well.

| Member | Purpose |
| --- | --- |
| `ShutdownBlockReason.Create(windowHandle, reason)` | Set or replace the reason for a window. Dispose the returned object to remove that registration. |
| `ShutdownBlockReason.Query(windowHandle)` | Read the reason, or `null` when there is none or the query fails. |

Call this method on the thread that created your visible window. Both registrations last only while the save runs; the reason is removed on that same thread before the method returns.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using ReactiveUI.Primitives;

static void SaveDocument(IntPtr windowHandle, Action save)
{
    using IDisposable reason = ShutdownBlockReason.Create(windowHandle, "Saving a document.");
    using IDisposable shutdown = ApplicationRestartManager.ObserveEndSessionMessages(
            onQuerySession: _ => false)
        .Subscribe(
            message => Console.WriteLine($"Session message: {message.Msg}"),
            error => Console.Error.WriteLine(error.Message));
    save();
}
```

The query handler runs synchronously on the stream's message thread. Return promptly. A supplied `onQuerySession` callback answers the query itself, so that query is not also emitted to subscribers. An observer that answers queries must do so before returning; do not switch threads with `ObserveOn` before that observer. Windows can ignore a refusal, and the user can still force shutdown, so save recoverable state throughout the application's lifetime.

`Create` throws `Win32Exception` when Windows refuses the registration, and `ArgumentException` for an empty or whitespace reason. Remove the reason on the window's owning thread before destroying the window. Replacing the reason makes disposal of an older registration harmless. Disposal does not throw when Windows refuses removal, so using the owning thread matters.

## Start at sign-in

`StartupRegistration` starts an application when the current user signs in. It also reports when the user turns the entry off in Task Manager or in the Windows settings, so a check box in your settings shows the correct state.

| Member | Purpose |
| --- | --- |
| `StartupRegistration.ForCurrentUser(name)` | Select the entry with this `Name`. This changes nothing. |
| `Register(executablePath, arguments)` | Register a program, or replace its command line. |
| `Unregister()` | Remove the entry. Nothing happens when it does not exist. |
| `GetState()`, `ObserveState()` | Read the `StartupState` once, or observe the current state and each different one. |
| `GetCommandLine()` | Read the registered command line, or `null` when there is none. |
| `StartupRegistration.MaxCommandLineLength` | The longest command line, 260 characters. |
| `StartupState` | `NotRegistered`, `Enabled`, or `DisabledByUser`. |

```csharp
using System.Diagnostics;
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using ReactiveUI.Primitives;

StartupRegistration startup = StartupRegistration.ForCurrentUser("Contoso.Editor");

// Call this when the user selects the check box, not at each start:
using (Process process = Process.GetCurrentProcess())
{
    startup.Register(process.MainModule!.FileName, "--minimized");
}

IDisposable changes = startup.ObserveState().Subscribe(
    state => Console.WriteLine(state switch
    {
        StartupState.Enabled => "Starts when you sign in.",
        StartupState.DisabledByUser => "You turned this off in Task Manager.",
        _ => "Does not start when you sign in.",
    }),
    error => Console.Error.WriteLine(error.Message));

// When the user clears the check box:
startup.Unregister();
```

- It needs no administrator rights. It uses the registry key `Software\Microsoft\Windows\CurrentVersion\Run` of the user that runs the process. An elevated process with another account changes the entry of that account. `ObserveState()` creates this key when it does not exist.
- Choose a unique and stable name without a backslash. Task Manager shows it when the program file has no description.
- The program needs a full path. `Register` adds the quotation marks. A path that is not full throws an `ArgumentException`, and so does a command line that has more than 260 characters or contains a null character.
- `Register` writes nothing when the command line is the same. Microsoft advises that a program that Windows started from this key does not write to it.
- Only the user can turn an entry on again that the user turned off. `Register` and `Unregister` do not change this choice, so an entry that you register again is still turned off.
- Microsoft does not document where Windows stores the choice of the user. The library reads it from the key `Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run` and never writes to it. Content that it does not know counts as `Enabled`.
- Windows starts the programs in no fixed order, and does not start them in safe mode.
- An application in an MSIX package has its own copy of the registry key, which Windows does not use at sign-in. Declare a startup task (`windows.startupTask`) in its manifest instead.

## Write crash dumps

A crash dump shows what a process did when it failed. `CrashDump` writes one when an unhandled exception ends your application, or at any time. Visual Studio, WinDbg, and `dotnet-dump` open the files.

| Member | Purpose |
| --- | --- |
| `CrashDump.WriteOnUnhandledException(directory, kind, maximumFileCount)` | Write a dump when an unhandled exception ends this process, and keep only the newest dumps. Dispose the result to stop it. |
| `CrashDump.Write(path, kind)` | Write a dump of this process. |
| `CrashDump.Write(processId, path, kind)` | Write a dump of another process. Windows pauses that process during the call. |
| `CrashDumpKind` | How much memory the dump contains, see below. |

| Kind | Content |
| --- | --- |
| `Mini` | The threads with their stacks, the modules, and the handles. The file is small. |
| `Heap` | The writable memory as well, which includes the managed objects. This is enough for most problems. |
| `Full` | All memory. The file is as large as the memory of the process. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;

string directory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contoso", "Editor", "Dumps");

// Keeps the five newest dumps of this program. Leave out "using" in a program with "await", as described below.
using IDisposable crashDumps = CrashDump.WriteOnUnhandledException(directory, CrashDumpKind.Heap, 5);

// Also on request, for example from a menu item "Report a problem".
CrashDump.Write(Path.Combine(directory, "report.dmp"), CrashDumpKind.Mini);
```

- **A dump contains the memory of the process, so it can contain passwords and personal data.** The library writes the file and sends it nowhere. Ask the user before you send one.
- `Write` creates a missing directory and replaces an existing file. When Windows cannot write the dump, it deletes the incomplete file and throws a `Win32Exception`.
- Microsoft advises to write a dump from another process, because a damaged process can hang while it writes its own dump. `CrashDump.Write(processId, path, kind)` does this. Both processes need the same number of bits, and the other process must not have more rights than yours.
- Keep the object that `WriteOnUnhandledException` returns until the process ends. In an asynchronous `Main`, which includes top-level statements with `await`, store it in a variable without `using`. There, .NET disposes a `using` variable before it reports the exception as unhandled, so no dump is written.
- Windows writes one dump at a time, so the calls of a process wait for each other.
- After an unhandled exception, the process waits up to one minute for the dump and then ends as usual. It can take longer, because Windows stops all other threads of the process while it writes. A failure is [logged](#log-events) and does not change how the process ends.
- The file name has the name of the process, the time in UTC, and the process identifier, for example `Contoso.Editor-20260131-174500-1234.dmp`. Only files with this form count as dumps of the program and are deleted. Move a dump to another directory to keep it.
- A stack overflow and `Environment.FailFast` do not cause a dump.
- Windows Forms shows its own dialog for an exception on the UI thread. Call `Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException)` before the first window when you want a dump instead of the dialog.

## Keep the computer awake

`PowerRequest` keeps the computer awake while a task runs. It states a reason, which an administrator sees with `powercfg /requests`.

| Member | Purpose |
| --- | --- |
| `PowerRequest.KeepSystemAwake(reason)` | Keep the system from sleeping until you dispose the result. The display can turn off. |
| `PowerRequest.KeepDisplayOn(reason)` | Keep the system awake and the display on until you dispose the result. |
| `stream.KeepSystemAwake(reason)`, `stream.KeepDisplayOn(reason)` | Do the same during each subscription to a stream. These extension methods are in `PowerRequestExtensions`. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using ReactiveUI.Primitives;

internal static class Awake
{
    public static async Task CopyAsync(Stream source, Stream target)
    {
        using (PowerRequest.KeepSystemAwake("Copying files"))
        {
            await source.CopyToAsync(target);
        }
    }

    // The display stays on only while the video plays.
    public static IDisposable Play(IObservable<byte[]> frames, Action<byte[]> show) =>
        frames.KeepDisplayOn("Playing a video").Subscribe(show, error => Console.Error.WriteLine(error.Message));
}
```

- A request belongs to the returned object, not to a thread. You can dispose it on any thread, also after an `await`.
- Each request is independent, and the computer stays awake while one exists. Windows ends the requests of a process that ends.
- A request does not stop the user. The power button, the lid, and the Sleep command still work and end the request.
- A computer with Modern Standby that runs on battery ends the requests five minutes after the time at which the system would sleep.
- The stream methods start one request for each subscription. The request ends before your observer gets the end of the stream, and when you dispose the subscription.
- `PowerRequest` throws a `Win32Exception` when Windows refuses the request. The stream methods pass it to `OnError` and do not subscribe to the source.
- `KeepDisplayOn` is of no use in a service, because a service has no display.
- `SystemStateApi.PreventSleep()`, `PreventSystemSleep()`, and `AllowSleep()` do a similar job, but their state belongs to the thread that calls them. Do not use them around an `await`.

## React to power, display, and presence

Pause background work when nobody needs it: when the display is off, when the user is away, or when energy saver is on. `PowerSettingListener` reports these settings of Windows. The current values arrive first.

| Member | Purpose |
| --- | --- |
| `PowerSettingListener.Observe()` | Observe the power source, the battery percentage, and battery saver. |
| `PowerSettingListener.Observe(settings)` | Observe the settings that you select. |
| `PowerSettingChange` | One change, with its `Setting`, its native `Value`, and one property for each setting of the table below. |

| Setting of `PowerSettingListener` | Property of the change | Available |
| --- | --- | --- |
| `PowerSourceSetting` | `Source`: `Ac`, `Dc` (battery), or `ShortTerm` (such as a UPS) | All versions of Windows |
| `BatteryPercentageSetting` | `BatteryPercentage`: 0 to 100 | All versions of Windows |
| `BatterySaverSetting` | `IsBatterySaverEnabled` | Versions of Windows with battery saver |
| `EnergySaverSetting` | `EnergySaver`: `EnergySaverMode.Off`, `Standard`, or `HighSavings` | Windows 11, version 24H2, also without a battery |
| `SessionDisplaySetting` | `Display`: `DisplayPowerState.Off`, `On`, or `Dimmed` | Windows 8, applications of a user, not services |
| `ConsoleDisplaySetting` | `Display` | Windows 8, all processes |
| `SessionUserPresenceSetting` | `UserPresence`: `Present`, `NotPresent`, or `Inactive` | Windows 8, applications of a user, not services |
| `GlobalUserPresenceSetting` | `UserPresence`, for the users of all sessions together | Windows 8, only services |
| `LidSetting` | `IsLidOpen` | Computers with a lid |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using ReactiveUI.Primitives;

// Each change is about one setting, so keep the last value of both.
bool isDisplayOff = false;
bool isUserAway = false;

IDisposable display = PowerSettingListener.Observe(
        PowerSettingListener.SessionDisplaySetting,
        PowerSettingListener.SessionUserPresenceSetting)
    .Subscribe(
        change =>
        {
            isDisplayOff = change.Display is { } state ? state == DisplayPowerState.Off : isDisplayOff;
            isUserAway = change.UserPresence is { } presence ? presence != UserPresence.Present : isUserAway;
            Console.WriteLine(isDisplayOff || isUserAway ? "Pause the background work." : "Go on.");
        },
        error => Console.Error.WriteLine(error.Message));

IDisposable energySaver = PowerSettingListener.Observe(PowerSettingListener.EnergySaverSetting).Subscribe(
    change => Console.WriteLine($"Energy saver: {change.EnergySaver}"),
    error => Console.Error.WriteLine(error.Message));
```

- A change has a value only in the property of its own setting. The other properties are `null`. A property is also `null` for a value that the library does not know. `Value` always has the number of Windows.
- The same value can arrive more than once, for example when another part of your application starts to observe the same setting.
- Another setting with a `DWORD` value works too. Pass its GUID, and read `Setting` and `Value`. Microsoft lists the [power settings](https://learn.microsoft.com/windows/win32/power/power-setting-guids).
- The stream ends with a `Win32Exception` when Windows refuses a setting. An older version of Windows can refuse `EnergySaverSetting`, or never send a value for it, so observe it in a stream of its own.
- `Standard` asks you to save energy where the user hardly notices it, and `HighSavings` to save as much as possible.
- `UserPresence.Inactive` means that the user gave no input for some time. This time depends on the power plan, so it is not an idle timer. Use [`NativeInput.ObserveUserActivity`](input.md#user-activity) for a time of your own.
- An empty list of settings throws an `ArgumentException`.

## React to time and region changes

A clock, a calendar, and every view with dates or numbers must change when the user changes the time, the time zone, or the regional formats. .NET keeps the old time zone and formats in memory. These streams make .NET forget them first, so `TimeZoneInfo.Local`, `DateTime.Now`, and the culture of the user are correct when your observer runs.

| Member | Purpose |
| --- | --- |
| `EnvironmentMonitor.ObserveSystemTimeChanges()` | Observe changes of the clock and of the time zone. |
| `EnvironmentMonitor.ObserveRegionChanges()` | Observe changes of the regional formats. The value is the new `CultureInfo` of the user. |
| `SystemTimeChange` | A change of the time: the local time `Now`, the `TimeZoneId`, and `TimeZoneChanged`, which tells whether the time zone or its offset from UTC is different. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI.Primitives;

IDisposable time = EnvironmentMonitor.ObserveSystemTimeChanges().Subscribe(
    change => Console.WriteLine($"The time is {change.Now:t} in {change.TimeZoneId}. New time zone: {change.TimeZoneChanged}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable region = EnvironmentMonitor.ObserveRegionChanges().Subscribe(
    culture => Console.WriteLine($"Dates look like {DateTime.Now.ToString("d", culture)}"),
    error => Console.Error.WriteLine(error.Message));
```

- Both streams have no first value. Read `DateTimeOffset.Now` and `CultureInfo.CurrentCulture` for it.
- They need no message loop and no window of your application.
- For other changed settings, such as environment variables, use [`EnvironmentMonitor.EnvironmentChangeEvents`](window-recipes.md#desktop-windows).
- Windows can report one change more than once. The synchronization of the clock with the internet also counts as a change.
- Windows does not report the start and the end of daylight saving time. A clock must read the time again by itself.
- An application that sets `CultureInfo.DefaultThreadCurrentCulture` keeps its own culture, and `ObserveRegionChanges()` delivers that culture.
- A service does not get the changes of the settings that a user makes, because it runs in another session.

## Observe console signals

A console tool must save its work when the user presses Ctrl+C or closes the window. `ConsoleControl.ObserveSignals()` reports these signals, and your observer decides whether the process goes on.

| Member | Purpose |
| --- | --- |
| `ConsoleControl.ObserveSignals()` | Observe Ctrl+C, Ctrl+Break, and the end of the console window. |
| `ConsoleControlMessage` | One signal. `Kind` tells which one, and `Handled` takes your answer. |
| `ConsoleControlKind` | `CtrlC`, `CtrlBreak`, `Close`, `Logoff`, or `Shutdown`. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
using ReactiveUI.Primitives;

using ManualResetEventSlim stop = new();
using IDisposable signals = ConsoleControl.ObserveSignals().Subscribe(
    message =>
    {
        Console.WriteLine($"{message.Kind}: saving");
        SaveState();
        message.Handled = true; // Without this, Windows ends the process after Ctrl+C.
        stop.Set();
    },
    error => Console.Error.WriteLine(error.Message));

stop.Wait();

static void SaveState() => File.WriteAllText("state.txt", "saved");
```

| Signal | What happens after your observers return |
| --- | --- |
| `CtrlC`, `CtrlBreak` | The process goes on when one observer set `Handled`. Otherwise the next handler of the process gets the signal, and Windows ends the process when no handler took it. |
| `Close` | Windows ends the process, and at the latest after five seconds. `Handled` does not change this. |
| `Logoff`, `Shutdown` | Only services get these signals. `Logoff` can be about any user. |

- Set `Handled` before your observer returns. An operator that changes the thread, such as `ObserveOn`, answers too late. When one observer sets it, it stays set.
- Windows calls the handlers of the process one after another and starts with the one that was added last. When `Handled` is set, the handlers that were added before your first subscription do not get the signal. A handler that is added later, for example by `Console.CancelKeyPress` or by the generic host, gets the signal before your observer and can take it. So subscribe after the other handlers were added.
- Do not wait in your observer for a thread that ends the subscription. Windows can let that thread wait until your observer returns.
- A service gets `Logoff` and `Shutdown` only while its process does not use `user32.dll` or `gdi32.dll`. Many features of this package use them. Use [`ApplicationRestartManager.ObserveEndSessionMessages()`](power-and-recovery.md#application-restart-and-end-session) for the end of the session.
- A process without a console gets no signal. Windows forgets the registration when the process opens, joins, or leaves a console. `ConsoleWindow` registers again by itself. After `AllocConsole`, `AttachConsole`, or `FreeConsole` of `Kernel32Api`, dispose all subscriptions of `ObserveSignals()` and then subscribe again. All subscriptions share one registration, so a new one alone does not help.

## Give an application with windows a console

A WPF or Windows Forms application has no console, so `Console.WriteLine` shows nothing, not even when the user starts it from a command prompt. `ConsoleWindow` uses the console of that command prompt, or opens a new window.

| Member | Purpose |
| --- | --- |
| `ConsoleWindow.TryAttachToParent(out console)` | Use the console of the process that started this one. |
| `ConsoleWindow.Create(title)` | Open a new console window. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;

if (Array.IndexOf(Environment.GetCommandLineArgs(), "--verbose") >= 0)
{
    // Uses the console of the command prompt. A program that was started in another way gets a new window.
    using IDisposable console = ConsoleWindow.TryAttachToParent(out IDisposable? parent) ? parent : ConsoleWindow.Create("Contoso Editor");
    Console.WriteLine("Verbose output of Contoso Editor");
    RunApplication();
}

static void RunApplication() => Console.WriteLine("Running");
```

- Keep the returned object while you use the console. `Dispose` leaves the console or closes the window, and `Console` gets its previous writers and reader again. A writer that your code read from `Console.Out` while you used the console, for example in a logger, then throws an `ObjectDisposedException`. With redirected output, the writer still works.
- When the user closes the console window, Windows ends all processes that use it, and your application too. `ConsoleControl` reports this as `Close`, but cannot prevent it.
- The command prompt does not wait for an application with windows. It shows its next prompt before the text of your application.
- Text that the user redirected with `>` or `|` goes to the file or the other program, also after a call of `Create`. Text that the user redirected to `NUL` appears in the console.
- `TryAttachToParent` returns `false` when the parent has no console, or when this process has one already. In the second case, `Create` throws a `Win32Exception` with error 5.
- `Create` throws an `ArgumentOutOfRangeException` when the title is too long.
- The text uses the code page of the console. To write all characters, let the user set it with `chcp 65001`. Do not change `Console.OutputEncoding` while you use the console, because the writers keep their encoding.
- The writers and the reader are for the whole process. The calls work on each thread, but a process has one console at most.
- Nobody sees the console window of a service.

## Threads

No stream moves its values to your UI thread. See how to [continue on the UI thread](observables.md#threads).

| Source | Thread of the observer |
| --- | --- |
| `SingleInstance.ObserveActivations()` | A thread pool thread, one start after another. A slow observer delays only the next start in this stream. |
| `StartupRegistration.ObserveState()` | The current state arrives while `Subscribe` runs, on the thread that subscribes. Later states arrive on a thread pool thread. |
| `KeepSystemAwake(...)` and `KeepDisplayOn(...)` on a stream | The thread of the source. |
| `PowerSettingListener`, `EnvironmentMonitor` | The background thread of the shared message window. Return quickly, because a slow observer delays all streams that use this window. When Windows refuses a power setting, the error arrives on a thread pool thread. |
| `ConsoleControl.ObserveSignals()` | A thread that Windows makes for each signal. The observers run one after another, and Windows waits for them. |

## Errors

A method throws an exception when it fails, usually a `Win32Exception`. A stream passes the exception to your error handler and ends. Subscribe again after that.

| Member | Exceptions |
| --- | --- |
| `SingleInstance.TryAcquire` | `TimeoutException`, `UnauthorizedAccessException`, and `Win32Exception`, as described [above](#keep-a-single-instance). `ArgumentException` for a name that is not allowed, a `null` in the list of arguments, or arguments of more than 1 MiB. `ArgumentOutOfRangeException` for an unknown scope, and for a timeout that is negative or longer than 24 days. |
| `StartupRegistration` | `Win32Exception` when the registry refuses the operation. The error code is 5 when the access is denied. `ObserveState()` ends with the same exception, also when the process may not write to a key that it watches. `ArgumentException` from `ForCurrentUser` for a name with a backslash, and from `Register` for a path that is not full and for a command line that is too long or contains a null character. |
| `CrashDump.Write` | `Win32Exception` when the process does not exist, when you may not read it, or when Windows cannot write the dump. `IOException` or `UnauthorizedAccessException` when the file cannot be created. `ArgumentOutOfRangeException` for an unknown `CrashDumpKind`. |
| `CrashDump.WriteOnUnhandledException` | `IOException` or `UnauthorizedAccessException` when the directory cannot be created. `ArgumentOutOfRangeException` for an unknown `CrashDumpKind`, and for a number of files below one. |
| `PowerRequest`, `PowerSettingListener`, `ConsoleControl`, `ConsoleWindow.Create` | `Win32Exception` when Windows refuses the call. The streams end with it. |
| `EnvironmentMonitor` | The streams end with a `Win32Exception` when Windows cannot create the shared message window, and complete when the window is destroyed. |

A `null` argument throws an `ArgumentNullException`, and an empty name, path, or reason throws an `ArgumentException`.

Catch exceptions in your own observer. This happens otherwise:

| Stream | When your observer throws |
| --- | --- |
| `ObserveActivations()`, `ObserveState()`, `ObserveSignals()`, and the streams of `PowerSettingListener` and `EnvironmentMonitor` | Only your subscription ends. The exception is logged with event id 2300 and passed to your error handler. |
| `KeepSystemAwake(...)` and `KeepDisplayOn(...)` on a stream | Your subscription and its power request end. The exception reaches the source, as without these methods. |

## Log events

These events appear when you assign a [logger factory](observables.md#logging):

| Event id | Level | Meaning |
| --- | --- | --- |
| 2300 | Error | An observer of Windows events threw an exception, or did not handle an error of its stream. |
| 2500 | Warning | The connection of a later start of a single-instance application failed or sent wrong data. The running instance goes on. |
| 2510 | Error | A crash dump could not be written, or an old one could not be deleted. |

## Limits

- The display and presence settings of `PowerSettingListener` need Windows 8 or Windows Server 2012. `EnergySaverSetting` needs Windows 11, version 24H2.
- A running single instance waits up to five seconds for the data of one later start. After that it goes on with the next one.
- `StartupRegistration` has no entry for all users of the computer.
- `KeepDisplayOn` and `ConsoleWindow` are of no use in a service, and `EnvironmentMonitor` does not get the changes of a user there.
