// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies which files are complete, with files in memory and a clock that the test moves.</summary>
public sealed class ReadyFileSessionTests
{
    /// <summary>The watched folder.</summary>
    private const string Folder = @"C:\Import";

    /// <summary>The name pattern of the filters.</summary>
    private const string Pattern = "*.csv";

    /// <summary>A file that matches the filters.</summary>
    private const string FileA = @"C:\Import\a.csv";

    /// <summary>Another file that matches the filters.</summary>
    private const string FileB = @"C:\Import\b.csv";

    /// <summary>A folder in the watched folder.</summary>
    private const string Subfolder = @"C:\Import\Sub";

    /// <summary>A file in a subfolder.</summary>
    private const string FileInSubfolder = @"C:\Import\Sub\c.csv";

    /// <summary>The time without a change before a check.</summary>
    private static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(One);

    /// <summary>A part of <see cref="QuietPeriod"/>.</summary>
    private static readonly TimeSpan ShortTime = TimeSpan.FromMilliseconds(Hundred);

    /// <summary>Verifies existing files are reported once, after the quiet period.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Include_ReportsExistingFilesOnceAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Probe.Write(FileA, One);
        fixture.Probe.Write(@"C:\Import\a.tmp", One);
        fixture.Probe.Write(FileInSubfolder, One);
        fixture.Observe();
        fixture.Time.Advance(TimeSpan.Zero);
        await Assert.That(fixture.Values.Count).IsEqualTo(0);

        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileA]);

        // A file that is known is not opened again without a reason, because that disturbs other programs.
        fixture.Publish(FileSystemChangeKind.Rescan, Folder);
        fixture.Time.Advance(QuietPeriod + QuietPeriod);
        await Assert.That(fixture.Probe.Probes.Count).IsEqualTo(One);

        fixture.Publish(FileSystemChangeKind.Changed, FileA);
        fixture.Time.Advance(QuietPeriod + QuietPeriod);
        await Assert.That(fixture.Probe.Probes.Count).IsEqualTo(Two);
        await Assert.That(fixture.Values.Count).IsEqualTo(One);
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
    }

    /// <summary>Verifies existing files stay unreported until they change, also when they changed while the subscription started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ignore_ReportsOnlyNewVersionsAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Ignore);
        fixture.Probe.Write(FileA, One);
        fixture.Probe.Write(FileB, One);
        fixture.Observe();
        fixture.Probe.Write(FileB, Two);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileB]);

        fixture.Probe.Write(FileA, Two);
        fixture.Publish(FileSystemChangeKind.Changed, FileA);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileB, FileA], CollectionOrdering.Matching);
    }

    /// <summary>Verifies each change starts the quiet period again, and that files are checked in the order of their last changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_RestartQuietPeriodAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Probe.Write(FileA, One);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Probe.Write(FileB, One);
        fixture.Publish(FileSystemChangeKind.Created, FileB);
        fixture.Publish(FileSystemChangeKind.Created, @"C:\Import\c.tmp");
        for (var number = 0; number < Ten; number++)
        {
            fixture.Time.Advance(QuietPeriod - ShortTime);
            fixture.Publish(FileSystemChangeKind.Changed, FileA);
        }

        await Assert.That(fixture.Values).IsEquivalentTo([FileB]);
        await Assert.That(fixture.Probe.Probes).IsEquivalentTo([FileB]);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileB, FileA], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a file in use is checked again after a longer time each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BusyFile_IsCheckedAgainAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Probe.Write(FileA, One, FileProbeStatus.Busy);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Time.Advance(TimeSpan.FromSeconds(Seven));
        await Assert.That(fixture.Probe.Probes.Count).IsEqualTo(Three);
        await Assert.That(fixture.Values.Count).IsEqualTo(0);

        fixture.Probe.Write(FileA, One);
        fixture.Time.Advance(TimeSpan.FromSeconds(One));
        await Assert.That(fixture.Values).IsEquivalentTo([FileA]);
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
    }

    /// <summary>Verifies the time between two checks doubles up to 30 seconds, also for very many checks and a long quiet period.</summary>
    /// <param name="attempts">The number of previous checks.</param>
    /// <param name="seconds">The expected time.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, One)]
    [Arguments(One, Two)]
    [Arguments(Four, Sixteen)]
    [Arguments(Five, Thirty)]
    [Arguments(int.MaxValue, Thirty)]
    public async Task RetryDelay_DoublesUpToThirtySecondsAsync(int attempts, int seconds)
    {
        await Assert.That(ReadyFileSession.GetRetryDelay(QuietPeriod, attempts)).IsEqualTo(TimeSpan.FromSeconds(seconds));
        await Assert.That(ReadyFileSession.GetRetryDelay(TimeSpan.FromHours(One), attempts)).IsEqualTo(TimeSpan.FromSeconds(Thirty));
    }

    /// <summary>Verifies a file that changes or disappears during its check is not reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangeDuringCheck_WaitsAgainAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Probe.Write(FileA, One);
        fixture.Probe.Write(FileB, One);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Publish(FileSystemChangeKind.Created, FileB);
        fixture.Probe.OnProbe = path => fixture.Publish(path == FileA ? FileSystemChangeKind.Changed : FileSystemChangeKind.Deleted, path);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values.Count).IsEqualTo(0);

        fixture.Probe.OnProbe = null;
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileA]);
    }

    /// <summary>Verifies deleted and renamed files are new files when their names appear again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeletedAndRenamedFiles_AreForgottenAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Probe.Write(FileA, One);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Time.Advance(QuietPeriod);
        fixture.Publish(FileSystemChangeKind.Deleted, FileA);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Time.Advance(QuietPeriod);
        fixture.Probe.Delete(FileA);
        fixture.Probe.Write(FileB, One);
        fixture.Changes.OnNext(new() { Kind = FileSystemChangeKind.Renamed, FullPath = FileB, PreviousFullPath = FileA });
        fixture.Publish(FileSystemChangeKind.Deleted, @"C:\Import\unknown.csv");
        fixture.Time.Advance(QuietPeriod);
        fixture.Probe.Write(FileA, One);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Time.Advance(QuietPeriod);

        await Assert.That(fixture.Values).IsEquivalentTo([FileA, FileA, FileB, FileA], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a new folder is not listed when only the watched folder itself is of interest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewSubfolder_WithoutSubdirectories_IsIgnoredAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Probe.Write(FileInSubfolder, One);
        fixture.Observe();
        fixture.Publish(FileSystemChangeKind.Created, Subfolder);
        fixture.Time.Advance(QuietPeriod + QuietPeriod);

        await Assert.That(fixture.Values.Count).IsEqualTo(0);
        await Assert.That(fixture.Probe.Listings).IsEquivalentTo([Folder]);
    }

    /// <summary>Verifies a file that is gone at the time of its check is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingFile_IsNotReportedAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Time.Advance(QuietPeriod);

        await Assert.That(fixture.Probe.Probes.Count).IsEqualTo(One);
        await Assert.That(fixture.Values.Count).IsEqualTo(0);
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
    }

    /// <summary>Verifies the files of a folder that moves in are found, and that they are forgotten when the folder is deleted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subfolder_Moves_FindsFilesAsync()
    {
        using var fixture = CreateFixtureWithSubfolders();
        fixture.Observe();
        fixture.Probe.Write(FileA, One);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Probe.Write(FileInSubfolder, One);
        fixture.Publish(FileSystemChangeKind.Created, Subfolder);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileA, FileInSubfolder], CollectionOrdering.Matching);

        fixture.Publish(FileSystemChangeKind.Deleted, Subfolder);
        fixture.Publish(FileSystemChangeKind.Created, Subfolder);
        fixture.Publish(FileSystemChangeKind.Created, FileA);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileA, FileInSubfolder, FileInSubfolder], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the files of a renamed folder are reported with their new paths, and that only the files of this folder are forgotten.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subfolder_Renamed_FindsFilesAsync()
    {
        const string Sibling = @"C:\Import\Sub2\c.csv";
        const string Moved = @"C:\Import\New\c.csv";
        using var fixture = CreateFixtureWithSubfolders();
        fixture.Probe.Write(FileInSubfolder, One);
        fixture.Probe.Write(Sibling, One);
        fixture.Observe();
        fixture.Time.Advance(QuietPeriod);
        fixture.Probe.Delete(FileInSubfolder);
        fixture.Probe.Write(Moved, One);
        fixture.Changes.OnNext(new() { Kind = FileSystemChangeKind.Renamed, FullPath = @"C:\Import\New", PreviousFullPath = Subfolder });
        fixture.Publish(FileSystemChangeKind.Rescan, Folder);
        fixture.Time.Advance(QuietPeriod);

        await Assert.That(fixture.Values).IsEquivalentTo([FileInSubfolder, Sibling, Moved], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a new link to a folder is left out, and that the watched folder itself can be a link.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewLink_IsLeftOutAsync()
    {
        using var fixture = CreateFixtureWithSubfolders();
        fixture.Probe.Links.AddRange([Folder, Subfolder]);
        fixture.Probe.Write(FileA, One);
        fixture.Observe();
        fixture.Time.Advance(QuietPeriod);
        fixture.Probe.Write(FileInSubfolder, One);
        fixture.Publish(FileSystemChangeKind.Created, Subfolder);
        fixture.Time.Advance(QuietPeriod);

        await Assert.That(fixture.Values).IsEquivalentTo([FileA]);
        await Assert.That(fixture.Probe.Listings).IsEquivalentTo([Folder]);
    }

    /// <summary>Verifies a file that appears while the subscription starts is not lost.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_ListsFolderAfterSubscriptionAsync()
    {
        var time = new ManualTimeProvider();
        var probe = new FakeFileProbe();
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        using var session = new ReadyFileSession(CreateRequest(ExistingFiles.Ignore), probe, time, observer);
        session.Start(new StartingWatcher(() =>
        {
            // Nobody reports this file, because the watcher starts only after this moment.
            time.Advance(TimeSpan.Zero);
            probe.Write(FileA, One);
        }));
        time.Advance(QuietPeriod);

        await Assert.That(observer.Values).IsEquivalentTo([FileA]);
    }

    /// <summary>Verifies an unavailable folder changes nothing, and that a rescan finds the files that were missed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rescan_FindsMissedFilesAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Time.Advance(TimeSpan.Zero);
        fixture.Publish(FileSystemChangeKind.Unavailable, Folder);
        fixture.Probe.Write(FileA, One);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values.Count).IsEqualTo(0);

        fixture.Publish(FileSystemChangeKind.Rescan, Folder);
        fixture.Time.Advance(QuietPeriod);
        await Assert.That(fixture.Values).IsEquivalentTo([FileA]);
    }

    /// <summary>Verifies the end of the changes ends the stream in the same way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndOfChanges_EndsStreamAsync()
    {
        var failure = new DirectoryNotFoundException();
        var time = new ManualTimeProvider();
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        using var session = new ReadyFileSession(CreateRequest(ExistingFiles.Include), new FakeFileProbe(), time, observer);
        session.OnNext(new() { Kind = FileSystemChangeKind.Created, FullPath = FileA });
        session.OnError(failure);
        using var completed = new Fixture(ExistingFiles.Include);
        completed.Observe();
        completed.Changes.Complete();

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(completed.Observer.Completed).IsTrue();
        await Assert.That(time.ActiveTimers + completed.Time.ActiveTimers).IsEqualTo(0);
    }

    /// <summary>Verifies an unexpected error of a listing ends the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnexpectedError_EndsStreamAsync()
    {
        using var fixture = new Fixture(ExistingFiles.Include);
        fixture.Observe();
        fixture.Probe.Failure = new InvalidOperationException();
        fixture.Time.Advance(TimeSpan.Zero);

        await Assert.That(fixture.Observer.Error).IsSameReferenceAs(fixture.Probe.Failure);
        await Assert.That(fixture.Changes.HasObservers).IsFalse();
    }

    /// <summary>Verifies the end of the subscription stops the checks, also in the middle of one, and ignores later events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_StopsChecksAsync()
    {
        var time = new ManualTimeProvider();
        var probe = new FakeFileProbe();
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        using var changes = new ManualObservable<FileSystemChange>();
        var session = new ReadyFileSession(CreateRequest(ExistingFiles.Include), probe, time, observer);
        session.Start(changes);
        probe.Write(FileA, One);
        probe.Write(FileB, One);
        session.OnNext(new() { Kind = FileSystemChangeKind.Created, FullPath = FileA });
        session.OnNext(new() { Kind = FileSystemChangeKind.Created, FullPath = FileB });
        probe.OnProbe = _ =>
        {
            // A second timer event does not start a second check.
            session.Work();
            session.Dispose();
        };
        time.Advance(QuietPeriod);
        session.Dispose();
        session.OnNext(new() { Kind = FileSystemChangeKind.Created, FullPath = FileA });
        session.OnError(new IOException());
        session.OnCompleted();

        await Assert.That(probe.Probes.Count).IsEqualTo(One);
        await Assert.That(time.ActiveTimers).IsEqualTo(0);
        await Assert.That(changes.HasObservers).IsFalse();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Completed).IsFalse();
    }

    /// <summary>Creates the rules.</summary>
    /// <param name="existingFiles">Whether existing files are reported.</param>
    /// <returns>The rules.</returns>
    private static ReadyFileRequest CreateRequest(ExistingFiles existingFiles) =>
        new(new FileSystemMonitorOptions(Folder).WithFilters(Pattern), QuietPeriod, existingFiles);

    /// <summary>Creates a stream for a folder and its subfolders.</summary>
    /// <returns>The stream, which reports existing files.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Fixture CreateFixtureWithSubfolders() =>
        new(ExistingFiles.Include, new FileSystemMonitorOptions(Folder).WithSubdirectories().WithFilters(Pattern));

    /// <summary>Changes of a watcher that does some work before it watches, and that never reports anything.</summary>
    /// <param name="start">The work.</param>
    private sealed class StartingWatcher(Action start) : IObservable<FileSystemChange>
    {
        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<FileSystemChange> observer)
        {
            start();
            return Scope.Empty;
        }
    }

    /// <summary>A stream with files in memory.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The stream.</summary>
        private readonly IObservable<string> _stream;

        /// <summary>The subscription.</summary>
        private IDisposable? _subscription;

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class for one folder without subfolders.</summary>
        /// <param name="existingFiles">Whether existing files are reported.</param>
        internal Fixture(ExistingFiles existingFiles)
            : this(CreateRequest(existingFiles))
        {
        }

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="existingFiles">Whether existing files are reported.</param>
        /// <param name="options">The folder.</param>
        internal Fixture(ExistingFiles existingFiles, FileSystemMonitorOptions options)
            : this(new ReadyFileRequest(options, QuietPeriod, existingFiles))
        {
        }

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="request">The rules.</param>
        private Fixture(ReadyFileRequest request) => _stream = FileSystemMonitor.ObserveReadyFiles(request, Changes, Probe, Time);

        /// <summary>Gets the clock.</summary>
        internal ManualTimeProvider Time { get; } = new();

        /// <summary>Gets the files.</summary>
        internal FakeFileProbe Probe { get; } = new();

        /// <summary>Gets the changes.</summary>
        internal ManualObservable<FileSystemChange> Changes { get; } = new();

        /// <summary>Gets the observer.</summary>
        internal CoreInteropCoverageTests.RecordingObserver<string> Observer { get; } = new();

        /// <summary>Gets the reported paths.</summary>
        internal List<string> Values => Observer.Values;

        /// <inheritdoc />
        public void Dispose()
        {
            _subscription?.Dispose();
            Changes.Dispose();
        }

        /// <summary>Subscribes the observer until the fixture ends.</summary>
        internal void Observe() => _subscription = _stream.Subscribe(Observer);

        /// <summary>Publishes a change.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="path">The path.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Publish(FileSystemChangeKind kind, string path) => Changes.OnNext(new() { Kind = kind, FullPath = path });
    }
}
