// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Selects the changes of one registration.</summary>
/// <param name="FolderName">The full path or the shell name of the folder, or null for the whole shell.</param>
/// <param name="Sources">The sources of the changes.</param>
/// <param name="IsRecursive">Whether the changes in all subfolders count.</param>
/// <param name="Kinds">The kinds of changes.</param>
internal sealed record ShellChangeFilter(string? FolderName, SHCNRF_SOURCE Sources, bool IsRecursive, ShellChangeKinds Kinds)
{
    /// <summary>The changes in the file system and the changes that programs report, both with data in shared memory.</summary>
    private const SHCNRF_SOURCE AllSources = SHCNRF_SOURCE.SHCNRF_InterruptLevel | SHCNRF_SOURCE.SHCNRF_ShellLevel | SHCNRF_SOURCE.SHCNRF_NewDelivery;

    /// <summary>Selects changes everywhere in the shell.</summary>
    /// <param name="kinds">The kinds of changes.</param>
    /// <returns>The filter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ShellChangeFilter ForShell(ShellChangeKinds kinds) => new(null, AllSources, IsRecursive: true, kinds);

    /// <summary>Selects changes directly in a folder.</summary>
    /// <param name="folderName">The full path or the shell name of the folder.</param>
    /// <param name="kinds">The kinds of changes.</param>
    /// <returns>The filter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ShellChangeFilter ForFolder(string folderName, ShellChangeKinds kinds) => new(folderName, AllSources, IsRecursive: false, kinds);

    /// <summary>Selects changes in a folder and all its subfolders.</summary>
    /// <param name="folderName">The full path or the shell name of the folder.</param>
    /// <param name="kinds">The kinds of changes.</param>
    /// <returns>The filter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ShellChangeFilter ForFolderTree(string folderName, ShellChangeKinds kinds) =>
        new(folderName, AllSources | SHCNRF_SOURCE.SHCNRF_RecursiveInterrupt, IsRecursive: true, kinds);
}
