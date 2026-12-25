// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The process of a command, and the ends of its pipes that belong to this application.</summary>
/// <param name="Process">The process.</param>
/// <param name="Input">The standard input, which has no bytes yet.</param>
/// <param name="InputEncoding">The encoding of the lines for the standard input.</param>
/// <param name="Output">The standard output.</param>
/// <param name="Errors">The standard error.</param>
internal sealed record ProcessCommandStart(Process Process, Stream Input, Encoding InputEncoding, StreamReader Output, StreamReader Errors) : IDisposable
{
    /// <summary>Closes the pipes and the process object of a program that nobody uses.</summary>
    public void Dispose()
    {
        Input.Dispose();
        Output.Dispose();
        Errors.Dispose();
        Process.Dispose();
    }

    /// <summary>Starts the program of a command.</summary>
    /// <param name="options">The command.</param>
    /// <returns>The process and its pipes.</returns>
    /// <exception cref="Win32Exception">The program cannot start.</exception>
    internal static ProcessCommandStart Create(ProcessCommandOptions options)
    {
#if NETFRAMEWORK
        return ProcessCommandLauncher.Start(options, ProcessCommandLauncher.Open);
#else
        Process process = new() { StartInfo = options.CreateStartInfo() };
        try
        {
            _ = process.Start();
        }
        catch
        {
            process.Dispose();
            throw;
        }

        return new(
            process,
            process.StandardInput.BaseStream,
            options.Encoding ?? process.StandardInput.Encoding,
            process.StandardOutput,
            process.StandardError);
#endif
    }
}
