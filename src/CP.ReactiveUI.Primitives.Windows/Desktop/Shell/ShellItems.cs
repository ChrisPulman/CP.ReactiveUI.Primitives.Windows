// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using NativeShellItem = Windows.Win32.UI.Shell.IShellItem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

/// <summary>Creates shell items from paths and reads their paths. Call it on a thread that initialized COM, for example through <see cref="ComApartment"/>.</summary>
internal static unsafe class ShellItems
{
    /// <summary>Creates a shell item from a full path.</summary>
    private static Func<string, IntPtr> _create = CreateNative;

    /// <summary>Creates the shell item of a file or folder that exists.</summary>
    /// <param name="path">The path. A relative path starts at the current directory.</param>
    /// <returns>The shell item, which the caller releases.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static NativeShellItem* Create(string path) => (NativeShellItem*)Volatile.Read(ref _create)(Processes.ShellPath.GetFullPath(path));

    /// <summary>Reads the file system path of a shell item. A callback can pass an item that it only borrows.</summary>
    /// <param name="item">The shell item, or null.</param>
    /// <returns>The path, or null without an item and for an item that is not in the file system.</returns>
    internal static string? GetPath(NativeShellItem* item)
    {
        PWSTR name = default;
        if (item is null || item->GetDisplayName(SIGDN.SIGDN_FILESYSPATH, &name).Value < 0)
        {
            return null;
        }

        try
        {
            return name.ToString();
        }
        finally
        {
            PInvoke.CoTaskMemFree(name.Value);
        }
    }

    /// <summary>Replaces the native creation for a test.</summary>
    /// <param name="create">Creates the item for a full path. The code under test owns the returned reference.</param>
    /// <returns>A scope that restores the previous creation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideCreateForTesting(Func<string, IntPtr> create) =>
        Scope.Create(Interlocked.Exchange(ref _create, create), static previous => Volatile.Write(ref _create, previous));

    /// <summary>Creates a shell item with the native function.</summary>
    /// <param name="path">The full path.</param>
    /// <returns>The shell item.</returns>
    private static IntPtr CreateNative(string path)
    {
        var interfaceId = NativeShellItem.IID_Guid;
        void* item;

        // A string ends with a null character, which the native function needs. The span avoids a check for a null string.
        fixed (char* name = path.AsSpan())
        {
            NativeError.ThrowIfFailed(PInvoke.SHCreateItemFromParsingName(name, null, &interfaceId, &item));
        }

        return (IntPtr)item;
    }
}
