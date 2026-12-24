// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Files and folders that exist only in memory.</summary>
internal sealed class FakeFileProbe : IFileProbe
{
    /// <summary>The files.</summary>
    private readonly Dictionary<string, (FileProbeStatus Status, FileStamp Stamp)> _files = [];

    /// <summary>Gets the paths of all checks.</summary>
    internal List<string> Probes { get; } = [];

    /// <summary>Gets the folders that were listed.</summary>
    internal List<string> Listings { get; } = [];

    /// <summary>Gets the folders that are links.</summary>
    internal List<string> Links { get; } = [];

    /// <summary>Gets or sets the work at the end of a check.</summary>
    internal Action<string>? OnProbe { get; set; }

    /// <summary>Gets or sets the error of the next listing.</summary>
    internal Exception? Failure { get; set; }

    /// <inheritdoc />
    /// <exception cref="Exception">The test set a failure.</exception>
    public IEnumerable<(string Path, FileStamp Stamp)> EnumerateFiles(string directory, bool includesSubdirectories)
    {
        Listings.Add(directory);
        if (Failure is not null)
        {
            throw Failure;
        }

        var prefix = $"{directory}\\";
        List<(string Path, FileStamp Stamp)> result = [];
        foreach (var file in _files)
        {
            var isInside = file.Key.StartsWith(prefix, StringComparison.Ordinal);
            if (isInside && (includesSubdirectories || file.Key.IndexOf('\\', prefix.Length) < 0))
            {
                result.Add((file.Key, file.Value.Stamp));
            }
        }

        return result;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsLink(string path) => Links.Contains(path);

    /// <inheritdoc />
    public FileProbeStatus Probe(string path, out FileStamp stamp)
    {
        Probes.Add(path);
        var status = _files.TryGetValue(path, out var file) ? file.Status : FileProbeStatus.Missing;
        stamp = file.Stamp;
        OnProbe?.Invoke(path);
        return status;
    }

    /// <summary>Creates or changes a file.</summary>
    /// <param name="path">The path.</param>
    /// <param name="length">The length.</param>
    /// <param name="status">The state.</param>
    internal void Write(string path, long length, FileProbeStatus status) => _files[path] = (status, new(length, default));

    /// <summary>Creates or changes a file that no program writes.</summary>
    /// <param name="path">The path.</param>
    /// <param name="length">The length.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(string path, long length) => Write(path, length, FileProbeStatus.Ready);

    /// <summary>Deletes a file.</summary>
    /// <param name="path">The path.</param>
    internal void Delete(string path) => _ = _files.Remove(path);
}
