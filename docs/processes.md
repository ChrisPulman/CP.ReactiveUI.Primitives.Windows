<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Processes

The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.Processes` opens documents and web pages, starts elevated programs, runs commands, and groups processes in jobs. `ProcessMonitoring` in `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` observes the start and the end of processes. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Open files, folders, and web pages](#open-files-folders-and-web-pages)
- [Elevation](#elevation)
- [Run commands](#run-commands)
- [Process jobs](#process-jobs)
- [Observe the start and end of processes](#observe-the-start-and-end-of-processes)
- [Command lines](#command-lines)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

Install [`CP.ReactiveUI.Primitives.Windows`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows), or use [`CP.ReactiveUI.Primitives.Windows.Reactive`](https://www.nuget.org/packages/CP.ReactiveUI.Primitives.Windows.Reactive) for System.Reactive. See [installation and requirements](getting-started.md#install) for supported Windows targets and project setup. Reference only one desktop package.

These APIs do not require a window or a message loop. Shell launches from a service run in session 0, where the interactive user cannot see them.

The samples need implicit usings, as described in the [Quick start](getting-started.md#quick-start). `using ReactiveUI.Primitives;` provides the `Subscribe` overloads that take delegates. With the `.Reactive` package, import `System` and `System.Reactive.Linq` instead.

To read the memory, the load, and the other values of processes, or to change the priority of a process, see [Windows system monitoring](windows-system-monitoring.md).

## Open files, folders, and web pages

`ShellLauncher` opens a file, a folder, or a web page with its default application, and selects files in Explorer. The result tells you what happened, for example that no application is installed for the file.

| Member | Purpose |
| --- | --- |
| `ShellLauncher.Open(path)` | Open a file or folder with its default application. A program or script runs. |
| `ShellLauncher.OpenWebPage(address)` | Open an `http` or `https` address in the default browser. |
| `ShellLauncher.ShowInExplorer(path)` | Open the parent folder in Explorer, and select the file or folder. |
| `ShellLauncher.ShowInExplorer(directory, itemNames)` | Open a folder in Explorer, and select several items in it. An empty list only opens the folder. |
| `ShellLauncher.RunAsAdministrator(fileName, arguments)` | Start an elevated program, see [Elevation](#elevation). |
| `ShellLaunchBuilder` | Open a target with another action, arguments, a window state, or your own window as the owner of the dialogs. |
| `ShellLaunchResult` | The outcome: `Status`, `IsSuccess`, `ErrorCode`, `Message`, and `ProcessId`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

ShellLaunchResult opened = ShellLauncher.Open(@"C:\Reports\June.pdf");
if (opened.Status == ShellLaunchStatus.NoAssociation)
{
    Console.WriteLine("Install a PDF reader first.");
}

ShellLauncher.OpenWebPage(new Uri("https://learn.microsoft.com/windows/"));

ShellLauncher.ShowInExplorer(@"C:\Reports\June.pdf");
ShellLauncher.ShowInExplorer(@"C:\Reports", "April.pdf", "May.pdf");
```

`Open`, `OpenWebPage`, `RunAsAdministrator`, and `ShellLaunchBuilder.Start` do not throw when Windows cannot open the target. They report it in the `Status`:

| `ShellLaunchStatus` | Meaning |
| --- | --- |
| `Started` | Windows opened the target, or asks the user which application opens a file of an unknown type. `IsSuccess` is `true`. |
| `Cancelled` | The user canceled, for example in the elevation prompt. |
| `NotFound` | The file, the folder, or the share does not exist, or no file can have the name. |
| `NoAssociation` | No application is registered for the file type or the address. |
| `AccessDenied` | Windows denied the access to the target. |
| `Failed` | Another error. `ErrorCode` has the Windows error. |

`ErrorCode` is 0 and `Message` is empty after a success. `ProcessId` is `null` when an application that already runs opened the target, and when Windows does not tell which process did.

