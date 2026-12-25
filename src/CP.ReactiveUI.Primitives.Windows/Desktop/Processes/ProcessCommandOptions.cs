// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The immutable values of a <see cref="ProcessCommand"/>.</summary>
/// <param name="FileName">The program.</param>
internal sealed record ProcessCommandOptions(string FileName)
{
    /// <summary>Gets the arguments, in an array that nobody changes.</summary>
    internal string[] Arguments { get; init; } = [];

    /// <summary>Gets the arguments as one command line.</summary>
    internal string CommandLine { get; init; } = string.Empty;

    /// <summary>Gets the working directory, or <see langword="null"/> for the one of this application.</summary>
    internal string? WorkingDirectory { get; init; }

    /// <summary>Gets the changes of the environment in their order. A value of <see langword="null"/> removes the variable.</summary>
    internal (string Name, string? Value)[] Variables { get; init; } = [];

    /// <summary>Gets the encoding of all three streams, or <see langword="null"/> for the one of the console.</summary>
    internal Encoding? Encoding { get; init; }

    /// <summary>Gets the lines for the standard input, or <see langword="null"/> to close it at once.</summary>
    internal IObservable<string>? Input { get; init; }

    /// <summary>Gets the limits, or <see langword="null"/> when the caller set none.</summary>
    internal ProcessJobLimits? Limits { get; init; }

    /// <summary>Creates the description of a process without a window whose streams this library reads and writes.</summary>
    /// <returns>The description.</returns>
    internal ProcessStartInfo CreateStartInfo()
    {
        ProcessStartInfo info = new(FileName, CommandLine)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding,
            StandardErrorEncoding = Encoding,
            WorkingDirectory = WorkingDirectory ?? string.Empty,
        };
        foreach (var (name, value) in Variables)
        {
            _ = info.Environment.Remove(name);
            if (value is not null)
            {
                info.Environment.Add(name, value);
            }
        }

        return info;
    }
}
