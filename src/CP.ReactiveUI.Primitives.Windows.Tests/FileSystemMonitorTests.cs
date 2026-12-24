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

/// <summary>Verifies the public streams with real folders.</summary>
public sealed class FileSystemMonitorTests
{
    /// <summary>The name pattern of the tests.</summary>
    private const string Pattern = "*.csv";

    /// <summary>The name of a file that is there before the subscription.</summary>
    private const string ExistingName = "existing.csv";

    /// <summary>A short time without a change.</summary>
    private static readonly TimeSpan QuietPeriod = TimeSpan.FromMilliseconds(Fifty);

    /// <summary>Verifies a new, renamed and deleted file is reported with full paths, and only names that match.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_RealFolder_ReportsFilesAsync()
    {
        using var folder = new TemporaryFolder();
        var all = new QueueObserver<FileSystemChange>();
        var filtered = new QueueObserver<FileSystemChange>();
        using var allSubscription = FileSystemMonitor.ObserveChanges(folder.FullPath).Subscribe(all);
        using var filteredSubscription = FileSystemMonitor.ObserveChanges(folder.FullPath, Pattern).Subscribe(filtered);
        var temporary = folder.WriteFile("a.tmp");
        var path = folder.GetPath("a.csv");
        File.Move(temporary, path);
        File.Delete(path);

        _ = await all.NextAsync(change => change == new FileSystemChange { Kind = FileSystemChangeKind.Created, FullPath = temporary });
        _ = await all.NextAsync(change =>
            change == new FileSystemChange { Kind = FileSystemChangeKind.Renamed, FullPath = path, PreviousFullPath = temporary });
        _ = await all.NextAsync(change => change == new FileSystemChange { Kind = FileSystemChangeKind.Deleted, FullPath = path });
        await Assert.That(await filtered.NextAsync()).IsEqualTo(new() { Kind = FileSystemChangeKind.Created, FullPath = path });
        _ = await filtered.NextAsync(change => change == new FileSystemChange { Kind = FileSystemChangeKind.Deleted, FullPath = path });
    }

    /// <summary>Verifies a folder that does not exist ends the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_MissingFolder_EndsAsync()
    {
        using var folder = new TemporaryFolder();
        var observer = new QueueObserver<FileSystemChange>();
        using var subscription = FileSystemMonitor.ObserveChanges(folder.GetPath("None")).Subscribe(observer);

        await Assert.That(await observer.GetErrorAsync()).IsTypeOf<DirectoryNotFoundException>();
    }

    /// <summary>Verifies a folder that is deleted and created again is watched again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_DeletedFolder_IsWatchedAgainAsync()
    {
        using var folder = new TemporaryFolder();
        var observer = new QueueObserver<FileSystemChange>();
        using var subscription = FileSystemMonitor.ObserveChanges(new FileSystemMonitorOptions(folder.FullPath).WithRetryInterval(QuietPeriod)).Subscribe(observer);
        Directory.Delete(folder.FullPath);
        _ = await observer.NextAsync(change => change == new FileSystemChange { Kind = FileSystemChangeKind.Unavailable, FullPath = folder.FullPath });
        _ = Directory.CreateDirectory(folder.FullPath);
        _ = await observer.NextAsync(change => change == new FileSystemChange { Kind = FileSystemChangeKind.Rescan, FullPath = folder.FullPath });
        var path = folder.WriteFile("a.csv");
        _ = await observer.NextAsync(change => change == new FileSystemChange { Kind = FileSystemChangeKind.Created, FullPath = path });
        await Assert.That(Directory.Exists(folder.FullPath)).IsTrue();
    }

