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
/// <param name="isLink">Decides with the attributes and the path whether a folder is a link to another folder.</param>
internal sealed class FileProbe(Func<string, FileSystemInfo[]> readFolder, Func<FileAttributes, string, bool> isLink) : IFileProbe
{
    /// <summary>Initializes a new instance of the <see cref="FileProbe"/> class.</summary>
    internal FileProbe()
        : this(static path => new DirectoryInfo(path).GetFileSystemInfos(), FolderLink.IsLink)
    {
    }

    /// <inheritdoc />
    public IEnumerable<(string Path, FileStamp Stamp)> EnumerateFiles(string directory, bool includesSubdirectories)
    {
        var folders = new Stack<string>();
        folders.Push(directory);
        while (folders.Count != 0)
        {
            foreach (var entry in Read(folders.Pop()))
            {
                if (entry is FileInfo file)
                {
                    yield return (file.FullName, new(file.Length, file.LastWriteTimeUtc));
                }
                else if (includesSubdirectories && !isLink(entry.Attributes, entry.FullName))
                {
                    folders.Push(entry.FullName);
                }
            }
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsLink(string path) => isLink(FileAttributes.ReparsePoint, path);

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

    /// <summary>Decides whether an exception means that a file or folder cannot be read now.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> when another attempt can work.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsRefused(Exception exception) => exception is IOException or UnauthorizedAccessException;

    /// <summary>Lists a folder.</summary>
    /// <param name="path">The folder, which can be a file or missing.</param>
    /// <returns>The files and folders in it, or nothing when it cannot be read.</returns>
    private FileSystemInfo[] Read(string path)
    {
        try
        {
            return Directory.Exists(path) ? readFolder(path) : [];
        }
        catch (Exception exception) when (IsRefused(exception))
        {
            return [];
        }
    }
}
