// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.Eventing.Reader;
using System.Security.Principal;
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the filters, the copy of an event, and the order of stored and new events.</summary>
public sealed class EventLogMonitoringTests
{
    /// <summary>The log of the tests.</summary>
    private const string LogName = "Application";

    /// <summary>The position of the first event.</summary>
    private const string First = "<BookmarkList><Bookmark Channel=\"Application\" RecordId=\"1\" IsCurrent=\"true\" /></BookmarkList>";

    /// <summary>The position of the second event.</summary>
    private const string Second = "<BookmarkList><Bookmark Channel=\"Application\" RecordId=\"2\" IsCurrent=\"true\" /></BookmarkList>";

    /// <summary>The position of the third event.</summary>
    private const string Third = "<BookmarkList><Bookmark Channel=\"Application\" RecordId=\"3\" IsCurrent=\"true\" /></BookmarkList>";

    /// <summary>A level that only one provider defines.</summary>
    private const byte CustomLevel = 200;

    /// <summary>The positions, whose indexes are one less than the record numbers.</summary>
    private static readonly string[] Positions = [First, Second, Third];

    /// <summary>The filter of the tests.</summary>
    private static readonly EventLogFilter Filter = new(LogName);

    /// <summary>The longest time to wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the queries of the filters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Filter_Factories_CreateQueriesAsync()
    {
        await Assert.That(Filter).IsEqualTo(new(LogName, "*") { IncludesMessages = true });
        await Assert.That(EventLogFilter.ForSeverity(LogName, EventLogSeverity.Critical).Query).IsEqualTo("*[System[Level >= 1 and Level <= 1]]");
        await Assert.That(EventLogFilter.ForSeverity(LogName, EventLogSeverity.Warning).Query).IsEqualTo("*[System[Level >= 1 and Level <= 3]]");
        await Assert.That(EventLogFilter.ForSeverity(LogName, EventLogSeverity.Information).Query).IsEqualTo("*[System[Level <= 4]]");
        await Assert.That(EventLogFilter.ForSeverity(LogName, EventLogSeverity.Verbose).Query).IsEqualTo("*[System[Level <= 5]]");
        await Assert.That(EventLogFilter.ForProvider(LogName, "My Provider")).IsEqualTo(new(LogName, "*[System[Provider[@Name=\"My Provider\"]]]"));
    }

