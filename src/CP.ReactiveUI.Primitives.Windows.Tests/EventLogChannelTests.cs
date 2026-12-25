// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.Eventing.Reader;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the event logs of the computer.</summary>
public sealed class EventLogChannelTests
{
    /// <summary>The log, and the name of a source that exists in this log on every Windows computer.</summary>
    private const string LogName = "Application";

    /// <summary>The largest number of events to read.</summary>
    private const int MaximumCount = 5;

    /// <summary>The number of events in which a test looks for its own event. Other tests can write events at the same time.</summary>
    private const int SearchCount = 50;

    /// <summary>The longest time to wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The filter for the events of the tests.</summary>
    private static readonly EventLogFilter Filter = EventLogFilter.ForProvider(LogName, LogName);

    /// <summary>Verifies the newest events come first and have a position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_ApplicationLog_ReturnsNewestFirstAsync()
    {
        Write(CreateMarker());
        Write(CreateMarker());
        var items = EventLogMonitoring.Read(new(LogName), MaximumCount);

        await Assert.That(items.Count).IsBetween(Two, MaximumCount);
        for (var index = 0; index < items.Count; index++)
        {
            await Assert.That(items[index].LogName).IsEqualTo(LogName);
            await Assert.That(items[index].TimeCreated).IsNotNull();
            await Assert.That(items[index].Bookmark.Length > 0).IsTrue();
            await Assert.That(index == 0 || items[index - 1].RecordId > items[index].RecordId).IsTrue();
        }
    }

    /// <summary>Verifies a new event is delivered, and a stored position continues exactly after it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_NewEvent_CanBeContinuedAsync()
    {
        var first = CreateMarker();
        var second = CreateMarker();
        var recorder = new SnapshotRecorder<EventLogItem>();
        using (EventLogMonitoring.Observe(Filter).Subscribe(recorder))
        {
            await Assert.That(recorder.Error).IsNull();
            Write(first);
            await recorder.WaitForAsync(current => Array.Exists(current.Values, item => HasMarker(item, first)));
        }

        var position = Array.Find(recorder.Values, item => HasMarker(item, first))!;
        await Assert.That(position.ProviderName).IsEqualTo(LogName);
        await Assert.That(position.Severity).IsEqualTo(EventLogSeverity.Information);
        await Assert.That(EventLogBookmark.GetText(EventLogBookmark.Create(position.Bookmark)!)).IsEqualTo(position.Bookmark);

        var continued = new SnapshotRecorder<EventLogItem>();
        using (EventLogMonitoring.ObserveAfter(Filter, position.Bookmark).Subscribe(continued))
        {
            Write(second);
            await continued.WaitForAsync(current => Array.Exists(current.Values, item => HasMarker(item, second)));
        }

        await Assert.That(Array.Exists(continued.Values, item => item.RecordId <= position.RecordId)).IsFalse();
        await Assert.That(Array.FindAll(continued.Values, item => HasMarker(item, second)).Length).IsEqualTo(One);
    }

    /// <summary>Verifies the position of an event that was read newest first continues exactly after it, also before a new event exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAfter_PositionOfRead_DoesNotRepeatAsync()
    {
        var first = CreateMarker();
        var second = CreateMarker();
        Write(first);
        EventLogItem? position = null;
        await Assert.That(SpinWait.SpinUntil(() => TryFind(first, out position), Timeout)).IsTrue();
        await Assert.That(EventLogBookmark.Covers(position!.Bookmark, position)).IsTrue();

        var recorder = new SnapshotRecorder<EventLogItem>();
        using (EventLogMonitoring.ObserveAfter(Filter, position.Bookmark).Subscribe(recorder))
        {
            Write(second);
            await recorder.WaitForAsync(current => Array.Exists(current.Values, item => HasMarker(item, second)));
        }

        await Assert.That(recorder.Error).IsNull();
        await Assert.That(Array.Exists(recorder.Values, item => item.RecordId <= position.RecordId)).IsFalse();
        await Assert.That(Array.FindAll(recorder.Values, item => HasMarker(item, second)).Length).IsEqualTo(One);
    }

