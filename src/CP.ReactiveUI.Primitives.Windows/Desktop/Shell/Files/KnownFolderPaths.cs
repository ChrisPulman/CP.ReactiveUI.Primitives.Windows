// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using RegistryChange = global::ReactiveUI.Primitives.RxVoid;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Finds the standard folders of Windows, also after the user or OneDrive moved them.</summary>
/// <remarks>
/// Every member works on any thread and without a window, also in a service. A service gets the folders of its own account. A returned path
/// has no backslash at the end.
/// </remarks>
public static class KnownFolderPaths
{
    /// <summary>The key of the current user that holds the paths of the user folders. Windows writes it when a folder moves.</summary>
    private const string UserFoldersKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders";

    /// <summary>Gets the path of a folder that exists.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="folder"/> is not a defined value.</exception>
    /// <exception cref="NativeWin32Exception">
    /// The folder does not exist, or this version of Windows does not have it. A 32-bit process does not get <see cref="KnownFolder.ProgramFilesX64"/>.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetPath(KnownFolder folder) => GetPath(folder, KnownFolderOptions.None);

    /// <summary>Gets the path of a folder with the given options.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="options">Changes how the folder is looked up.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="folder"/> is not a defined value.</exception>
    /// <exception cref="NativeWin32Exception">The folder does not exist or cannot be created, or this version of Windows does not have it.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetPath(KnownFolder folder, KnownFolderOptions options) => GetPath(KnownFolderIds.Get(folder), options);

    /// <summary>Gets the path of any registered folder by its <c>KNOWNFOLDERID</c>.</summary>
    /// <param name="folderId">The identifier from the documentation of Windows, or one that an application registered.</param>
    /// <param name="options">Changes how the folder is looked up.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="NativeWin32Exception">
    /// The folder does not exist or cannot be created, no folder has this identifier, or the folder is virtual and has no path.
    /// </exception>
    public static string GetPath(Guid folderId, KnownFolderOptions options)
    {
        NativeError.ThrowIfFailed(Read(folderId, options, out var path));
        return path;
    }

    /// <summary>Gets the path of a folder, unless this computer does not have it.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="path">Receives the full path, or an empty text without the folder.</param>
    /// <returns><see langword="true"/> when the folder exists.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="folder"/> is not a defined value.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryGetPath(KnownFolder folder, out string path) => Read(KnownFolderIds.Get(folder), KnownFolderOptions.None, out path).Value >= 0;

    /// <summary>Observes the path of a folder. The stream starts with the current path and reports each new one.</summary>
    /// <param name="folder">The folder. Only a folder of the current user can move. For a folder of all users the current path is the only value.</param>
    /// <returns>
    /// A stream that delivers the current path during the subscription, also when the folder does not exist, and each new path on a thread
    /// pool thread. It never completes. It ends with a <see cref="NativeWin32Exception"/> when this version of Windows does not have the
    /// folder, or when Windows cannot watch the registry key with the paths of the user.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="folder"/> is not a defined value.</exception>
    public static IObservable<string> ObservePath(KnownFolder folder)
    {
        var folderId = KnownFolderIds.Get(folder);
        return ObservePath(
            () => GetPath(folderId, KnownFolderOptions.DoNotVerify),
            RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, UserFoldersKey));
    }

    /// <summary>Observes a path that can differ after each change.</summary>
    /// <param name="read">Reads the current path.</param>
    /// <param name="changes">The changes. They only cause a read.</param>
    /// <returns>A stream that starts with the current path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<string> ObservePath(Func<string> read, IObservable<RegistryChange> changes) =>
        ReactiveSignal.Create<string>(observer =>
        {
            // Each observer needs its own last path.
            var reader = new PathReader(read);
            return StateSignal.Create(changes, reader.Read, StringComparer.OrdinalIgnoreCase).Subscribe(observer);
        });

    /// <summary>Reads the path of a folder with the native function.</summary>
    /// <param name="folderId">The native identifier of the folder.</param>
    /// <param name="options">Changes how the folder is looked up.</param>
    /// <param name="path">Receives the path, or an empty text after a failure.</param>
    /// <returns>The native result.</returns>
    private static unsafe HRESULT Read(Guid folderId, KnownFolderOptions options, out string path)
    {
        PWSTR text = default;
        var result = PInvoke.SHGetKnownFolderPath(&folderId, unchecked((KNOWN_FOLDER_FLAG)options), default, &text);
        try
        {
            path = text.AsSpan().ToString();
            return result;
        }
        finally
        {
            // Windows documents that the text must be released also after a failure.
            PInvoke.CoTaskMemFree(text.Value);
        }
    }

    /// <summary>Reads the path for one observer, and keeps the last one while a new one cannot be read.</summary>
    /// <param name="read">Reads the current path.</param>
    private sealed class PathReader(Func<string> read)
    {
        /// <summary>The last path, or null before the first one.</summary>
        private string? _path;

        /// <summary>Reads the path. A move changes the registry before the new folder is complete, so a failure after the first path is not an end.</summary>
        /// <returns>The current path, or the last one after a failure.</returns>
        internal string Read()
        {
            try
            {
                _path = read();
            }
            catch (NativeWin32Exception) when (_path is not null)
            {
                return _path;
            }

            return _path;
        }
    }
}
