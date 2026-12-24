// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads the files and folders of this computer.</summary>
/// <param name="readFolder">Lists the files and folders directly in a folder.</param>
internal sealed class FileProbe(Func<DirectoryInfo, FileSystemInfo[]> readFolder) : IFileProbe
{
    /// <summary>Initializes a new instance of the <see cref="FileProbe"/> class.</summary>
    internal FileProbe()
        : this(static folder => folder.GetFileSystemInfos())
    {
    }

    /// <inheritdoc />
    public IEnumerable<(string Path, FileStamp Stamp)> EnumerateFiles(string directory, bool includesSubdirectories)
    {
        var folders = new Stack<DirectoryInfo>();
        folders.Push(new(directory));
        while (folders.Count != 0)
        {
            foreach (var entry in Read(folders.Pop()))
            {
                if (entry is FileInfo file)
                {
                    yield return (file.FullName, new(file.Length, file.LastWriteTimeUtc));
                }
                else if (includesSubdirectories && !IsLink(entry.Attributes))
                {
                    folders.Push((DirectoryInfo)entry);
                }
            }
        }
    }

    /// <inheritdoc />
    public FileProbeStatus Probe(string path, out FileStamp stamp)
    {
        stamp = default;
        if (!File.Exists(path))
        {
            return FileProbeStatus.Missing;
        }

        try
        {
            // Without permission to share the file for writing, Windows opens it only when no program has it open for writing.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1);
            stamp = new(stream.Length, File.GetLastWriteTimeUtc(path));
            return FileProbeStatus.Ready;
        }
        catch (Exception exception) when (IsRefused(exception))
        {
            return FileProbeStatus.Busy;
        }
    }

    /// <summary>
    /// Decides whether a folder is a link to another folder. Windows does not report changes behind a link, and links can form a circle, so
    /// they are left out.
    /// </summary>
    /// <param name="attributes">The attributes of the folder.</param>
    /// <returns><see langword="true"/> for a link.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsLink(FileAttributes attributes) => (attributes & FileAttributes.ReparsePoint) != 0;

    /// <summary>Decides whether an exception means that a file or folder cannot be read now.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> when another attempt can work.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsRefused(Exception exception) => exception is IOException or UnauthorizedAccessException;

    /// <summary>Lists a folder.</summary>
    /// <param name="folder">The folder, which can be a file or missing.</param>
    /// <returns>The files and folders in it, or nothing when it cannot be read.</returns>
    private FileSystemInfo[] Read(DirectoryInfo folder)
    {
        try
        {
            return folder.Exists ? readFolder(folder) : [];
        }
        catch (Exception exception) when (IsRefused(exception))
        {
            return [];
        }
    }
}
