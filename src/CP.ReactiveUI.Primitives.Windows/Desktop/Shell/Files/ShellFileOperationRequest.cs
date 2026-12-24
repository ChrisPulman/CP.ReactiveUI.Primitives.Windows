// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Describes a file operation. It does not change when the builder changes.</summary>
/// <param name="Items">The actions in their order.</param>
/// <param name="DeleteMode">What a deletion does.</param>
/// <param name="Options">The dialogs and rules.</param>
/// <param name="Owner">The window that owns the dialogs, or zero.</param>
internal sealed record ShellFileOperationRequest(
    ShellFileOperationItem[] Items,
    ShellDeleteMode DeleteMode,
    ShellFileOperationOptions Options,
    HWND Owner)
{
    /// <summary>
    /// Gets a value indicating whether Windows must not delete an item that cannot go to the Recycle Bin. Without a deletion this is
    /// <see langword="false"/>, because a move to another drive deletes its source too, and that never goes to the Recycle Bin.
    /// </summary>
    internal bool RefusesPermanentDeletion => DeleteMode == ShellDeleteMode.RecycleOnly && HasDeletion;

    /// <summary>Gets a value indicating whether an action is a deletion.</summary>
    private bool HasDeletion => Array.Exists(Items, static item => item.Action == ShellFileAction.Delete);

    /// <summary>Calculates the native flags.</summary>
    /// <param name="isInteractive">Whether a user can answer a dialog. Without a user Windows must not show one, because it would wait forever.</param>
    /// <param name="isWindows8OrLater">Whether Windows knows the flags of Windows 8.</param>
    /// <returns>The flags.</returns>
    internal FILEOPERATION_FLAGS GetNativeFlags(bool isInteractive, bool isWindows8OrLater)
    {
        var flags = unchecked((FILEOPERATION_FLAGS)Options);
        if (!isInteractive)
        {
            flags |= FILEOPERATION_FLAGS.FOF_NO_UI;
        }

        if (DeleteMode == ShellDeleteMode.Permanent)
        {
            // The flag for undo is also the one that sends deleted items to the Recycle Bin.
            return HasDeletion ? flags : flags | FILEOPERATION_FLAGS.FOF_ALLOWUNDO;
        }

        flags |= FILEOPERATION_FLAGS.FOF_ALLOWUNDO;
        if (isWindows8OrLater)
        {
            flags |= FILEOPERATION_FLAGS.FOFX_RECYCLEONDELETE | FILEOPERATION_FLAGS.FOFX_ADDUNDORECORD;
        }

        return (flags & FILEOPERATION_FLAGS.FOF_NOCONFIRMATION) == 0 ? flags | FILEOPERATION_FLAGS.FOF_WANTNUKEWARNING : flags;
    }
}
