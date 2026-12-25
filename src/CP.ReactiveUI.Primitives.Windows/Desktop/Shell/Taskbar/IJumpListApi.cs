// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Defines the objects of Windows for jump lists, so that tests can replace them. The caller releases each object.</summary>
internal unsafe interface IJumpListApi
{
    /// <summary>Creates the object that builds a jump list.</summary>
    /// <param name="list">Receives the object.</param>
    /// <returns>The native status.</returns>
    HRESULT CreateList(out ICustomDestinationList* list);

    /// <summary>Creates an empty collection.</summary>
    /// <param name="collection">Receives the object.</param>
    /// <returns>The native status.</returns>
    HRESULT CreateCollection(out IObjectCollection* collection);

    /// <summary>Creates an empty link.</summary>
    /// <param name="link">Receives the object.</param>
    /// <returns>The native status.</returns>
    HRESULT CreateLink(out IShellLinkW* link);

    /// <summary>Adds a file to the recent documents.</summary>
    /// <param name="path">The full path.</param>
    void AddRecentDocument(string path);
}
