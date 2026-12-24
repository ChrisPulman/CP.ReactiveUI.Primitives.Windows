// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The shell functions that open targets and show items in Explorer. Call them on a single-threaded apartment thread.</summary>
internal interface IShellLaunchApi
{
    /// <summary>Opens a target and waits until Windows has started it.</summary>
    /// <param name="request">The launch.</param>
    /// <returns>The answer of Windows.</returns>
    ShellLaunchOutcome Execute(ShellLaunchRequest request);

    /// <summary>Creates the identifier list of a file or folder.</summary>
    /// <param name="path">The full path.</param>
    /// <param name="identifierList">Receives the list, which the caller releases with <see cref="Free"/>.</param>
    /// <returns>The native result.</returns>
    HRESULT ParseName(string path, out IntPtr identifierList);

    /// <summary>Finds the last identifier of a list, which names the item inside its folder.</summary>
    /// <param name="identifierList">The full list.</param>
    /// <returns>A pointer into the same list.</returns>
    IntPtr FindLastIdentifier(IntPtr identifierList);

    /// <summary>Opens a folder in Explorer and selects items in it.</summary>
    /// <param name="folder">The list of the folder, or of the only item to select when <paramref name="items"/> is empty.</param>
    /// <param name="items">The items relative to the folder.</param>
    /// <returns>The native result.</returns>
    HRESULT OpenFolder(IntPtr folder, IntPtr[] items);

    /// <summary>Releases an identifier list.</summary>
    /// <param name="identifierList">The list.</param>
    void Free(IntPtr identifierList);
}
