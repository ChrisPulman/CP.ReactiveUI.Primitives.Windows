// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Shows files and folders in Explorer. Call it on a single-threaded apartment thread that initialized COM.</summary>
internal static class ShellItemSelection
{
    /// <summary>Opens the parent folder of an item and selects the item.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="path">The full path of the item.</param>
    /// <returns><see langword="true"/>. A failure throws.</returns>
    internal static bool Show(IShellLaunchApi api, string path)
    {
        using ShellIdentifierList item = new(api, path);
        NativeError.ThrowIfFailed(api.OpenFolder(item.List, []));
        return true;
    }

    /// <summary>Opens a folder and selects items in it.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="directory">The full path of the folder.</param>
    /// <param name="itemNames">The names of the items inside the folder.</param>
    /// <returns><see langword="true"/>. A failure throws.</returns>
    internal static bool Show(IShellLaunchApi api, string directory, string[] itemNames)
    {
        using ShellIdentifierList folder = new(api, directory);
        List<ShellIdentifierList> items = [];
        try
        {
            foreach (var itemName in itemNames)
            {
                items.Add(new(api, Path.Combine(directory, itemName)));
            }

            NativeError.ThrowIfFailed(api.OpenFolder(folder.List, [.. items.ConvertAll(static item => item.LastIdentifier)]));
            return true;
        }
        finally
        {
            items.ForEach(static item => item.Dispose());
        }
    }
}
