// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Describes one change that a <see cref="FileSystemMonitor"/> reports.</summary>
[DebuggerDisplay("{Kind}: {FullPath,nq}")]
public sealed record FileSystemChange
{
    /// <summary>Gets what happened.</summary>
    public FileSystemChangeKind Kind { get; internal init; }

    /// <summary>Gets the full path of the file or folder. For a rescan and an unavailable folder this is the watched folder.</summary>
    public string FullPath { get; internal init; } = string.Empty;

    /// <summary>Gets the full path before a <see cref="FileSystemChangeKind.Renamed"/> change; otherwise <see langword="null"/>.</summary>
    public string? PreviousFullPath { get; internal init; }
}
