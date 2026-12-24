// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Creates the objects of Windows for jump lists.</summary>
internal sealed unsafe class WindowsJumpListApi : IJumpListApi
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HRESULT CreateList(out ICustomDestinationList* list) => DestinationList.CreateInstance(out list);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HRESULT CreateCollection(out IObjectCollection* collection) => EnumerableObjectCollection.CreateInstance(out collection);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HRESULT CreateLink(out IShellLinkW* link) => ShellLink.CreateInstance(out link);

    /// <inheritdoc />
    public void AddRecentDocument(string path)
    {
        // A string ends with a null character, which the native function needs. The span avoids a check for a null string.
        fixed (char* text = path.AsSpan())
        {
            PInvoke.SHAddToRecentDocs((uint)SHARD.SHARD_PATHW, text);
        }
    }
}
