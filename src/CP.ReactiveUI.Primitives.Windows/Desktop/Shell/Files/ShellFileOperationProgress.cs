// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reports the progress of a file operation.</summary>
[DebuggerDisplay("{Kind}: {Fraction}")]
public sealed class ShellFileOperationProgress
{
    /// <summary>Gets the kind of the report.</summary>
    public ShellFileOperationProgressKind Kind { get; internal init; }

    /// <summary>Gets the completed share of the work, from 0 to 1. Windows estimates it.</summary>
    public double Fraction { get; internal init; }

    /// <summary>Gets the processed item for <see cref="ShellFileOperationProgressKind.ItemCompleted"/>; otherwise <see langword="null"/>.</summary>
    public ShellFileItemResult? Item { get; internal init; }

    /// <summary>Gets the outcome for <see cref="ShellFileOperationProgressKind.Completed"/>; otherwise <see langword="null"/>.</summary>
    public ShellFileOperationResult? Result { get; internal init; }
}
