// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Names the action that was done with an item.</summary>
public enum ShellFileAction
{
    /// <summary>The item was copied.</summary>
    Copy = 0,

    /// <summary>The item was moved.</summary>
    Move = 1,

    /// <summary>The item was renamed.</summary>
    Rename = 2,

    /// <summary>The item was deleted or moved to the Recycle Bin.</summary>
    Delete = 3,
}
