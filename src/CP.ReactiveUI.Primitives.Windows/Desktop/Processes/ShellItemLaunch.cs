// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Opens the file or folder at a path. Call it on a single-threaded apartment thread that initialized COM.</summary>
internal static class ShellItemLaunch
{
    /// <summary>
    /// Opens a file or folder with its default application. Windows gets the item and not its path. With a path, it starts Setup.exe
    /// instead of opening the folder Setup next to it, and also when nothing has the name Setup.
    /// </summary>
    /// <param name="api">The native functions.</param>
    /// <param name="path">The full path.</param>
    /// <returns>The answer of Windows, also for a path without a file or folder.</returns>
    internal static ShellLaunchOutcome Open(IShellLaunchApi api, string path)
    {
        try
        {
            using ShellIdentifierList item = new(api, path);
            return api.Execute(new(null, null, string.Empty, null, ShowWindowCommands.Normal, 0, ShowsErrors: false) { Item = item.List });
        }
        catch (NativeWin32Exception exception)
        {
            return new(IsStarted: false, exception.NativeErrorCode, ProcessId: 0);
        }
    }
}