Use a `ShellLaunchBuilder` for everything else. Each `With...` method changes the builder and returns it:

| Member | Purpose |
| --- | --- |
| `WithVerb(verb)` | Select an action that the target supports, such as `edit`, `print`, `openas`, `runas`, or `properties`. `null` is the default action. |
| `WithArguments(arguments)` | Set the arguments of a program. |
| `WithWorkingDirectory(directory)` | Set the working directory as a full path. The default is the current directory. |
| `WithWindowState(windowState)` | Ask for a maximized, minimized, or hidden window. Many applications ignore it. |
| `WithOwner(ownerHandle)` | Set the window that owns the dialogs of Windows. |
| `WithErrorDialogs()` | Let Windows show its own error messages. The result is the same. |
| `Start()` | Open the target, and wait until Windows has started it. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

ShellLaunchResult printed = new ShellLaunchBuilder(@"C:\Reports\June.pdf").WithVerb("print").Start();
Console.WriteLine(printed.IsSuccess ? "Windows started the print command." : printed.Message);

// In a Windows Forms application, myForm is the form that owns Windows dialogs.
ShellLaunchResult viewer = new ShellLaunchBuilder(@"C:\Tools\viewer.exe")
    .WithArguments("--open", @"C:\My files\June.pdf")
    .WithWorkingDirectory(@"C:\Tools")
    .WithWindowState(ShowWindowCommands.Maximize)
    .WithOwner(myForm.Handle)
    .Start();
Console.WriteLine($"{viewer.Status}, process {viewer.ProcessId}");
```

- `Open` runs a program or script when the path is one. Check a path that you do not trust before.
- `Open` opens only the file or folder with exactly this path. It never starts `Setup.exe` for the path of a folder `Setup`, and it never takes a path for a web address. A relative path starts at the current directory.
- `ShellLaunchBuilder` gives the text to Windows, which prefers a program with the same name. End the path of a folder with a backslash there. For a program without a path, Windows looks in the current directory and in the search path, so pass a full path when you can. Never pass a target that you do not trust, because it can start any program.
- `OpenWebPage` accepts only `http` and `https` addresses, because other addresses can start any program. Others throw an `ArgumentException`.
- When no application is installed for a file, Windows can ask the user for one. The status is then `Started` and not `NoAssociation`.
- `ShowInExplorer` throws a `Win32Exception` when a file or folder does not exist. An item name that is a path or that no file can have throws an `ArgumentException`.
- The methods wait until Windows has started the application, which can take seconds. Do not call them on a UI thread that must stay responsive.
- The property window of the verb `properties` belongs to your process. Start it on a UI thread that keeps running.
- An application that you start has the rights of your process, so it is elevated when your process is elevated. An application that a service starts runs in session 0, where no user sees it.

## Elevation

`ProcessElevation` tells whether your process or another one has the rights of an administrator, and starts your program again with them. `ShellLauncher.RunAsAdministrator` starts another program with these rights.

| Member | Purpose |
| --- | --- |
| `ProcessElevation.IsElevated` | Check whether this process has the rights of an administrator. |
| `ProcessElevation.Capture()`, `Capture(processId)` | Read the rights of this process or of another one. They never change while a process runs. |
| `ProcessElevation.TryRestart(arguments)` | Start this program again with the rights of an administrator. It returns `false` when the user refuses. |
| `ShellLauncher.RunAsAdministrator(fileName, arguments)` | Start a program with the rights of an administrator. The status is `Cancelled` when the user refuses. |
| `ProcessElevationState` | The result of `Capture`: `IsElevated`, `Kind`, and `IntegrityLevel`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

ProcessElevationState state = ProcessElevation.Capture();
Console.WriteLine($"{state.Kind}, {state.IntegrityLevel}");

ShellLaunchResult setup = ShellLauncher.RunAsAdministrator(@"C:\Tools\setup.exe", "--repair", "All users");
if (setup.Status == ShellLaunchStatus.Cancelled)
{
    Console.WriteLine("The user did not allow it.");
}

if (!ProcessElevation.IsElevated)
{
    if (ProcessElevation.TryRestart("--install-service"))
    {
        return; // The elevated process does the work.
    }

    Console.WriteLine("You need the rights of an administrator for this step.");
}
```

