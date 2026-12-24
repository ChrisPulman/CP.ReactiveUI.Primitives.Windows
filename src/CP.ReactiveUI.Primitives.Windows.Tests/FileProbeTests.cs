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

/// <summary>Verifies the check of files that other programs write, with real files.</summary>
public sealed class FileProbeTests
{
    /// <summary>The name of a file.</summary>
    private const string FileName = "a.csv";

    /// <summary>Verifies a file is ready when nobody has it open for writing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Probe_WriterDecidesStatusAsync()
    {
        using var folder = new TemporaryFolder();
        var path = folder.WriteFile(FileName);
        var probe = new FileProbe();
        FileProbeStatus statusWithWriter;
        FileProbeStatus statusWithReader;
        using (folder.OpenFile(FileName, FileAccess.Write))
        {
            statusWithWriter = probe.Probe(path, out _);
        }

        using (folder.OpenFile(FileName, FileAccess.Read))
        {
            statusWithReader = probe.Probe(path, out _);
        }

        var status = probe.Probe(path, out var stamp);
        await Assert.That(statusWithWriter).IsEqualTo(FileProbeStatus.Busy);
        await Assert.That(statusWithReader).IsEqualTo(FileProbeStatus.Ready);
        await Assert.That(status).IsEqualTo(FileProbeStatus.Ready);
        await Assert.That(stamp).IsEqualTo(new(new FileInfo(path).Length, File.GetLastWriteTimeUtc(path)));
        await Assert.That(probe.Probe(folder.FullPath, out _)).IsEqualTo(FileProbeStatus.Missing);
        await Assert.That(probe.Probe(folder.GetPath("missing.csv"), out _)).IsEqualTo(FileProbeStatus.Missing);
    }

    /// <summary>Verifies the files of subfolders are listed on request, with the same version that a check reports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateFiles_ListsFolderAsync()
    {
        using var folder = new TemporaryFolder();
        var file = folder.WriteFile(FileName);
        var nested = folder.WriteFile(@"Sub\Sub\b.csv");
        var probe = new FileProbe();
        _ = probe.Probe(file, out var stamp);

        await Assert.That(probe.EnumerateFiles(folder.FullPath, false)).IsEquivalentTo([(file, stamp)]);
        await Assert.That(GetPaths(probe.EnumerateFiles(folder.FullPath, true))).IsEquivalentTo([file, nested]);
        await Assert.That(probe.EnumerateFiles(file, true)).IsEmpty();
        await Assert.That(probe.EnumerateFiles(folder.GetPath("None"), true)).IsEmpty();
        await Assert.That(FileProbe.IsLink(FileAttributes.Directory)).IsFalse();
        await Assert.That(FileProbe.IsLink(FileAttributes.Directory | FileAttributes.ReparsePoint)).IsTrue();
    }

    /// <summary>Verifies a folder that cannot be read has no files, and that other errors are not hidden.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateFiles_UnreadableFolder_IsEmptyAsync()
    {
        using var folder = new TemporaryFolder();
        foreach (var refusal in new Exception[] { new IOException(), new UnauthorizedAccessException() })
        {
            await Assert.That(new FileProbe(_ => throw refusal).EnumerateFiles(folder.FullPath, true)).IsEmpty();
        }

        _ = await Assert.That(() => GetPaths(new FileProbe(static _ => throw new InvalidOperationException()).EnumerateFiles(folder.FullPath, true)))
            .ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Reads the paths of a listing.</summary>
    /// <param name="files">The files.</param>
    /// <returns>The paths.</returns>
    private static List<string> GetPaths(IEnumerable<(string Path, FileStamp Stamp)> files)
    {
        List<string> paths = [];
        foreach (var file in files)
        {
            paths.Add(file.Path);
        }

        return paths;
    }
}
