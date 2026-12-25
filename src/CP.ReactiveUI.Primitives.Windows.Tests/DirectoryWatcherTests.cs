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

/// <summary>Verifies the watcher with a real folder.</summary>
public sealed class DirectoryWatcherTests
{
    /// <summary>A folder that no test watches.</summary>
    private const string Folder = "Folder";

    /// <summary>The name of the first file.</summary>
    private const string FirstName = "first.txt";

    /// <summary>The name of the second file.</summary>
    private const string SecondName = "second.txt";

    /// <summary>The name of the subfolder.</summary>
    private const string FolderName = "Sub";

    /// <summary>The path of the third file below the folder.</summary>
    private const string ThirdName = @"Sub\third.txt";

    /// <summary>Verifies all events of Windows reach the sink with the paths below the folder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Events_RealFolder_ReachSinkAsync()
    {
        using var folder = new TemporaryFolder();
        var sink = new RecordingSink();
        using var watcher = new DirectoryWatcher(new FileSystemMonitorOptions(folder.FullPath).WithSubdirectories(), sink);
        watcher.Start();
        var first = folder.WriteFile(FirstName);
        await Assert.That(await sink.Events.NextAsync()).IsEqualTo((FileSystemChangeKind.Created, FirstName, null));

        File.Move(first, folder.GetPath(SecondName));
        _ = await sink.WaitAsync(FileSystemChangeKind.Renamed, SecondName, FirstName);
        _ = Directory.CreateDirectory(folder.GetPath(FolderName));
        _ = await sink.WaitAsync(FileSystemChangeKind.Created, FolderName, null);
        _ = folder.WriteFile(ThirdName);
        _ = await sink.WaitAsync(FileSystemChangeKind.Created, ThirdName, null);
        _ = await sink.WaitAsync(FileSystemChangeKind.Changed, ThirdName, null);
        File.Delete(folder.GetPath(ThirdName));
        _ = await sink.WaitAsync(FileSystemChangeKind.Deleted, ThirdName, null);
    }

    /// <summary>Verifies the options reach the .NET watcher.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateWatcher_UsesOptionsAsync()
    {
        const int BufferSize = 8192;
        var options = new FileSystemMonitorOptions(Folder).WithSubdirectories().WithBufferSize(BufferSize).WithNotifyFilters(NotifyFilters.Security);
        using var watcher = DirectoryWatcher.CreateWatcher(options);
        using var otherWatcher = DirectoryWatcher.CreateWatcher(new(Folder));

        await Assert.That(watcher.IncludeSubdirectories).IsTrue();
        await Assert.That(watcher.InternalBufferSize).IsEqualTo(BufferSize);
        await Assert.That(watcher.NotifyFilter).IsEqualTo(NotifyFilters.Security);
        await Assert.That(otherWatcher.IncludeSubdirectories).IsFalse();
    }

    /// <summary>Verifies a folder that does not exist cannot be watched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_MissingFolder_ThrowsAsync()
    {
        using var folder = new TemporaryFolder();
        using var watcher = new DirectoryWatcher(new(folder.GetPath("None")), new RecordingSink());

        _ = await Assert.That(watcher.Start).ThrowsExactly<DirectoryNotFoundException>();
    }

    /// <summary>Verifies an overflow and a failure reach different methods of the sink.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Error_OverflowOrFailure_IsSortedAsync()
    {
        var sink = new RecordingSink();
        var failure = new IOException("deleted");
        using var watcher = new DirectoryWatcher(new(Folder), sink);
        watcher.OnError(null, new(new InternalBufferOverflowException()));
        await Assert.That(sink.OverflowCount).IsEqualTo(One);
        await Assert.That(sink.Failure).IsNull();

        watcher.OnError(null, new(failure));
        await Assert.That(sink.OverflowCount).IsEqualTo(One);
        await Assert.That(sink.Failure).IsSameReferenceAs(failure);
    }

    /// <summary>Records the calls of a watcher.</summary>
    private sealed class RecordingSink : IDirectoryWatcherSink
    {
        /// <summary>Gets the changes.</summary>
        internal QueueObserver<(FileSystemChangeKind Kind, string? Name, string? PreviousName)> Events { get; } = new();

        /// <summary>Gets the number of overflows.</summary>
        internal int OverflowCount { get; private set; }

        /// <summary>Gets the failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnChanged(FileSystemChangeKind kind, string? name) => Events.OnNext((kind, name, null));

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnRenamed(string? previousName, string? name) => Events.OnNext((FileSystemChangeKind.Renamed, name, previousName));

        /// <inheritdoc />
        public void OnOverflow() => OverflowCount++;

        /// <inheritdoc />
        public void OnFailed(Exception error) => Failure = error;

        /// <summary>Waits for a change. Windows can report others before, such as a changed folder.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="name">The name.</param>
        /// <param name="previousName">The previous name.</param>
        /// <returns>The wait.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Task<(FileSystemChangeKind Kind, string? Name, string? PreviousName)> WaitAsync(FileSystemChangeKind kind, string name, string? previousName) =>
            Events.NextAsync(change => change == (kind, name, previousName));
    }
}