| `ProcessElevationKind` | Meaning |
| --- | --- |
| `Default` | The user has only one set of rights: a standard user, a service, or an administrator without User Account Control. |
| `Full` | The user is an administrator, and the process has the rights of one. |
| `Limited` | The user is an administrator, and the process runs without the rights of one. The user can confirm a start with these rights. |
| `None` | Windows did not report a kind. |

`ProcessIntegrityLevel` is `Untrusted`, `Low` (a sandbox, for example a page of a web browser), `Medium` (a standard user), `MediumPlus`, `High` (elevated), `System`, or `Protected`. A level between two names is rounded down. A process cannot send input, and cannot send most messages, to a process with a higher level. This explains why your process cannot control the window of an elevated program.

- `IsElevated` is also `true` for the system account and for an administrator without User Account Control.
- `RunAsAdministrator` and `TryRestart` wait until the user answers. Windows shows the question at once only while your program is in the foreground. Otherwise it blinks in the taskbar. A process that has the rights already starts the program without a question.
- `TryRestart` does not end your process, so end it when the method returns `true`. It throws a `Win32Exception` when the program cannot start.
- The new process gets only the arguments that you pass to `TryRestart`, and it can have another working directory. Pass full paths in the arguments.
- Pass the full path of the program to `RunAsAdministrator`. A user cannot see from the question which program with the same name runs.
- For `TryRestart`, your application needs its own executable file. A program that you run with `dotnet app.dll` would start only `dotnet.exe`.
- Dispose a [`SingleInstance`](application-lifecycle.md#keep-a-single-instance) before you call `TryRestart`. Otherwise the new process sends its arguments to the old one and ends. When your process goes on, because `TryRestart` returned `false` or threw an exception, call `SingleInstance.TryAcquire` again.
- `Capture(processId)` throws a `Win32Exception` with error 87 when the process does not exist, and with error 5 when your process may not read the rights of the other one, for example those of a service or of another user.

## Run commands

`ProcessCommand` runs a program without a window and reports its output line by line. The program ends, together with the processes that it started, when you dispose the subscription or cancel the task, and also when your application crashes.

| Member | Purpose |
| --- | --- |
| `ProcessCommand.ForExecutable(fileName)` | Describe a program. Nothing starts yet. |
| `WithArguments(arguments)` | Set the arguments. |
| `WithWorkingDirectory(workingDirectory)` | Set the working directory. The default is the current directory of your application. |
| `WithEnvironmentVariable(name, value)` | Set an environment variable, or remove it with `null`. The other variables come from your application. |
| `WithEncoding(encoding)` | Set the encoding of the input, the output, and the errors. The default is the one of the console. |
| `WithInput(lines)` | Send the lines of a stream to the program, and close its input when the stream completes. |
| `WithLimits(limits)` | Limit the memory and the processor time with [`ProcessJobLimits`](#process-jobs). |
| `Observe()` | Run the program for each subscription, and report a `ProcessMessage` for its start, each line, and its end. |
| `RunAsync()`, `RunAsync(cancellationToken)` | Run the program, and collect its lines in a `ProcessResult`. |
| `FileName`, `Arguments` | Read the program and its arguments. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using ReactiveUI.Primitives;

ProcessCommand build = ProcessCommand.ForExecutable("dotnet")
    .WithArguments("build", "--nologo")
    .WithWorkingDirectory(@"C:\Source\Contoso Editor")
    .WithEnvironmentVariable("DOTNET_CLI_UI_LANGUAGE", "en");

using IDisposable running = build.Observe().Subscribe(
    message => Console.WriteLine(message.Kind switch
    {
        ProcessMessageKind.Started => $"Process {message.ProcessId} started.",
        ProcessMessageKind.Exited => $"The exit code is {message.ExitCode}.",
        _ => message.Line,
    }),
    error => Console.Error.WriteLine(error.Message));

ProcessResult version = await ProcessCommand.ForExecutable("dotnet").WithArguments("--version").RunAsync();
Console.WriteLine(string.Join(Environment.NewLine, version.ExitCode == 0 ? version.Output : version.Errors));

Console.ReadLine();
```

The `Kind` of a `ProcessMessage` is `Started`, `Output`, `Error`, or `Exited`. `Line` has a value for `Output` (a line of the standard output) and `Error` (a line of the standard error), and `ExitCode` for `Exited`, which is the last message. No message has the kind `None`. A `ProcessResult` has the `ExitCode`, the `Output` lines, and the `Errors` lines.

Send lines to a program, and end it when it takes too long:

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using ReactiveUI.Primitives;

string[] names = ["pear", "apple", "plum"];
ProcessCommand sort = ProcessCommand.ForExecutable(Path.Combine(Environment.SystemDirectory, "sort.exe"))
    .WithInput(names.ToObservable());

using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
try
{
    ProcessResult sorted = await sort.RunAsync(timeout.Token);
    Console.WriteLine(string.Join(", ", sorted.Output));
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("The program took too long and was ended.");
}
```

- Each subscription and each call of `RunAsync` starts its own process. A `ProcessCommand` never changes: each `With...` method returns a new one.
- Windows looks for a program without a path in the folder of your application and in the current directory of your application before the search path. It does not look in the directory of `WithWorkingDirectory`. Pass a full path when you know it.
- Each argument arrives as one argument, also with spaces and quotation marks. Batch files and `cmd.exe` split a command line by other rules. Never pass text that you do not trust to them, because it can run other commands.
- A program that cannot start ends the stream, or the task, with a `Win32Exception`. An exit code that means an error is not an exception.
- A canceled task throws an `OperationCanceledException`. A token that was canceled before the call starts nothing.
- Without `WithInput`, the program reads an empty input, so a program that asks a question does not wait for ever. Each run subscribes to the lines of `WithInput`. An error of this stream ends the program and the run. Lines that the program does not read yet stay in memory, and lines that it never reads are ignored. The program gets no byte order mark before the first line, also when the encoding has one.
- The order of the lines within one stream is kept. The order between the output and the errors is not known.
- A slow observer slows the program down, because Windows holds only a small amount of output.
- After a normal end, the programs that the process left running go on. Such a program can keep the output open. The stream then ends as soon as no line arrived for five seconds after the end of the process. The programs keep the limits of `WithLimits`.
- On .NET Framework, the program inherits the three pipes of its input, its output, and its errors, and no other handle of your application. A program that your application starts at the same moment, but not with a `ProcessCommand`, can also keep the output open.
- `ProcessJobLimits.KillOnDispose` has a smaller meaning in `WithLimits`: it decides only what happens when your application ends.

## Process jobs

`ProcessJob` keeps processes together. They end with your application, also after a crash. They can share limits for memory and processor time, and the job reports when processes start, end, or fail.

| Member | Purpose |
| --- | --- |
| `ProcessJob.Create()`, `Create(limits)` | Create a job without limits, or with `ProcessJobLimits`. |
| `Add(process)`, `Add(processId)` | Add a running process. The processes that it starts from then on join the job too. |
| `SetLimits(limits)` | Replace all limits. |
| `GetProcessIds()` | Get the processes that run in the job. |
| `GetStatistics()` | Get a `ProcessJobStatistics`: the resources that all processes of the job used, also the ones that ended. |
| `ObserveEvents()` | Observe a `ProcessJobEvent` with a `Kind` and a `ProcessId` for each start, end, failure, and reached limit. |
| `Terminate(exitCode)` | End all processes. The job stays usable. |
| `Dispose()` | Close the job, end its processes, and complete the events. |

```csharp
using System.Diagnostics;
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using ReactiveUI.Primitives;

using ProcessJob job = ProcessJob.Create(new ProcessJobLimits { JobMemoryBytes = 1L << 30, CpuPercent = 50 });
using IDisposable events = job.ObserveEvents()
    .Where(change => change.Kind is ProcessJobEventKind.ProcessExited or ProcessJobEventKind.ProcessFailed)
    .Subscribe(
        change => Console.WriteLine($"{change.Kind}: {change.ProcessId}"),
        error => Console.Error.WriteLine(error.Message));

using Process worker = Process.Start("worker.exe");
job.Add(worker);
Console.WriteLine($"{job.GetStatistics().ActiveProcesses} processes run.");

Console.ReadLine();
```

A property of `ProcessJobLimits` that you do not set gives no limit:

| `ProcessJobLimits` | Meaning |
| --- | --- |
| `KillOnDispose` | Whether the processes end when you dispose the job or when your application ends. The default is `true`. |
| `AllowBreakaway` | Whether a process in the job can start a process outside the job. The program must ask for it with the native flag `CREATE_BREAKAWAY_FROM_JOB`. |
| `ActiveProcessCount` | The largest number of processes that run at the same time. |
| `ProcessMemoryBytes` | The largest committed memory of each process. |
| `JobMemoryBytes` | The largest committed memory of all processes together. |
| `CpuPercent` | The largest share of all processors together, from 0.01 to 100. |

| `ProcessJobEventKind` | Meaning |
| --- | --- |
| `ProcessStarted` | A process started or was added. Processes that are in the job already arrive after the first subscription. |
| `ProcessExited` | A process ended with any other exit code than those of `ProcessFailed`. |
| `ProcessFailed` | A process ended with an exit code from the list of Windows for abnormal exits, such as an access violation, a stack overflow, or Ctrl+C. |
| `AllProcessesExited` | The last process ended. `ProcessId` is `null`. |
| `ActiveProcessLimitReached` | A process was not started or added because of `ActiveProcessCount`. |
| `ProcessMemoryLimitReached`, `JobMemoryLimitReached` | A process reached `ProcessMemoryBytes`, or made the job reach `JobMemoryBytes`. |
| `None` | No event. The stream does not report it. |

`ProcessJobStatistics` has the processor time (`UserTime`, `KernelTime`), the number of processes (`TotalProcesses`, `ActiveProcesses`, and `TerminatedProcesses`, which Windows ended because of a limit), the bytes that were read and written (`ReadBytes`, `WriteBytes`), and the largest committed memory (`PeakProcessMemoryBytes`, `PeakJobMemoryBytes`).

- Add a process at once after its start. The processes that it starts from then on join the job too. The ones that it started before do not. A process cannot leave a job.
- `Dispose()` ends the processes. Set `KillOnDispose` to `false` when they must go on. When you add your own process, `Dispose()` ends your application.
- A process that ended already, that has more rights than your process, or that runs in another session cannot be added. `Add` then throws a `Win32Exception`.
- When `Add` throws, the process is not in the job. It can still run without the limits, and it does not end with the job, so decide whether to end it.
- When the job has `ActiveProcessCount` processes, `Add` throws a `Win32Exception`, and a process in the job cannot start another one. The console host that Windows starts for a console program can count too, so do not set the limit too low.
- The end of a process gives one event, either `ProcessExited` or `ProcessFailed`, so handle both kinds. Windows reports `ProcessFailed` only for the exit codes in [its list of abnormal exits](https://learn.microsoft.com/windows/win32/api/winnt/ns-winnt-jobobject_associate_completion_port#remarks). A program that ends with its own error code, or a .NET program that ends with an unhandled exception, usually gives `ProcessExited`. The event has no exit code. Use [`ProcessMonitoring.ObserveExit`](#observe-the-start-and-end-of-processes) to get it.
- When `SetLimits` throws a `Win32Exception`, some of the new limits can be in force.
- Windows does not guarantee that each event arrives. After `Terminate` it can report only `AllProcessesExited`, and not the end of each process. Use `GetProcessIds()` or `GetStatistics()` when you must be certain.

## Observe the start and end of processes

`ProcessMonitoring.ObserveExit` waits for the end of one process and gives its exit code. `ProcessMonitoring.ObserveLifetime` reports which processes run, start, and end.

| Member | Purpose |
| --- | --- |
| `ProcessMonitoring.ObserveExit(processId)` | Report a `ProcessExit` with the `ProcessId` and the `ExitCode` when the process ends, and complete. |
| `ProcessMonitoring.ObserveLifetime(interval)` | Report the starts and ends of all processes. |
| `ProcessMonitoring.ObserveLifetime(interval, processName)` | Report the starts and ends of the processes with this name. |
| `ProcessLifetimeChange` | One change: `Kind`, `ProcessId`, `ProcessName`, and `StartTimeUtc`. |
| `ProcessLifetimeKind` | `Running` for a process that ran already when you subscribed, `Started`, or `Exited`. The stream does not report `None`. |

```csharp
using System.Diagnostics;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using Process ping = Process.Start("ping.exe", "-n 5 localhost");
using IDisposable exit = ProcessMonitoring.ObserveExit(ping.Id).Subscribe(
    end => Console.WriteLine($"Process {end.ProcessId} ended with {end.ExitCode}."),
    error => Console.Error.WriteLine(error.Message));

using IDisposable pings = ProcessMonitoring.ObserveLifetime(TimeSpan.FromSeconds(1), "ping").Subscribe(
    change => Console.WriteLine($"{change.Kind}: {change.ProcessName} {change.ProcessId}"),
    error => Console.Error.WriteLine(error.Message));

Console.ReadLine();
```

- `ObserveExit` does not poll. It needs no administrator rights for a process of the same user, also when that process is elevated.
- A process that does not exist ends the stream of `ObserveExit` with a `Win32Exception` with error 87, and a process that does not allow the wait, for example one of another user or a service, with error 5.
- A program that ended with an exception of Windows has a negative exit code.
- `ObserveLifetime` compares the list of processes after each interval. It misses a process that lives shorter than the interval. To get each start, an administrator can observe the WMI class `Win32_ProcessStartTrace`, see [WMI queries and events](windows-system-monitoring.md#wmi-queries-and-events).
- `ObserveLifetime` first reports each process that runs already. In each later comparison, it reports the ends before the starts.
- The name of the program has no extension, for example `notepad`. Upper and lower case do not matter.
- `StartTimeUtc` is `null` for a process whose start time your process may not read. Windows uses a process identifier again after the end of a process, so compare the start time too when you keep an identifier.

## Command lines

| Member | Purpose |
| --- | --- |
| `CommandLineArguments.Join(arguments)` | Build the text of a command line from separate arguments. |

`Join` adds quotation marks and backslashes where they are necessary, so the program gets the same arguments again. Use it for `ProcessStartInfo.Arguments` on .NET Framework, and for [shortcuts](files-and-shell.md) and other places that keep a command line as one text. The methods of this guide that take separate arguments do this for you.

```csharp
using System.Diagnostics;
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

string arguments = CommandLineArguments.Join("--open", @"C:\My files\", "say \"hi\"");
Console.WriteLine(arguments); // --open "C:\My files\\" "say \"hi\""

using Process? viewer = Process.Start(new ProcessStartInfo(@"C:\Tools\viewer.exe", arguments));
```

- The result follows the rules of the Microsoft C runtime, of .NET, and of the Windows function `CommandLineToArgvW`.
- `cmd.exe` and batch files (`.bat`, `.cmd`) split a command line by other rules. Do not pass text that you do not trust to them.
- Without arguments, the result is an empty text. An empty argument becomes `""`. A `null` in the list throws an `ArgumentException`.

## Threads

You can call all methods on every thread. No stream moves its values to your UI thread. See how to [continue on the UI thread](observables.md#threads).

| Source | Thread of the observer |
| --- | --- |
| `ProcessCommand.Observe()` | `Started`, or the error of a program that cannot start, arrives while `Subscribe` runs, on the thread that subscribes. All other values arrive on background threads, one at a time. |
| `ProcessJob.ObserveEvents()` | A background thread that belongs to the job. The observers run one after another. |
| `ProcessMonitoring.ObserveExit(...)`, `ObserveLifetime(...)` | A thread pool thread. The error of `ObserveExit` for a process that it cannot open arrives while `Subscribe` runs, on the thread that subscribes. |

`ShellLauncher` and `ShellLaunchBuilder` need a single-threaded apartment (STA). On another thread they start a thread for the call and wait for it.

## Errors

| Member | Exceptions |
| --- | --- |
| `ShellLauncher`, `ShellLaunchBuilder` | A failed launch is a `ShellLaunchStatus`. `ShowInExplorer` throws a `Win32Exception`. All throw a `Win32Exception` when COM cannot be initialized, and a `PathTooLongException` for a path that is longer than Windows allows. |
| `ProcessElevation` | `Win32Exception` when the rights cannot be read, when `TryRestart` cannot start the program, or when it cannot read the path of the program. |
| `ProcessCommand` | `Win32Exception` when the program cannot start, in the error handler or in the task. An error of the `WithInput` stream arrives there too. `ArgumentException` from `WithEnvironmentVariable` for a name with an equals sign. |
| `ProcessMonitoring.ObserveExit` | `Win32Exception` in the error handler when the process does not exist (error 87) or does not allow the wait (error 5). |
| `ProcessJob` | `Win32Exception` when Windows rejects a call or a limit. `InvalidOperationException` from `Add(process)` for a process that has not started. `ObjectDisposedException` after `Dispose()`. |
| `ProcessJobLimits` | `ArgumentOutOfRangeException` from `Create`, `SetLimits`, and `WithLimits` for a limit that is zero, negative, or too large. |
| `ProcessMonitoring.ObserveLifetime` | `ArgumentOutOfRangeException` for an interval that is shorter than one millisecond or too long for a timer. |

A `null` argument throws an `ArgumentNullException`. An empty path or name, and a `null` in a list of arguments, throw an `ArgumentException`. `ShellLauncher`, `ShellLaunchBuilder`, `TryRestart`, and `ProcessCommand` also throw it for a text with a null character, because Windows would cut the text there.

Catch exceptions in your own observer. This happens otherwise:

| Stream | When your observer throws |
| --- | --- |
| `ProcessCommand.Observe()`, `ProcessJob.ObserveEvents()`, `ProcessMonitoring.ObserveExit(...)` | Only your subscription ends. The exception is logged with event id 2300 and passed to your error handler. The subscription of a `ProcessCommand` also ends its program. |
| `ProcessMonitoring.ObserveLifetime(...)` | The exception is unhandled and ends the process. |

## Log events

Event id 2300 (error) means that an observer threw an exception, or did not handle an error of its stream. The other failures reach your code as a status, an exception, or an error of the stream. The linked guide describes how to assign a [logger factory](observables.md#logging).

## Limits

- `CpuPercent` needs Windows 8 or Windows Server 2012. Windows also rejects it on a Remote Desktop server that shares the processors between its users.
- On Windows 7, a process can be in one job only, so a process that is already in another job cannot be added. A `ProcessCommand` without limits then runs outside a job, and only the program itself ends with the subscription. A `ProcessCommand` with limits fails with a `Win32Exception`.
- On Windows 7, `ObserveEvents()` works once for each job. When all observers left and a new one subscribes, the stream ends with a `Win32Exception`.
- A `ProcessCommand` joins its job directly after its start. A process that the program starts in its very first moments can escape.
