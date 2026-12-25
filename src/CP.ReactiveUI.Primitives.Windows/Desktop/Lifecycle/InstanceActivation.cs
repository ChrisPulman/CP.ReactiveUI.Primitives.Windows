// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Describes a later start of the application that was forwarded to the running instance.</summary>
/// <remarks>
/// Every process of the same user can forward a start, also one with fewer rights. Treat all values as untrusted input. A character that
/// is not valid Unicode, which Windows allows in the name of a file, arrives as U+FFFD.
/// </remarks>
[DebuggerDisplay("{ProcessId}: {Arguments.Count} arguments in {WorkingDirectory}")]
public sealed class InstanceActivation
{
    /// <summary>Initializes a new instance of the <see cref="InstanceActivation" /> class.</summary>
    /// <param name="arguments">The arguments of the later start.</param>
    /// <param name="workingDirectory">The working directory of the later start.</param>
    /// <param name="processId">The process identifier that the later start reported.</param>
    internal InstanceActivation(IReadOnlyList<string> arguments, string workingDirectory, int processId)
    {
        Arguments = arguments;
        WorkingDirectory = workingDirectory;
        ProcessId = processId;
    }

    /// <summary>Gets the arguments of the later start. Treat them as untrusted input.</summary>
    public IReadOnlyList<string> Arguments { get; }

    /// <summary>Gets the working directory of the later start, which relative paths in the arguments refer to.</summary>
    public string WorkingDirectory { get; }

    /// <summary>Gets the process identifier that the later start reported.</summary>
    public int ProcessId { get; }
}
