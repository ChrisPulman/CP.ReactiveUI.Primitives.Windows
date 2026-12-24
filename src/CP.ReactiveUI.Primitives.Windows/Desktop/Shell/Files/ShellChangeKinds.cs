// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Names the changes that the Windows shell reports. The values are the native <c>SHCNE</c> values.</summary>
[Flags]
public enum ShellChangeKinds
{
    /// <summary>No change.</summary>
    None = 0,

    /// <summary>A file was renamed.</summary>
    ItemRenamed = 1 << 0,

    /// <summary>A file was created.</summary>
    ItemCreated = 1 << 1,

    /// <summary>A file was deleted.</summary>
    ItemDeleted = 1 << 2,

    /// <summary>A folder was created.</summary>
    FolderCreated = 1 << 3,

    /// <summary>A folder was deleted.</summary>
    FolderDeleted = 1 << 4,

    /// <summary>A disc or a card was inserted.</summary>
    MediaInserted = 1 << 5,

    /// <summary>A disc or a card was removed.</summary>
    MediaRemoved = 1 << 6,

    /// <summary>A drive was removed.</summary>
    DriveRemoved = 1 << 7,

    /// <summary>A drive was added, for example a network drive.</summary>
    DriveAdded = 1 << 8,

    /// <summary>A folder of this computer is shared in the network.</summary>
    FolderShared = 1 << 9,

    /// <summary>A folder of this computer is no longer shared in the network.</summary>
    FolderUnshared = 1 << 10,

    /// <summary>The attributes of an item changed.</summary>
    AttributesChanged = 1 << 11,

    /// <summary>The content of a folder changed. Windows also sends this in place of many single changes.</summary>
    FolderContentChanged = 1 << 12,

    /// <summary>An item changed.</summary>
    ItemChanged = 1 << 13,

    /// <summary>The computer disconnected from a server.</summary>
    ServerDisconnected = 1 << 14,

    /// <summary>An image in the system image list changed.</summary>
    ImageChanged = 1 << 15,

    /// <summary>A folder was renamed.</summary>
    FolderRenamed = 1 << 17,

    /// <summary>The free space of a drive changed.</summary>
    FreeSpaceChanged = 1 << 18,

    /// <summary>A file association or a URI scheme changed.</summary>
    AssociationsChanged = 1 << 27,

    /// <summary>All changes above.</summary>
    All = ItemRenamed | ItemCreated | ItemDeleted | FolderCreated | FolderDeleted | MediaInserted | MediaRemoved | DriveRemoved | DriveAdded | FolderShared | FolderUnshared
        | AttributesChanged | FolderContentChanged | ItemChanged | ServerDisconnected | ImageChanged | FolderRenamed | FreeSpaceChanged | AssociationsChanged,
}
