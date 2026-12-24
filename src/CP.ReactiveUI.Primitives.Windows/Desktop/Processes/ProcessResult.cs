// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The outcome of a <see cref="ProcessCommand"/> that ran to its end.</summary>
[DebuggerDisplay("ExitCode = {ExitCode}, Output = {Output.Count}, Errors = {Errors.Count}")]
public sealed class ProcessResult
{
    /// <summary>Initializes a new instance of the <see cref="ProcessResult"/> class.</summary>
    /// <param name="exitCode">The exit code.</param>
    /// <param name="output">The lines of the standard output.</param>
    /// <param name="errors">The lines of the standard error.</param>
    internal ProcessResult(int exitCode, IReadOnlyList<string> output, IReadOnlyList<string> errors)
    {
        ExitCode = exitCode;
        Output = output;
        Errors = errors;
    }

    /// <summary>Gets the exit code. Most programs return zero for success.</summary>
    public int ExitCode { get; }

    /// <summary>Gets the lines of the standard output.</summary>
    public IReadOnlyList<string> Output { get; }

    /// <summary>Gets the lines of the standard error.</summary>
    public IReadOnlyList<string> Errors { get; }
}