    /// <summary>Verifies existing and new files are reported when they are complete.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveReadyFiles_RealFolder_ReportsCompleteFilesAsync()
    {
        using var folder = new TemporaryFolder();
        var existing = folder.WriteFile(ExistingName);
        var observer = new QueueObserver<string>();
        using var subscription = FileSystemMonitor.ObserveReadyFiles(folder.FullPath, Pattern).Subscribe(observer);
        await Assert.That(await observer.NextAsync()).IsEqualTo(existing);

        var created = folder.WriteFile("created.csv");
        await Assert.That(await observer.NextAsync()).IsEqualTo(created);
    }

    /// <summary>Verifies new files are found, although the options select only changes that a new file does not cause.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveReadyFiles_OtherNotifyFilters_ReportsNewFilesAsync()
    {
        using var folder = new TemporaryFolder();
        var observer = new QueueObserver<string>();
        var options = new FileSystemMonitorOptions(folder.FullPath).WithNotifyFilters(NotifyFilters.Security);
        using var subscription = FileSystemMonitor.ObserveReadyFiles(options, QuietPeriod, ExistingFiles.Include).Subscribe(observer);
        for (var number = 0; number < Two; number++)
        {
            // The second file comes long after the first look at the folder, so only a change can tell about it.
            var path = folder.WriteFile($"{number}.csv");
            await Assert.That(await observer.NextAsync()).IsEqualTo(path);
        }
    }

    /// <summary>Verifies the files of a folder that moves in are found, although Windows reports only the folder, whose name does not match.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveReadyFiles_MovedFolder_ReportsItsFilesAsync()
    {
        const string FolderName = "Sub";
        const string FileName = @"Sub\moved.csv";
        using var source = new TemporaryFolder();
        using var folder = new TemporaryFolder();
        _ = source.WriteFile(FileName);
        var existing = folder.WriteFile(ExistingName);
        var observer = new QueueObserver<string>();
        var options = new FileSystemMonitorOptions(folder.FullPath).WithSubdirectories().WithFilters(Pattern);
        using var subscription = FileSystemMonitor.ObserveReadyFiles(options, QuietPeriod, ExistingFiles.Include).Subscribe(observer);
        await Assert.That(await observer.NextAsync()).IsEqualTo(existing);

        Directory.Move(source.GetPath(FolderName), folder.GetPath(FolderName));
        await Assert.That(await observer.NextAsync()).IsEqualTo(folder.GetPath(FileName));
    }

    /// <summary>Verifies a file that is still written is reported only after its writer closed it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveReadyFiles_OpenFile_WaitsForWriterAsync()
    {
        using var folder = new TemporaryFolder();
        _ = folder.WriteFile(ExistingName);
        var observer = new QueueObserver<string>();
        var options = new FileSystemMonitorOptions(folder.FullPath).WithSubdirectories().WithFilters(Pattern);
        using var subscription = FileSystemMonitor.ObserveReadyFiles(options, QuietPeriod, ExistingFiles.Ignore).Subscribe(observer);
        using (folder.OpenFile("new.csv", FileAccess.Write))
        {
            var other = folder.WriteFile(@"Sub\other.csv");
            await Assert.That(await observer.NextAsync()).IsEqualTo(other);
            await Assert.That(observer.Count).IsEqualTo(0);
        }

        await Assert.That(await observer.NextAsync()).IsEqualTo(folder.GetPath("new.csv"));
    }

    /// <summary>Verifies wrong arguments are rejected at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongArguments_ThrowAsync()
    {
        var options = new FileSystemMonitorOptions("Folder");

        _ = await Assert.That(static () => FileSystemMonitor.ObserveChanges((FileSystemMonitorOptions)null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(static () => FileSystemMonitor.ObserveReadyFiles(null!, QuietPeriod, ExistingFiles.Include)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(() => FileSystemMonitor.ObserveReadyFiles(options, TimeSpan.Zero, ExistingFiles.Include))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(() => FileSystemMonitor.ObserveReadyFiles(options, QuietPeriod, (ExistingFiles)Two))
            .ThrowsExactly<ArgumentOutOfRangeException>();
    }
}
