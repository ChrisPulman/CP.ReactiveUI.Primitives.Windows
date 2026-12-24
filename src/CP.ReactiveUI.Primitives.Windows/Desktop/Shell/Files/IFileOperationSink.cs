// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>
/// The native interface <c>IFileOperationProgressSink</c>, which Windows calls during a file operation. A negative result of a method cancels
/// the operation. All pointers are borrowed for the time of the call.
/// </summary>
#if NETFRAMEWORK
[ComImport]
[Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFileOperationSink
#else
[GeneratedComInterface]
[Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface IFileOperationSink
#endif
{
    /// <summary>Runs before the first action.</summary>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int StartOperations();

    /// <summary>Runs after the last action.</summary>
    /// <param name="result">The result of the last action.</param>
    /// <returns>The native status, which Windows ignores.</returns>
    [PreserveSig]
    int FinishOperations(int result);

    /// <summary>Runs before an item is renamed.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PreRenameItem(uint flags, IntPtr item, IntPtr newName);

    /// <summary>Runs after an item was renamed.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item before the action.</param>
    /// <param name="newName">The new name.</param>
    /// <param name="result">The result of the action.</param>
    /// <param name="newItem">The item with the new name, or zero.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PostRenameItem(uint flags, IntPtr item, IntPtr newName, int result, IntPtr newItem);

    /// <summary>Runs before an item is moved.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item.</param>
    /// <param name="destinationFolder">The destination folder.</param>
    /// <param name="newName">The new name, or zero.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PreMoveItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName);

    /// <summary>Runs after an item was moved.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item before the action.</param>
    /// <param name="destinationFolder">The destination folder.</param>
    /// <param name="newName">The new name, or zero.</param>
    /// <param name="result">The result of the action.</param>
    /// <param name="newItem">The item in the destination, or zero.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PostMoveItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName, int result, IntPtr newItem);

    /// <summary>Runs before an item is copied.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item.</param>
    /// <param name="destinationFolder">The destination folder.</param>
    /// <param name="newName">The new name, or zero.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PreCopyItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName);

    /// <summary>Runs after an item was copied.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item.</param>
    /// <param name="destinationFolder">The destination folder.</param>
    /// <param name="newName">The new name, or zero.</param>
    /// <param name="result">The result of the action.</param>
    /// <param name="newItem">The copy, or zero.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PostCopyItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName, int result, IntPtr newItem);

    /// <summary>Runs before an item is deleted.</summary>
    /// <param name="flags">The transfer flags. They tell whether the item can go to the Recycle Bin.</param>
    /// <param name="item">The item.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PreDeleteItem(uint flags, IntPtr item);

    /// <summary>Runs after an item was deleted.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="item">The item before the action.</param>
    /// <param name="result">The result of the action.</param>
    /// <param name="newItem">The item in the Recycle Bin, or zero after a permanent deletion.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PostDeleteItem(uint flags, IntPtr item, int result, IntPtr newItem);

    /// <summary>Runs before an item is created.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="destinationFolder">The destination folder.</param>
    /// <param name="newName">The name.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PreNewItem(uint flags, IntPtr destinationFolder, IntPtr newName);

    /// <summary>Runs after an item was created.</summary>
    /// <param name="flags">The transfer flags.</param>
    /// <param name="destinationFolder">The destination folder.</param>
    /// <param name="newName">The name.</param>
    /// <param name="templateName">The template, or zero.</param>
    /// <param name="fileAttributes">The attributes of the item.</param>
    /// <param name="result">The result of the action.</param>
    /// <param name="newItem">The item, or zero.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PostNewItem(uint flags, IntPtr destinationFolder, IntPtr newName, IntPtr templateName, uint fileAttributes, int result, IntPtr newItem);

    /// <summary>Reports the amount of work. The unit is not defined.</summary>
    /// <param name="totalWork">The complete work.</param>
    /// <param name="completedWork">The completed work.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int UpdateProgress(uint totalWork, uint completedWork);

    /// <summary>Not supported by Windows.</summary>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int ResetTimer();

    /// <summary>Not supported by Windows.</summary>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int PauseTimer();

    /// <summary>Not supported by Windows.</summary>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int ResumeTimer();
}
