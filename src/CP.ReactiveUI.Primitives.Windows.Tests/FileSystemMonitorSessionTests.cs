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

/// <summary>Verifies the changes of a watched folder with a watcher that the test controls.</summary>
public sealed class FileSystemMonitorSessionTests
{
    /// <summary>The watched folder.</summary>
    private const string Folder = @"C:\Import";

    /// <summary>The event id of the message about an unavailable folder.</summary>
    private const int FolderUnavailableEventId = 3100;

    /// <summary>The time between two attempts.</summary>
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(Ten);

    /// <summary>Verifies the paths are complete, and that names that do not match a pattern are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_MatchingNames_HaveFullPathAsync()
    {
        var fixture = new Fixture(new FileSystemMonitorOptions(Folder).WithSubdirectories().WithFilters("*.csv", "*.txt"));
        using var subscription = fixture.Observe();
        fixture.Sink.OnChanged(FileSystemChangeKind.Created, "ignored.tmp");
        fixture.Sink.OnChanged(FileSystemChangeKind.Created, "a.CSV");
        fixture.Sink.OnChanged(FileSystemChangeKind.Changed, @"Sub.csv\ignored.tmp");
        fixture.Sink.OnChanged(FileSystemChangeKind.Changed, null);
        fixture.Sink.OnChanged(FileSystemChangeKind.Deleted, @"Sub\b.txt");

        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Created, @"C:\Import\a.CSV"));
        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Deleted, @"C:\Import\Sub\b.txt"));
        await Assert.That(fixture.Watchers[0].IsStarted).IsTrue();
    }

    /// <summary>Verifies the root of a drive does not get a second separator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_RootOfDrive_HaveOneSeparatorAsync()
    {
        var fixture = new Fixture(new(@"C:\"));
        using var subscription = fixture.Observe();
        fixture.Sink.OnChanged(FileSystemChangeKind.Created, "a.csv");
        fixture.Sink.OnOverflow();

        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Created, @"C:\a.csv"));
        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Rescan, @"C:\"));
    }

    /// <summary>Verifies a renamed file is new or deleted for an observer that sees only one of the names.</summary>
    /// <param name="previousName">The previous name.</param>
    /// <param name="name">The name.</param>
    /// <param name="kind">The expected kind, or null when nothing is reported.</param>
    /// <param name="path">The expected path.</param>
    /// <param name="previousPath">The expected previous path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a.csv", "b.csv", FileSystemChangeKind.Renamed, @"C:\Import\b.csv", @"C:\Import\a.csv")]
    [Arguments("a.csv", "b.tmp", FileSystemChangeKind.Deleted, @"C:\Import\a.csv", null)]
    [Arguments("a.csv", null, FileSystemChangeKind.Deleted, @"C:\Import\a.csv", null)]
    [Arguments("a.tmp", "b.csv", FileSystemChangeKind.Created, @"C:\Import\b.csv", null)]
    [Arguments("", "b.csv", FileSystemChangeKind.Created, @"C:\Import\b.csv", null)]
    [Arguments("a.tmp", "b.tmp", FileSystemChangeKind.Rescan, Folder, null)]
    public async Task Renamed_Filters_DecideKindAsync(string? previousName, string? name, FileSystemChangeKind kind, string path, string? previousPath)
    {
        var fixture = new Fixture(new FileSystemMonitorOptions(Folder).WithFilters("*.csv"));
        using var subscription = fixture.Observe();
        fixture.Sink.OnRenamed(previousName, name);
        fixture.Sink.OnOverflow();

        await Assert.That(await fixture.Observer.NextAsync())
            .IsEqualTo(new() { Kind = kind, FullPath = path, PreviousFullPath = previousPath });
    }

    /// <summary>Verifies a failed watcher is replaced after the interval, and that its reason is in the log once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Failure_WatchesAgainAsync()
    {
        using var log = new RecordedLog();
        var fixture = new Fixture(new FileSystemMonitorOptions(Folder).WithRetryInterval(RetryInterval));
        using var subscription = fixture.Observe();
        var failure = new IOException("disconnected");
        fixture.Sink.OnFailed(failure);
        fixture.Sink.OnFailed(failure);

        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Unavailable, Folder));
        await Assert.That(fixture.Watchers[0].IsDisposed).IsTrue();

        // The first attempt fails with an exception, the second one with an event, and the third one works.
        fixture.OnStart = static _ => throw new DirectoryNotFoundException();
        fixture.Time.Advance(RetryInterval);
        fixture.OnStart = sink => sink.OnFailed(failure);
        fixture.Time.Advance(RetryInterval);
        fixture.OnStart = null;
        fixture.Time.Advance(RetryInterval);

        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Rescan, Folder));
        await Assert.That(fixture.Watchers.ConvertAll(static watcher => watcher.IsDisposed)).IsEquivalentTo([true, true, true, false], CollectionOrdering.Matching);
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
        var entries = log.Entries.FindAll(static entry => entry.EventId == FolderUnavailableEventId);
        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(entries[0].Exception).IsSameReferenceAs(failure);

        fixture.Sink.OnFailed(failure);
        await Assert.That(await fixture.Observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Unavailable, Folder));
    }

    /// <summary>Verifies a folder that cannot be watched at the start ends the stream, and that a new observer can try again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedStart_EndsStreamAsync()
    {
        var fixture = new Fixture(new(Folder)) { OnStart = static _ => throw new DirectoryNotFoundException() };
        using var subscription = fixture.Observe();
        var error = await fixture.Observer.GetErrorAsync();

        await Assert.That(error).IsTypeOf<DirectoryNotFoundException>();
        await Assert.That(fixture.Watchers[0].IsDisposed).IsTrue();
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);

        fixture.OnStart = null;
        var observer = new QueueObserver<FileSystemChange>();
        using var newSubscription = fixture.Stream.Subscribe(observer);
        fixture.Sink.OnOverflow();
        await Assert.That(await observer.NextAsync()).IsEqualTo(Change(FileSystemChangeKind.Rescan, Folder));
    }

    /// <summary>Verifies a watcher that reports a failure while it starts for the first time ends the stream too. Waiting would not help.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailureDuringStart_EndsStreamAsync()
    {
        var failure = new NativeWin32Exception(One);
        var fixture = new Fixture(new(Folder)) { OnStart = sink => sink.OnFailed(failure) };
        using var subscription = fixture.Observe();
        var error = await fixture.Observer.GetErrorAsync();

        await Assert.That(error).IsSameReferenceAs(failure);
        await Assert.That(fixture.Watchers[0].IsDisposed).IsTrue();
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
        await Assert.That(fixture.Observer.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the end of the subscription stops the watcher, its events, and the attempts to watch again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_StopsEverythingAsync()
    {
        var fixture = new Fixture(new(Folder));
        fixture.Observe().Dispose();
        fixture.Sink.OnChanged(FileSystemChangeKind.Created, "a.csv");
        fixture.Sink.OnFailed(new IOException());

        await Assert.That(fixture.Watchers[0].IsDisposed).IsTrue();
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
        await Assert.That(fixture.Observer.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the end of the subscription stops the attempts to watch an unavailable folder again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_UnavailableFolder_StopsAttemptsAsync()
    {
        var fixture = new Fixture(new FileSystemMonitorOptions(Folder).WithRetryInterval(RetryInterval));
        var subscription = fixture.Observe();
        fixture.Sink.OnFailed(new IOException());
        var timersBefore = fixture.Time.ActiveTimers;
        subscription.Dispose();
        var timersAfterwards = fixture.Time.ActiveTimers;
        fixture.Time.Advance(RetryInterval);

        await Assert.That(timersBefore).IsEqualTo(One);
        await Assert.That(timersAfterwards).IsEqualTo(0);
        await Assert.That(fixture.Watchers.Count).IsEqualTo(One);
    }

    /// <summary>Verifies a subscription that ends during an attempt releases the new watcher.</summary>
    /// <param name="hasFailed">Whether the attempt also fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Dispose_DuringAttempt_ReleasesWatcherAsync(bool hasFailed)
    {
        var fixture = new Fixture(new(Folder));
        var subscription = fixture.Observe();
        fixture.Sink.OnFailed(new IOException());
        fixture.OnCreate = subscription.Dispose;
        fixture.OnStart = hasFailed ? static _ => throw new IOException() : null;
        fixture.Time.Advance(TimeSpan.FromSeconds(Five));

        await Assert.That(fixture.Watchers.Count).IsEqualTo(Two);
        await Assert.That(fixture.Watchers[One].IsDisposed).IsTrue();
        await Assert.That(fixture.Time.ActiveTimers).IsEqualTo(0);
    }

    /// <summary>Verifies the changes for an observer that is much too slow become one request to read the folder again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SlowObserver_FullQueue_ReportsRescanAsync()
    {
        var fixture = new Fixture(new(Folder));
        using var isReceived = new ManualResetEventSlim();
        using var mayContinue = new ManualResetEventSlim();
        using var subscription = fixture.Stream.Subscribe(change =>
        {
            isReceived.Set();
            mayContinue.Wait();
            fixture.Observer.OnNext(change);
        });
        fixture.Sink.OnChanged(FileSystemChangeKind.Created, "first");
        isReceived.Wait();
        for (var number = 0; number <= FileSystemMonitorSession.MaximumQueueLength; number++)
        {
            fixture.Sink.OnChanged(FileSystemChangeKind.Changed, "lost");
        }

        fixture.Sink.OnChanged(FileSystemChangeKind.Created, "last");
        mayContinue.Set();

        await Assert.That((await fixture.Observer.NextAsync()).FullPath).IsEqualTo(@"C:\Import\first");
        await Assert.That((await fixture.Observer.NextAsync()).Kind).IsEqualTo(FileSystemChangeKind.Rescan);
        await Assert.That((await fixture.Observer.NextAsync()).FullPath).IsEqualTo(@"C:\Import\lost");
        await Assert.That((await fixture.Observer.NextAsync()).FullPath).IsEqualTo(@"C:\Import\last");
    }

    /// <summary>Creates a change.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="path">The path.</param>
    /// <returns>The change.</returns>
    private static FileSystemChange Change(FileSystemChangeKind kind, string path) => new() { Kind = kind, FullPath = path };

    /// <summary>A stream with a manual clock and watchers.</summary>
    private sealed class Fixture
    {
        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="options">The folder.</param>
        internal Fixture(FileSystemMonitorOptions options) => Stream = FileSystemMonitor.ObserveChanges(options, Create, Time);

        /// <summary>Gets the clock.</summary>
        internal ManualTimeProvider Time { get; } = new();

        /// <summary>Gets the stream.</summary>
        internal IObservable<FileSystemChange> Stream { get; }

        /// <summary>Gets the observer.</summary>
        internal QueueObserver<FileSystemChange> Observer { get; } = new();

        /// <summary>Gets the watchers.</summary>
        internal List<FakeDirectoryWatcher> Watchers { get; } = [];

        /// <summary>Gets the receiver of the last watcher.</summary>
        internal IDirectoryWatcherSink Sink => Watchers[Watchers.Count - 1].Sink;

        /// <summary>Gets or sets the work when a watcher is created.</summary>
        internal Action? OnCreate { get; set; }

        /// <summary>Gets or sets the work when a watcher starts.</summary>
        internal Action<IDirectoryWatcherSink>? OnStart { get; set; }

        /// <summary>Subscribes the observer.</summary>
        /// <returns>The subscription.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IDisposable Observe() => Stream.Subscribe(Observer);

        /// <summary>Creates a watcher.</summary>
        /// <param name="options">The folder.</param>
        /// <param name="sink">Receives the events.</param>
        /// <returns>The watcher.</returns>
        private FakeDirectoryWatcher Create(FileSystemMonitorOptions options, IDirectoryWatcherSink sink)
        {
            OnCreate?.Invoke();
            var watcher = new FakeDirectoryWatcher(sink, OnStart);
            Watchers.Add(watcher);
            return watcher;
        }
    }
}
