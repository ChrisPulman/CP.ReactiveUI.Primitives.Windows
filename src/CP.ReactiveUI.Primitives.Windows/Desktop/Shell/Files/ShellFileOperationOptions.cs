// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Controls the dialogs and rules of a file operation. The values are the native <c>FOF</c> and <c>FOFX</c> flags.</summary>
[Flags]
public enum ShellFileOperationOptions
{
    /// <summary>Use the Windows defaults with all dialogs.</summary>
    None = 0,

    /// <summary>Do not show the progress window.</summary>
    HideProgress = 1 << 2,

    /// <summary>Give the item a new name when the destination already has one with that name.</summary>
    RenameOnCollision = 1 << 3,

    /// <summary>Answer every question with Yes to All. Files in the destination are replaced.</summary>
    NoConfirmation = 1 << 4,

    /// <summary>Create the folders that the operation needs without asking.</summary>
    NoConfirmCreateFolder = 1 << 9,

    /// <summary>Do not show error messages. Without <see cref="StopOnFirstError"/>, Windows leaves out an item that fails.</summary>
    NoErrorDialogs = 1 << 10,

    /// <summary>Do not copy the security attributes.</summary>
    NoSecurityAttributes = 1 << 11,

    /// <summary>Do not enter subfolders.</summary>
    NoRecursion = 1 << 12,

    /// <summary>Do not move connected items, such as a web page and its folder, together.</summary>
    NoConnectedItems = 1 << 13,

    /// <summary>Create a hard link in place of a copy where possible. Both names then belong to the same file.</summary>
    PreferHardLink = 1 << 17,

    /// <summary>Show the elevation prompt when administrator rights are needed, even when error messages are off.</summary>
    ShowElevationPrompt = 1 << 18,

    /// <summary>Stop at the first error. This works only together with <see cref="NoErrorDialogs"/>.</summary>
    StopOnFirstError = 1 << 20,

    /// <summary>Keep the file name extension when an item gets a new name. This works only together with <see cref="RenameOnCollision"/>.</summary>
    PreserveFileExtensions = 1 << 21,

    /// <summary>Keep the newer file when both exist, without asking.</summary>
    KeepNewerFile = 1 << 22,

    /// <summary>Keep the security attributes when an item moves to another drive.</summary>
    KeepSecurityOnMove = 1 << 25,
}
