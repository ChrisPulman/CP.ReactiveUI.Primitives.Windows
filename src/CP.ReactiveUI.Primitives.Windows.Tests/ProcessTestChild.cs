// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Owns a command interpreter that waits for a line of input. It ends the process when a test did not.</summary>
internal sealed class ProcessTestChild : IDisposable
{
    /// <summary>The longest wait for the process, in milliseconds.</summary>
    private const int TimeoutMilliseconds = 60_000;

    /// <summary>The wait for a process that must not end, in milliseconds.</summary>
    private const int ShortTimeMilliseconds = 100;

    /// <summary>
    /// The commands of the process. .NET Framework writes a byte order mark to the input when the console of this process uses UTF-8, and the first
    /// question takes it for an answer. The second question waits then. The end of the input answers both.
    /// </summary>
    private const string Script = "echo ready& set /p line=& set /p line=";

    /// <summary>Initializes a new instance of the <see cref="ProcessTestChild"/> class.</summary>
    private ProcessTestChild() => Process = Process.Start(new ProcessStartInfo
    {
        FileName = CommandInterpreter,
        Arguments = $"/d /q /c \"{Script}\"",
        CreateNoWindow = true,
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        UseShellExecute = false,
    })!;

    /// <summary>Gets the command interpreter of Windows.</summary>
    internal static string CommandInterpreter => Path.Combine(Environment.SystemDirectory, "cmd.exe");

    /// <summary>Gets the process.</summary>
    internal Process Process { get; }

    /// <summary>Gets the process identifier.</summary>
    internal int Id => Process.Id;

    /// <summary>Gets the exit code after the end.</summary>
    internal int ExitCode => Process.ExitCode;

    /// <inheritdoc />
    public void Dispose()
    {
        if (!Process.HasExited)
        {
            Process.Kill();
            _ = WaitForExit();
        }

        Process.Dispose();
    }

    /// <summary>Starts a process and waits until it runs its commands. The console of the process exists then as well.</summary>
    /// <returns>The process.</returns>
    /// <exception cref="InvalidOperationException">The process does not run.</exception>
    internal static ProcessTestChild Start()
    {
        ProcessTestChild child = new();
        if (child.Process.StandardOutput.ReadLine() == "ready")
        {
            return child;
        }

        child.Dispose();
        throw new InvalidOperationException("The child process did not start.");
    }

    /// <summary>Lets the process end by itself.</summary>
    /// <returns>Whether it ended in time.</returns>
    internal bool Finish()
    {
        Process.StandardInput.Close();
        return WaitForExit();
    }

    /// <summary>Waits a moment and checks whether the process still runs.</summary>
    /// <returns>Whether it runs.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool StillRuns() => !Process.WaitForExit(ShortTimeMilliseconds);

    /// <summary>Waits for the process to end.</summary>
    /// <returns>Whether it ended in time.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool WaitForExit() => Process.WaitForExit(TimeoutMilliseconds);
}
