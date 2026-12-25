// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for processes: launches, commands, job objects, exits and elevation.</summary>
internal static class ProcessesAotChecks
{
    /// <summary>The time between two comparisons of the list of processes, in milliseconds.</summary>
    private const int IntervalMilliseconds = 50;

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Shell launch", LaunchProgram),
        new("Job object", RunJob),
        new("Command", RunCommand),
        new("Elevation", static () => ProcessElevation.Capture().ToString()),
        new("Process exit", ObserveExit),
        new("Shell launch of a missing file", static () => Expect("NotFound", ShellLauncher.Open(@"C:\CP.ReactiveUI.Primitives.Windows\missing.txt").Status.ToString())),
    ];

    /// <summary>Gets the command interpreter of Windows.</summary>
    private static string CommandInterpreter => Path.Combine(Environment.SystemDirectory, "cmd.exe");

    /// <summary>Lets a job report and end a process.</summary>
    /// <returns>The result.</returns>
    private static string RunJob()
    {
        using var started = new ManualResetEventSlim();
        using var ended = new ManualResetEventSlim();
        using var job = ProcessJob.Create(new() { JobMemoryBytes = 1L << 30 });
        using var events = job.ObserveEvents().Subscribe(change =>
        {
            if (change.Kind == ProcessJobEventKind.ProcessStarted)
            {
                started.Set();
            }
            else if (change.Kind == ProcessJobEventKind.AllProcessesExited)
            {
                ended.Set();
            }
        });
        using var process = StartInterpreter("/d /k");
        job.Add(process);
        Wait(started, "a process joined the job");
        _ = Positive((ulong)job.GetProcessIds().Count);
        job.Terminate(1);
        Wait(ended, "all processes of the job ended");
#if NET11_0_OR_GREATER
        var code = process.WaitForExitStatus().ExitCode;
#else
        process.WaitForExit();
        var code = process.ExitCode;
#endif
        return Expect("1", code.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Runs a command and collects its messages.</summary>
    /// <returns>The result.</returns>
    private static string RunCommand()
    {
        using var ended = new ManualResetEventSlim();
        List<string> messages = [];
        using var run = ProcessCommand.ForExecutable(CommandInterpreter)
            .WithArguments("/d", "/c", "echo %AOT%& exit 3")
            .WithEnvironmentVariable("AOT", "one")
            .Observe()
            .Subscribe(message => messages.Add($"{message.Kind}{message.Line}{message.ExitCode}"), static _ => { }, ended.Set);
        Wait(ended, "the command ended");
        return Expect("Started Outputone Exited3", string.Join(' ', messages));
    }

    /// <summary>Waits for the end of a process, which is also the first change in the list of processes with its name.</summary>
    /// <returns>The end.</returns>
    private static string ObserveExit()
    {
        using var ended = new ManualResetEventSlim();
        using var listed = new ManualResetEventSlim();
        using var process = StartInterpreter("/d /c \"set /p line=& exit 7\"");
        var processId = process.Id;
        var exitCode = 0;
        using var exit = ProcessMonitoring.ObserveExit(processId).Subscribe(value => exitCode = value.ExitCode, static _ => { }, ended.Set);
        using var changes = ProcessMonitoring.ObserveLifetime(TimeSpan.FromMilliseconds(IntervalMilliseconds), "cmd").Subscribe(change =>
        {
            if (change.ProcessId == processId && change.Kind == ProcessLifetimeKind.Running)
            {
                listed.Set();
            }
        });
        Wait(listed, "the process was listed");
        process.StandardInput.Close();
        Wait(ended, "the process ended");
        return Expect("7", exitCode.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Starts the command interpreter without a window.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The process.</returns>
    private static Process StartInterpreter(string arguments) =>
        Process.Start(new ProcessStartInfo(CommandInterpreter, arguments) { CreateNoWindow = true, RedirectStandardInput = true })!;

    /// <summary>Starts a hidden program through the shell.</summary>
    /// <returns>The result.</returns>
    private static string LaunchProgram()
    {
        var result = new ShellLaunchBuilder(CommandInterpreter).WithArguments("/d", "/c", "exit").WithWindowState(ShowWindowCommands.Hide).Start();
        _ = Positive((ulong)(result.ProcessId ?? 0));
        return Expect("Started", result.Status.ToString());
    }
}