    /// <summary>Verifies invalid arguments are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arguments_Invalid_AreRejectedAsync()
    {
        await Assert.That(static () => EventLogFilter.ForSeverity(LogName, EventLogSeverity.None)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => EventLogFilter.ForSeverity(LogName, EventLogSeverity.Verbose + 1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => EventLogFilter.ForSeverity(" ", EventLogSeverity.Error)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => EventLogFilter.ForProvider(null!, LogName)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EventLogFilter.ForProvider(LogName, string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => EventLogFilter.ForProvider(LogName, "a\"b")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => EventLogMonitoring.Observe(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EventLogMonitoring.ObserveAfter(null!, null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EventLogMonitoring.Read(null!, One)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EventLogMonitoring.Read(Filter, 0)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the text of a position survives the conversion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bookmark_Text_RoundTripsAsync()
    {
        await Assert.That(EventLogBookmark.Create(null)).IsNull();
        await Assert.That(EventLogBookmark.GetText(EventLogBookmark.Create(First)!)).IsEqualTo(First);
        await Assert.That(EventLogBookmark.GetText(EventLogBookmark.Create(First.Replace("<BookmarkList>", "<BookmarkList Direction=\"backward\">"))!)).IsEqualTo(First);
    }

    /// <summary>Verifies a position covers its event and the earlier ones of the same log.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bookmark_Covers_ComparesRecordsOfTheSameLogAsync()
    {
        const string Position = "<BookmarkList><Bookmark Channel=\"System\" RecordId=\"9\" /><Bookmark Channel=\"application\" RecordId=\"2\" IsCurrent=\"true\" /></BookmarkList>";

        await Assert.That(EventLogBookmark.Covers(Position, CreateItem(First))).IsTrue();
        await Assert.That(EventLogBookmark.Covers(Position, CreateItem(Second))).IsTrue();
        await Assert.That(EventLogBookmark.Covers(Position, CreateItem(Third))).IsFalse();
        await Assert.That(EventLogBookmark.Covers(Position, new() { LogName = "Setup", RecordId = One })).IsFalse();
        await Assert.That(EventLogBookmark.Covers(Position, new() { LogName = LogName })).IsFalse();
    }

    /// <summary>Verifies an event is copied with every field and released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Take_CompleteRecord_CopiesFieldsAsync()
    {
        var time = new DateTime(OneThousandNineHundredTwenty, One, Two, Three, Four, Five, DateTimeKind.Local);
        var user = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        using var record = new FakeRecord { FakeLevel = (byte)EventLogSeverity.Warning, FakeTime = time, FakeUser = user };

        var item = EventLogSource.Take(record, true);

        await Assert.That(item.EventId).IsEqualTo(One);
        await Assert.That(item.RecordId).IsEqualTo(Two);
        await Assert.That(item.Severity).IsEqualTo(EventLogSeverity.Warning);
        await Assert.That(item.ProviderName).IsEqualTo("provider");
        await Assert.That(item.LogName).IsEqualTo(LogName);
        await Assert.That(item.MachineName).IsEqualTo("machine");
        await Assert.That(item.TimeCreated).IsEqualTo(new DateTimeOffset(time));
        await Assert.That(item.ProcessId).IsEqualTo(Three);
        await Assert.That(item.ThreadId).IsEqualTo(Four);
        await Assert.That(item.UserSid).IsEqualTo("S-1-5-18");
        await Assert.That(item.Message).IsEqualTo("message");
        await Assert.That(item.Properties.Count).IsEqualTo(0);
        await Assert.That(record.PropertyReads).IsEqualTo(One);
        await Assert.That(item.Bookmark).IsEqualTo(First);
        await Assert.That(record.Releases).IsEqualTo(One);
    }

    /// <summary>Verifies an event without optional values, and messages that Windows cannot provide.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Take_IncompleteRecord_HasNoValuesAsync()
    {
        using var record = new FakeRecord { MessageFailure = new EventLogException() };
        var withoutText = EventLogSource.Take(record, false);
        var withoutProvider = EventLogSource.Take(record, true);
        record.MessageFailure = new UnauthorizedAccessException();
        record.FakeLevel = CustomLevel;
        var withoutAccess = EventLogSource.Take(record, true);

        await Assert.That(withoutText.Severity).IsEqualTo(EventLogSeverity.None);
        await Assert.That(withoutText.TimeCreated).IsNull();
        await Assert.That(withoutText.UserSid).IsNull();
        await Assert.That(withoutText.Message).IsNull();
        await Assert.That(withoutProvider.Message).IsNull();
        await Assert.That(withoutAccess.Message).IsNull();
        await Assert.That(withoutAccess.Severity).IsEqualTo(EventLogSeverity.None);
    }

    /// <summary>Verifies an event, a failed watcher and an event that cannot be read reach the right receiver.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Forward_Results_ReachTheirReceiverAsync()
    {
        List<EventLogItem> items = [];
        List<Exception> errors = [];
        var watcherFailure = new EventLogException();
        var recordFailure = new InvalidOperationException();
        using var record = new FakeRecord();

        EventLogSource.Forward(record, null, false, items.Add, errors.Add);
        EventLogSource.Forward(null, watcherFailure, false, items.Add, errors.Add);
        record.MessageFailure = recordFailure;
        EventLogSource.Forward(record, null, true, items.Add, errors.Add);

        await Assert.That(items.Count).IsEqualTo(One);
        await Assert.That(errors.Count).IsEqualTo(Two);
        await Assert.That(errors[0]).IsSameReferenceAs(watcherFailure);
        await Assert.That(errors[1]).IsSameReferenceAs(recordFailure);
    }

    /// <summary>Verifies the read stops at the requested number and at the end of the log.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_Events_StopsAtLimitAndEndAsync()
    {
        var source = new FakeSource(First, Second);
        var limited = EventLogMonitoring.Read(source, Filter, One);
        var complete = EventLogMonitoring.Read(source, Filter, Ten);

        await Assert.That(limited.ConvertAll(static item => item.Bookmark)).IsEquivalentTo([First], CollectionOrdering.Matching);
        await Assert.That(complete.ConvertAll(static item => item.Bookmark)).IsEquivalentTo([First, Second], CollectionOrdering.Matching);
        await Assert.That(source.ReaderRequests).IsEquivalentTo([(null, true), ((string?)null, true)]);
        await Assert.That(source.ReaderReleases).IsEqualTo(Two);
    }

    /// <summary>Verifies the stream of new events needs no position, and releases its watcher.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_NewEvents_AreDeliveredAsync()
    {
        var source = new FakeSource();
        var recorder = new SnapshotRecorder<EventLogItem>();
        var subscription = EventLogSubscription.Start(source, Filter, recorder);
        source.Next(First);
        _ = await recorder.WaitForValuesAsync(One);
        await Assert.That(recorder.IsThreadPoolThread).IsTrue();
        subscription.Dispose();
        subscription.Dispose();
        source.Next(Second);
        source.Fail(new EventLogException());

        await Assert.That(source.WatcherRequests).IsEquivalentTo([((string?)null, false)]);
        await Assert.That(source.WaitForRelease()).IsTrue();
        await Assert.That(Array.ConvertAll(recorder.Values, static item => item.Bookmark)).IsEquivalentTo([First], CollectionOrdering.Matching);
        await Assert.That(recorder.Error).IsNull();
    }

    /// <summary>Verifies a slow observer neither holds the watcher nor gets two calls at the same time, and that an error comes after the earlier events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_SlowObserver_GetsOneCallAtATimeAsync()
    {
        using var entered = new ManualResetEventSlim();
        using var leave = new ManualResetEventSlim();
        var failure = new EventLogException();
        var active = 0;
        var overlaps = 0;
        var recorder = new SnapshotRecorder<EventLogItem>
        {
            OnValue = _ =>
            {
                overlaps += Interlocked.Increment(ref active) - 1;
                entered.Set();
                overlaps += leave.Wait(Timeout) ? 0 : One;
                Volatile.Write(ref active, 0);
            },
        };
        var source = new FakeSource();
        var wasEntered = false;
        source.OnStart = () =>
        {
            source.Next(First);
            wasEntered = entered.Wait(Timeout);
            source.Next(Second);
            throw failure;
        };
        using var subscription = EventLogSubscription.Start(source, Filter, recorder);

        await Assert.That(wasEntered).IsTrue();
        await Assert.That(recorder.Values.Length).IsEqualTo(One);
        await Assert.That(recorder.Error).IsNull();
        leave.Set();
        await recorder.WaitForEndAsync();
        await Assert.That(Array.ConvertAll(recorder.Values, static item => item.Bookmark)).IsEquivalentTo([First, Second], CollectionOrdering.Matching);
        await Assert.That(recorder.Error).IsSameReferenceAs(failure);
        await Assert.That(overlaps).IsEqualTo(0);
        await Assert.That(source.WaitForRelease()).IsTrue();
    }

    /// <summary>Verifies the failure of a running watcher reaches the observer once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_FailedWatcher_EndsWithErrorAsync()
    {
        var source = new FakeSource();
        var recorder = new SnapshotRecorder<EventLogItem>();
        var failure = new EventLogException();
        using var subscription = EventLogSubscription.Start(source, Filter, recorder);
        source.Fail(failure);
        source.Fail(new EventLogException());
        await recorder.WaitForEndAsync();

        await Assert.That(source.WaitForRelease()).IsTrue();
        await Assert.That(recorder.Error).IsSameReferenceAs(failure);
        await Assert.That(source.WaitForRelease()).IsTrue();
    }

    /// <summary>Verifies a watcher that cannot be opened or started ends the stream, and is released when it exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_RefusedWatcher_EndsWithErrorAsync()
    {
        var failure = new EventLogNotFoundException();
        var unopened = new FakeSource { OnOpenWatcher = () => throw failure };
        var unstarted = new FakeSource { OnStart = () => throw failure };
        var first = new SnapshotRecorder<EventLogItem>();
        var second = new SnapshotRecorder<EventLogItem>();
        using var firstSubscription = EventLogSubscription.Start(unopened, Filter, first);
        using var secondSubscription = EventLogSubscription.Start(unstarted, Filter, second);

        await Assert.That(first.Error).IsSameReferenceAs(failure);
        await Assert.That(second.Error).IsSameReferenceAs(failure);
        await Assert.That(unopened.WatcherReleases).IsEqualTo(0);
        await Assert.That(unstarted.WaitForRelease()).IsTrue();
    }

    /// <summary>Verifies an observer that throws loses its subscription, and that a watcher is released only after its start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_EndDuringStart_ReleasesTheWatcherAfterwardsAsync()
    {
        var source = new FakeSource();
        var releasesDuringStart = -1;
        var recorder = new SnapshotRecorder<EventLogItem> { OnValue = static _ => throw new InvalidOperationException() };
        source.OnStart = () =>
        {
            source.Next(First);
            source.Next(Second);
            _ = SpinWait.SpinUntil(() => recorder.Error is not null, Timeout);
            releasesDuringStart = source.WatcherReleases;
        };
        using var subscription = EventLogSubscription.Start(source, Filter, recorder);

        await Assert.That(releasesDuringStart).IsEqualTo(0);
        await Assert.That(source.WaitForRelease()).IsTrue();
        await Assert.That(recorder.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(recorder.Values.Length).IsEqualTo(One);
    }

    /// <summary>Verifies stored events come first, without the event of the position, and the watcher continues after the last one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAfter_StoredEvents_ContinuesWithoutGapAsync()
    {
        var source = new FakeSource(First, Second);
        var recorder = new SnapshotRecorder<EventLogItem>();
        using (EventLogSubscription.StartAfter(source, Filter, First, recorder))
        {
            _ = await recorder.WaitForValuesAsync(One);
            await Assert.That(source.WaitForStart()).IsTrue();
            source.Next(Third);
            var values = await recorder.WaitForValuesAsync(Two);

            await Assert.That(Array.ConvertAll(values, static item => item.Bookmark)).IsEquivalentTo([Second, Third], CollectionOrdering.Matching);
            await Assert.That(source.ReaderRequests).IsEquivalentTo([((string?)First, false)]);
            await Assert.That(source.WatcherRequests).IsEquivalentTo([((string?)Second, false)]);
        }

        await Assert.That(source.WaitForRelease()).IsTrue();
    }

    /// <summary>Verifies the last event before a position of another filter is not repeated, and the watcher continues after it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAfter_NothingAfterThePosition_RepeatsNoEventAsync()
    {
        var source = new FakeSource(First);
        var recorder = new SnapshotRecorder<EventLogItem>();
        using var subscription = EventLogSubscription.StartAfter(source, Filter, Third, recorder);

        await Assert.That(source.WaitForStart()).IsTrue();
        await Assert.That(recorder.Values.Length).IsEqualTo(0);
        await Assert.That(source.WatcherRequests).IsEquivalentTo([((string?)First, false)]);
    }

    /// <summary>Verifies only the first event can be a repetition. The record numbers can be lower than the position when the log started again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAfter_LowerRecordNumbers_SkipsOnlyTheFirstEventAsync()
    {
        var source = new FakeSource(First, Second);
        var recorder = new SnapshotRecorder<EventLogItem>();
        using var subscription = EventLogSubscription.StartAfter(source, Filter, Third, recorder);

        await Assert.That(source.WaitForStart()).IsTrue();
        await Assert.That(Array.ConvertAll(recorder.Values, static item => item.Bookmark)).IsEquivalentTo([Second], CollectionOrdering.Matching);
        await Assert.That(source.WatcherRequests).IsEquivalentTo([((string?)Second, false)]);
    }

    /// <summary>Verifies an empty log without a position is watched from its first event, so that no event is lost.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAfter_EmptyLog_ReadsExistingEventsAsync()
    {
        var source = new FakeSource();
        using var subscription = EventLogSubscription.StartAfter(source, Filter, null, new SnapshotRecorder<EventLogItem>());

        await Assert.That(source.WaitForStart()).IsTrue();
        await Assert.That(source.WatcherRequests).IsEquivalentTo([((string?)null, true)]);
    }

    /// <summary>Verifies a log that cannot be read ends the stream, and is not watched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAfter_RefusedReader_EndsWithErrorAsync()
    {
        var failure = new UnauthorizedAccessException();
        var source = new FakeSource { OnOpenReader = () => throw failure };
        var recorder = new SnapshotRecorder<EventLogItem>();
        using var subscription = EventLogSubscription.StartAfter(source, Filter, null, recorder);
        await recorder.WaitForEndAsync();

        await Assert.That(recorder.Error).IsSameReferenceAs(failure);
        await Assert.That(source.WatcherRequests.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the end during the stored events stops the read, and no watcher starts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAfter_EndDuringStoredEvents_StopsAsync()
    {
        var source = new FakeSource(First, Second);
        var recorder = new SnapshotRecorder<EventLogItem> { OnValue = static _ => throw new InvalidOperationException() };
        using var subscription = EventLogSubscription.StartAfter(source, Filter, null, recorder);

        await Assert.That(SpinWait.SpinUntil(() => source.ReaderReleases == One, Timeout)).IsTrue();
        await Assert.That(recorder.Values.Length).IsEqualTo(One);
        await Assert.That(source.WatcherRequests.Count).IsEqualTo(0);
    }

    /// <summary>Creates an event of the log.</summary>
    /// <param name="bookmark">The position, which is one of the constants.</param>
    /// <returns>The event.</returns>
    private static EventLogItem CreateItem(string bookmark) => new() { LogName = LogName, RecordId = Array.IndexOf(Positions, bookmark) + One, Bookmark = bookmark };

    /// <summary>Provides events without Windows.</summary>
    /// <param name="stored">The positions of the stored events.</param>
    private sealed class FakeSource(params string[] stored) : IEventLogSource
    {
        /// <summary>The positions of the stored events.</summary>
        private readonly string[] _stored = stored;

        /// <summary>Receives the events of the watcher.</summary>
        private Action<EventLogItem> _next = static _ => { };

        /// <summary>Receives the error of the watcher.</summary>
        private Action<Exception> _failed = static _ => { };

        /// <summary>The number of starts.</summary>
        private int _starts;

        /// <summary>The number of released readers.</summary>
        private int _readerReleases;

        /// <summary>The number of released watchers.</summary>
        private int _watcherReleases;

        /// <summary>Gets or sets what happens before a reader opens.</summary>
        internal Action OnOpenReader { get; set; } = static () => { };

        /// <summary>Gets or sets what happens before a watcher opens.</summary>
        internal Action OnOpenWatcher { get; set; } = static () => { };

        /// <summary>Gets or sets what happens during the start of a watcher.</summary>
        internal Action OnStart { get; set; } = static () => { };

        /// <summary>Gets the position and the direction of each reader.</summary>
        internal List<(string? Bookmark, bool IsNewestFirst)> ReaderRequests { get; } = [];

        /// <summary>Gets the position and the start of each watcher.</summary>
        internal List<(string? Bookmark, bool ReadsExisting)> WatcherRequests { get; } = [];

        /// <summary>Gets the number of released readers.</summary>
        internal int ReaderReleases => Volatile.Read(ref _readerReleases);

        /// <summary>Gets the number of released watchers.</summary>
        internal int WatcherReleases => Volatile.Read(ref _watcherReleases);

        /// <inheritdoc />
        public IEventLogItemReader OpenReader(EventLogFilter filter, string? bookmark, bool newestFirst)
        {
            OnOpenReader();
            ReaderRequests.Add((bookmark, newestFirst));
            return new FakeReader(this);
        }

        /// <inheritdoc />
        public IEventLogItemWatcher OpenWatcher(EventLogFilter filter, string? bookmark, bool readsExisting, Action<EventLogItem> next, Action<Exception> failed)
        {
            OnOpenWatcher();
            WatcherRequests.Add((bookmark, readsExisting));
            (_next, _failed) = (next, failed);
            return new FakeWatcher(this);
        }

        /// <summary>Delivers a new event.</summary>
        /// <param name="bookmark">The position of the event.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Next(string bookmark) => _next(CreateItem(bookmark));

        /// <summary>Reports a failed watcher.</summary>
        /// <param name="error">The error.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception error) => _failed(error);

        /// <summary>Waits until the watcher has started.</summary>
        /// <returns>Whether it started in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForStart() => SpinWait.SpinUntil(() => Volatile.Read(ref _starts) == One, Timeout);

        /// <summary>Waits until the watcher is released.</summary>
        /// <returns>Whether it was released once in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForRelease() => SpinWait.SpinUntil(() => WatcherReleases == One, Timeout);

        /// <summary>Reads the stored events.</summary>
        /// <param name="source">The source.</param>
        private sealed class FakeReader(FakeSource source) : IEventLogItemReader
        {
            /// <summary>The index of the last event.</summary>
            private int _index = -1;

            /// <inheritdoc />
            public void Dispose() => _ = Interlocked.Increment(ref source._readerReleases);

            /// <inheritdoc />
            public EventLogItem? Read()
            {
                _index++;
                return _index < source._stored.Length ? CreateItem(source._stored[_index]) : null;
            }
        }

        /// <summary>Records the start and the release.</summary>
        /// <param name="source">The source.</param>
        private sealed class FakeWatcher(FakeSource source) : IEventLogItemWatcher
        {
            /// <inheritdoc />
            public void Dispose() => _ = Interlocked.Increment(ref source._watcherReleases);

            /// <inheritdoc />
            public void Start()
            {
                source.OnStart();
                _ = Interlocked.Increment(ref source._starts);
            }
        }
    }

    /// <summary>An event without Windows.</summary>
    private sealed class FakeRecord : EventRecord
    {
        /// <inheritdoc />
        public override Guid? ActivityId => null;

        /// <inheritdoc />
        public override EventBookmark Bookmark => EventLogBookmark.Create(First)!;

        /// <inheritdoc />
        public override int Id => One;

        /// <inheritdoc />
        public override long? Keywords => null;

        /// <inheritdoc />
        public override IEnumerable<string> KeywordsDisplayNames => [];

        /// <inheritdoc />
        public override byte? Level => FakeLevel;

        /// <inheritdoc />
        public override string LevelDisplayName => string.Empty;

        /// <inheritdoc />
        public override string LogName => EventLogMonitoringTests.LogName;

        /// <inheritdoc />
        public override string MachineName => "machine";

        /// <inheritdoc />
        public override short? Opcode => null;

        /// <inheritdoc />
        public override string OpcodeDisplayName => string.Empty;

        /// <inheritdoc />
        public override int? ProcessId => Three;

        /// <inheritdoc />
        public override IList<EventProperty> Properties
        {
            get
            {
                PropertyReads++;
                return [];
            }
        }

        /// <inheritdoc />
        public override Guid? ProviderId => null;

        /// <inheritdoc />
        public override string ProviderName => "provider";

        /// <inheritdoc />
        public override int? Qualifiers => null;

        /// <inheritdoc />
        public override long? RecordId => Two;

        /// <inheritdoc />
        public override Guid? RelatedActivityId => null;

        /// <inheritdoc />
        public override int? Task => null;

        /// <inheritdoc />
        public override string TaskDisplayName => string.Empty;

        /// <inheritdoc />
        public override int? ThreadId => Four;

        /// <inheritdoc />
        public override DateTime? TimeCreated => FakeTime;

        /// <inheritdoc />
        public override SecurityIdentifier? UserId => FakeUser;

        /// <inheritdoc />
        public override byte? Version => null;

        /// <summary>Gets or sets the level.</summary>
        internal byte? FakeLevel { get; set; }

        /// <summary>Gets the time.</summary>
        internal DateTime? FakeTime { get; init; }

        /// <summary>Gets the user.</summary>
        internal SecurityIdentifier? FakeUser { get; init; }

        /// <summary>Gets or sets the error of the message, or null.</summary>
        internal Exception? MessageFailure { get; set; }

        /// <summary>Gets the number of releases.</summary>
        internal int Releases { get; private set; }

        /// <summary>Gets how often the values were read, which is slow with a real event.</summary>
        internal int PropertyReads { get; private set; }

        /// <inheritdoc />
        public override string FormatDescription() => MessageFailure is null ? "message" : throw MessageFailure;

        /// <inheritdoc />
        public override string FormatDescription(IEnumerable<object>? values) => FormatDescription();

        /// <inheritdoc />
        public override string ToXml() => string.Empty;

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            Releases++;
            base.Dispose(disposing);
        }
    }
}
