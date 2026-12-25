// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads the data of the messages about shell changes.</summary>
internal static unsafe class ShellChangeReader
{
    /// <summary>The changes that name no item, or that carry numbers in place of an item.</summary>
    private const ShellChangeKinds KindsWithoutItem = ShellChangeKinds.ImageChanged | ShellChangeKinds.FreeSpaceChanged | ShellChangeKinds.AssociationsChanged;

    /// <summary>The changes that name two items.</summary>
    private const ShellChangeKinds Renames = ShellChangeKinds.ItemRenamed | ShellChangeKinds.FolderRenamed;

    /// <summary>Reads the data of a message.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="change">The first parameter of the message.</param>
    /// <param name="processId">The second parameter of the message.</param>
    /// <returns>The change, or null when there is no data or an unknown change.</returns>
    internal static ShellChange? Read(IShellChangeApi api, IntPtr change, uint processId)
    {
        var handle = api.Lock(change, processId, out var items, out var kinds);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return Create(api, (IntPtr*)items, (ShellChangeKinds)kinds & ShellChangeKinds.All);
        }
        finally
        {
            _ = api.Unlock((HANDLE)handle);
        }
    }

    /// <summary>Copies the data of a change.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="items">The two identifier lists.</param>
    /// <param name="kind">What changed, without the native flags that mean no change.</param>
    /// <returns>The change, or null when the kind is unknown.</returns>
    private static ShellChange? Create(IShellChangeApi api, IntPtr* items, ShellChangeKinds kind)
    {
        if (kind == ShellChangeKinds.None)
        {
            return null;
        }

        if ((kind & KindsWithoutItem) != ShellChangeKinds.None)
        {
            return new() { Kind = kind };
        }

        // A rename names the item before the change first.
        return (kind & Renames) == ShellChangeKinds.None
            ? new() { Kind = kind, Path = GetName(api, items[0]) }
            : new() { Kind = kind, Path = GetName(api, items[1]), PreviousPath = GetName(api, items[0]) };
    }

    /// <summary>Gets the name of an item.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="identifierList">The identifier list, or zero.</param>
    /// <returns>The path or the shell name, or null without an item.</returns>
    private static string? GetName(IShellChangeApi api, IntPtr identifierList)
    {
        if (identifierList == IntPtr.Zero || api.GetName(identifierList, out var name).Value < 0)
        {
            return null;
        }

        var text = Marshal.PtrToStringUni(name);
        Marshal.FreeCoTaskMem(name);
        return text;
    }
}
