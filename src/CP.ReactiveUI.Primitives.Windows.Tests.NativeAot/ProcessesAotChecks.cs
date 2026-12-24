// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for processes: launches, commands, job objects, exits and elevation.</summary>
internal static class ProcessesAotChecks
{
    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Shell launch", LaunchProgram),
        new("Shell launch of a missing file", static () => Expect("NotFound", ShellLauncher.Open(@"C:\CP.ReactiveUI.Primitives.Windows\missing.txt").Status.ToString())),
    ];

    /// <summary>Gets the command interpreter of Windows.</summary>
    private static string CommandInterpreter => Path.Combine(Environment.SystemDirectory, "cmd.exe");

    /// <summary>Starts a hidden program through the shell.</summary>
    /// <returns>The result.</returns>
    private static string LaunchProgram()
    {
        var result = new ShellLaunchBuilder(CommandInterpreter).WithArguments("/d", "/c", "exit").WithWindowState(ShowWindowCommands.Hide).Start();
        _ = Positive((ulong)(result.ProcessId ?? 0));
        return Expect("Started", result.Status.ToString());
    }
}
