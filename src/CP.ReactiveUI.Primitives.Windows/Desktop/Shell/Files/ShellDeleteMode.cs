// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Selects what <see cref="ShellFileOperationBuilder.Delete"/> does.</summary>
public enum ShellDeleteMode
{
    /// <summary>
    /// Move to the Recycle Bin. An item on a drive without a Recycle Bin is not deleted, and the operation stops. Windows can still delete an
    /// item that does not fit into the Recycle Bin. Without <see cref="ShellFileOperationOptions.NoConfirmation"/> it asks the user before. The
    /// <see cref="ShellFileItemResult.ResultPath"/> of a deleted item tells whether it is in the Recycle Bin.
    /// </summary>
    RecycleOnly = 0,

    /// <summary>Move to the Recycle Bin if the drive has one; otherwise delete permanently.</summary>
    RecycleIfPossible = 1,

    /// <summary>Delete permanently.</summary>
    Permanent = 2,
}
