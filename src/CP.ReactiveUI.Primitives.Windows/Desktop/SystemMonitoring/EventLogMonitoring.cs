// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads and observes Windows event logs.</summary>
/// <remarks>
/// Only Admin and Operational channels can be observed. Windows has no subscription for Analytic and Debug channels. A missing log gives an
/// <see cref="System.Diagnostics.Eventing.Reader.EventLogNotFoundException"/>, a log that needs more rights, for example <c>Security</c>
/// without elevation, an <see cref="UnauthorizedAccessException"/>, and a wrong query an
/// <see cref="System.Diagnostics.Eventing.Reader.EventLogException"/>. No window and no message loop are needed, so this works in services
/// and in console applications.
/// </remarks>
public static class EventLogMonitoring
{
    /// <summary>The event logs of this computer.</summary>
    private static readonly EventLogSource Source = new();

    /// <summary>Observes the events that are written after the subscription.</summary>
    /// <param name="filter">The events to select.</param>
    /// <returns>A cold stream. It has no first value, and it ends only with an error.</returns>
    /// <exception cref="ArgumentNullException">The filter is null.</exception>
    /// <remarks>
    /// The subscription starts on the subscribing thread, so every event after it is delivered. The values arrive on a thread pool thread,
    /// one at a time. Events that arrive faster than the observer handles them wait in memory.
    /// </remarks>
    public static IObservable<EventLogItem> Observe(EventLogFilter filter)
    {
        Throw.IfNull(filter, nameof(filter));
        return ReactiveSignal.Create<EventLogItem>(observer => EventLogSubscription.Start(Source, filter, observer));
    }

    /// <summary>Delivers the events after a stored position, oldest first, and then the new events. No event is lost or repeated between the two.</summary>
    /// <param name="filter">The events to select.</param>
    /// <param name="bookmark">The stored <see cref="EventLogItem.Bookmark"/>, or null to start with the oldest event.</param>
    /// <returns>A cold stream, which ends only with an error.</returns>
    /// <exception cref="ArgumentNullException">The filter is null.</exception>
    /// <remarks>
    /// The stored events arrive on a thread of the subscription, and the new ones on a thread pool thread, one at a time. New events that
    /// arrive faster than the observer handles them wait in memory. The filter can differ from the one that selected the event of the
    /// position. When this event no longer exists, for example because the log was cleared, the stream continues with the next event.
    /// </remarks>
    public static IObservable<EventLogItem> ObserveAfter(EventLogFilter filter, string? bookmark)
    {
        Throw.IfNull(filter, nameof(filter));
        return ReactiveSignal.Create<EventLogItem>(observer => EventLogSubscription.StartAfter(Source, filter, bookmark, observer));
    }

    /// <summary>Reads existing events, newest first.</summary>
    /// <param name="filter">The events to select.</param>
    /// <param name="maximumCount">The largest number of events to read.</param>
    /// <returns>The events.</returns>
    /// <exception cref="ArgumentNullException">The filter is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The number is not positive.</exception>
    /// <remarks>
    /// The call reads on the calling thread. The text of a message can take milliseconds, so set
    /// <see cref="EventLogFilter.IncludesMessages"/> to <see langword="false"/> for a long list.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<EventLogItem> Read(EventLogFilter filter, int maximumCount) => Read(Source, filter, maximumCount);

    /// <summary>Reads existing events of a source, newest first.</summary>
    /// <param name="source">Opens the reader.</param>
    /// <param name="filter">The events to select.</param>
    /// <param name="maximumCount">The largest number of events to read.</param>
    /// <returns>The events.</returns>
    internal static List<EventLogItem> Read(IEventLogSource source, EventLogFilter filter, int maximumCount)
    {
        Throw.IfNull(filter, nameof(filter));
        Throw.IfNegativeOrZero(maximumCount, nameof(maximumCount));

        List<EventLogItem> items = [];
        using var reader = source.OpenReader(filter, null, true);
        while (items.Count < maximumCount && reader.Read() is { } item)
        {
            items.Add(item);
        }

        return items;
    }
}
