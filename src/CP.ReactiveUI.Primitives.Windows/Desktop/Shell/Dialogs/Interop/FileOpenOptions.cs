// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs.Interop;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.Interop;
#endif
/// <summary>
/// Options for the file open and save dialogs.
/// See <a href="https://docs.microsoft.com/en-us/windows/win32/api/shobjidl_core/ne-shobjidl_core-_fileopendialogoptions">FILEOPENDIALOGOPTIONS enumeration</a>
/// </summary>
[Flags]
internal enum FileOpenOptions : uint
{
    /// <summary>No file-open options are set.</summary>
    None = 0U,
    /// <summary>When saving a file, prompt before overwriting an existing file of the same name.</summary>
    OverwritePrompt = 1 << 1,
    /// <summary>In the Save dialog, only allow the user to choose a file that has one of the file name extensions specified through IFileDialog::SetFileTypes.</summary>
    StrictFileTypes = 1 << 2,
    /// <summary>Don't change the current working directory.</summary>
    NoChangeDir = 1 << 3,
    /// <summary>Present an Open dialog that offers a choice of folders rather than files.</summary>
    PickFolders = 1 << 5,
    /// <summary>Ensures that returned items are file system items (SFGAO_FILESYSTEM).</summary>
    ForceFileSystem = 1 << 6,
    /// <summary>Enables the user to choose any item in the Shell namespace.</summary>
    AllNonStorageItems = 1 << 7,
    /// <summary>Do not check for situations that would prevent an application from opening the selected file.</summary>
    NoValidate = 1 << 8,
    /// <summary>Enables the user to select multiple items in the open dialog.</summary>
    AllowMultiSelect = 1 << 9,
    /// <summary>The item returned must be in an existing folder.</summary>
    PathMustExist = 1 << 11,
    /// <summary>The item returned must exist.</summary>
    FileMustExist = 1 << 12,
    /// <summary>Prompt to create a new file if the user specifies a file that does not exist.</summary>
    CreatePrompt = 1 << 13,
    /// <summary>Always show the readonly checkbox.</summary>
    ShareAware = 1 << 14,
    /// <summary>Do not return read-only items.</summary>
    NoReadOnlyReturn = 1 << 15,
    /// <summary>Do not test creation of the returned item.</summary>
    NoTestFileCreate = 1 << 16,
    /// <summary>Hide the list of places from which the user has recently opened or saved items.</summary>
    HideMruPlaces = 1 << 17,
    /// <summary>Hide items shown by default in the view's navigation pane.</summary>
    HidePinnedPlaces = 1 << 18,
    /// <summary>Shortcuts should not be treated as their target items.</summary>
    NoDereferenceLinks = 1 << 20,
    /// <summary>Do not add the item being opened or saved to the recent documents list.</summary>
    DontAddToRecent = 1 << 25,
    /// <summary>Include hidden and system items.</summary>
    ForceShowHidden = 1 << 28,
    /// <summary>Indicates to the Save As dialog box that it should open in expanded mode.</summary>
    DefaultNoMiniMode = 1 << 29,
    /// <summary>Indicates to the Open dialog box that the preview pane should always be displayed.</summary>
    ForcePreviewPaneOn = 1 << 30,
}
