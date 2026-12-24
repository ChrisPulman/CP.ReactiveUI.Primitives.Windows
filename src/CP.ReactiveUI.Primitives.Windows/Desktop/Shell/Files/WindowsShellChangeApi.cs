// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Calls the functions of Windows for changes in the shell.</summary>
internal sealed unsafe class WindowsShellChangeApi : IShellChangeApi
{
    /// <inheritdoc />
    public uint Register(IntPtr windowHandle, uint message, IntPtr identifierList, ShellChangeFilter filter)
    {
        SHChangeNotifyEntry entry = new() { pidl = (ITEMIDLIST*)identifierList, fRecursive = filter.IsRecursive };
        return PInvoke.SHChangeNotifyRegister((HWND)windowHandle, filter.Sources, (int)filter.Kinds, message, 1, &entry);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Unregister(uint registration) => PInvoke.SHChangeNotifyDeregister(registration);

    /// <inheritdoc />
    public IntPtr Lock(IntPtr change, uint processId, out IntPtr items, out int kinds)
    {
        ITEMIDLIST** lists = null;
        var received = 0;
        var handle = PInvoke.SHChangeNotification_Lock((HANDLE)change, processId, &lists, &received);
        items = (IntPtr)lists;
        kinds = received;
        return handle;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Unlock(IntPtr handle) => PInvoke.SHChangeNotification_Unlock((HANDLE)handle);

    /// <inheritdoc />
    public HRESULT GetName(IntPtr identifierList, out IntPtr name)
    {
        PWSTR text = default;
        var result = PInvoke.SHGetNameFromIDList((ITEMIDLIST*)identifierList, SIGDN.SIGDN_DESKTOPABSOLUTEPARSING, &text);
        name = (IntPtr)text.Value;
        return result;
    }

    /// <inheritdoc />
    public void Notify(SHCNE_ID change, SHCNF_FLAGS itemType, string? firstItem, string? secondItem)
    {
        // A string ends with a null character, which the native function needs. A missing text gives a null pointer.
        fixed (char* first = firstItem.AsSpan(), second = secondItem.AsSpan())
        {
            PInvoke.SHChangeNotify(change, itemType, first, second);
        }
    }
}
