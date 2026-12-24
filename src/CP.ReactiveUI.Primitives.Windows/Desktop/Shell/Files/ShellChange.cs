// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Describes a change that the Windows shell reported.</summary>
[DebuggerDisplay("{Kind}: {Path}")]
public sealed class ShellChange
{
    /// <summary>Initializes a new instance of the <see cref="ShellChange"/> class.</summary>
    internal ShellChange()
    {
    }

    /// <summary>Gets what changed.</summary>
    public ShellChangeKinds Kind { get; internal init; }

    /// <summary>
    /// Gets the item: a path, or a name that starts with <c>::</c> for an item that is not in the file system. After a rename it is the previous
    /// path. It is <see langword="null"/> when Windows names no item, which is always so for <see cref="ShellChangeKinds.ImageChanged"/>,
    /// <see cref="ShellChangeKinds.FreeSpaceChanged"/> and <see cref="ShellChangeKinds.AssociationsChanged"/>.
    /// </summary>
    public string? Path { get; internal init; }

    /// <summary>Gets the new path after a rename. Otherwise it is <see langword="null"/>.</summary>
    public string? NewPath { get; internal init; }
}