    /// <summary>Verifies a stored position also works while no event matches the filter, as after the log was cleared.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAfter_NoMatchingEvent_DeliversTheNextOneAsync()
    {
        var first = CreateMarker();
        var second = CreateMarker();
        Write(first);
        EventLogItem? position = null;
        await Assert.That(SpinWait.SpinUntil(() => TryFind(first, out position), Timeout)).IsTrue();

        var filter = new EventLogFilter(LogName, $"*[EventData[Data='{second}']]");
        using (var reader = new EventLogSource().OpenReader(filter, position!.Bookmark, false))
        {
            await Assert.That(reader.Read()).IsNull();
        }

        var recorder = new SnapshotRecorder<EventLogItem>();
        using (EventLogMonitoring.ObserveAfter(filter, position.Bookmark).Subscribe(recorder))
        {
            Write(second);
            _ = await recorder.WaitForValuesAsync(One);
        }

        await Assert.That(recorder.Error).IsNull();
        await Assert.That(recorder.Values.Length).IsEqualTo(One);
        await Assert.That(HasMarker(recorder.Values[0], second)).IsTrue();
    }

    /// <summary>Verifies a text that is no position ends the stream with an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAfter_InvalidPosition_EndsWithErrorAsync()
    {
        Write(CreateMarker());
        var recorder = new SnapshotRecorder<EventLogItem>();
        using var subscription = EventLogMonitoring.ObserveAfter(new(LogName), "no position").Subscribe(recorder);
        await recorder.WaitForEndAsync();

        await Assert.That(recorder.Error is EventLogException).IsTrue();
        await Assert.That(recorder.Values.Length).IsEqualTo(0);
    }

    /// <summary>Verifies a log that does not exist gives the documented error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_MissingLog_EndsWithErrorAsync()
    {
        var filter = new EventLogFilter($"CP.ReactiveUI.Primitives.Windows.Tests/{Guid.NewGuid():N}");
        var recorder = new SnapshotRecorder<EventLogItem>();
        using var subscription = EventLogMonitoring.Observe(filter).Subscribe(recorder);

        await Assert.That(recorder.Error).IsTypeOf<EventLogNotFoundException>();
        await Assert.That(() => EventLogMonitoring.Read(filter, One)).ThrowsExactly<EventLogNotFoundException>();
    }

    /// <summary>Verifies a wrong query gives an error during the subscription, and for a read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_WrongQuery_EndsWithErrorAsync()
    {
        var filter = new EventLogFilter(LogName, "*[");
        var recorder = new SnapshotRecorder<EventLogItem>();
        using var subscription = EventLogMonitoring.Observe(filter).Subscribe(recorder);

        await Assert.That(recorder.Error is EventLogException).IsTrue();
        await Assert.That(() => EventLogMonitoring.Read(filter, One)).Throws<EventLogException>();
    }

    /// <summary>Creates a text that no other event contains.</summary>
    /// <returns>The text.</returns>
    private static string CreateMarker() => $"CP.ReactiveUI.Primitives.Windows.Tests {Guid.NewGuid():N}";

    /// <summary>Writes an event of the tests.</summary>
    /// <param name="marker">The text of the event.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Write(string marker) => EventLog.WriteEntry(LogName, marker, EventLogEntryType.Information);

    /// <summary>Finds an event of the tests. Windows writes it shortly after the call that reports it.</summary>
    /// <param name="marker">The text of the event.</param>
    /// <param name="item">Receives the event, or null.</param>
    /// <returns>Whether the log contains the event.</returns>
    private static bool TryFind(string marker, out EventLogItem? item)
    {
        item = null;
        foreach (var candidate in EventLogMonitoring.Read(Filter, SearchCount))
        {
            item = HasMarker(candidate, marker) ? candidate : item;
        }

        return item is not null;
    }

    /// <summary>Determines whether an event contains a text.</summary>
    /// <param name="item">The event.</param>
    /// <param name="marker">The text.</param>
    /// <returns>Whether the text is the first value of the event.</returns>
    private static bool HasMarker(EventLogItem item, string marker) => item.Properties.Count > 0 && Equals(item.Properties[0], marker);
}
