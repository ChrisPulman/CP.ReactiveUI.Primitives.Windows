// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Names what happened to a file or folder.</summary>
public enum FileSystemChangeKind
{
    /// <summary>A file or folder was created, or a renamed one now matches the filters.</summary>
    Created = 0,

    /// <summary>The content or a watched attribute changed.</summary>
    Changed = 1,

    /// <summary>A file or folder was deleted, or a renamed one no longer matches the filters.</summary>
    Deleted = 2,

    /// <summary>A file or folder was renamed.</summary>
    Renamed = 3,

    /// <summary>Changes were lost, or the folder is available again. Read the folder again.</summary>
    Rescan = 4,

    /// <summary>The folder can no longer be watched. The monitor tries again until it works or you dispose the subscription.</summary>
    Unavailable = 5,
}
