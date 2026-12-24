// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads files and folders for <see cref="ReadyFileSession"/>.</summary>
internal interface IFileProbe
{
    /// <summary>Lists the files of a folder. Folders that cannot be read are left out.</summary>
    /// <param name="directory">The folder. A path that is not a folder has no files.</param>
    /// <param name="includesSubdirectories">Whether the files of the subfolders are listed too.</param>
    /// <returns>The files with their current version.</returns>
    IEnumerable<(string Path, FileStamp Stamp)> EnumerateFiles(string directory, bool includesSubdirectories);

    /// <summary>Decides whether a folder is a link to another folder.</summary>
    /// <param name="path">The folder.</param>
    /// <returns><see langword="true"/> for a link, and for a folder that Windows does not find.</returns>
    bool IsLink(string path);

    /// <summary>Checks whether a program writes a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="stamp">Receives the version of a file that is ready.</param>
    /// <returns>The state.</returns>
    FileProbeStatus Probe(string path, out FileStamp stamp);
}
