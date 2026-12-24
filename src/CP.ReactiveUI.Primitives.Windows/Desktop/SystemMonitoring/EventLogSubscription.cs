// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Delivers events to one observer. The release of a watcher waits until the watcher has started.</summary>
internal sealed class EventLogSubscription : IDisposable
{
    /// <summary>The observer that receives the events.</summary>
    private readonly IObserver<EventLogItem> _observer;

    /// <summary>The watcher that has started. It is released once.</summary>
    private readonly AssignmentSlot _watcher = new();

    /// <summary>Whether the subscription has ended.</summary>
    private int _hasEnded;

    /// <summary>Initializes a new instance of the <see cref="EventLogSubscription"/> class.</summary>
    /// <param name="observer">The observer that receives the events.</param>
    private EventLogSubscription(IObserver<EventLogItem> observer) => _observer = observer;

    /// <summary>Ends the subscription without a notification.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _ = End();

    /// <summary>Watches the events that are written from now on. The watcher starts on this thread.</summary>
    /// <param name="source">Opens the watcher.</param>
    /// <param name="filter">The events to select.</param>
    /// <param name="observer">The observer that receives the events.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable Start(IEventLogSource source, EventLogFilter filter, IObserver<EventLogItem> observer)
    {
        EventLogSubscription subscription = new(observer);
        subscription.Watch(source, filter, null, false);
        return subscription;
    }

    /// <summary>Delivers the existing events after a position on a new thread, and then watches the new ones.</summary>
    /// <param name="source">Opens the reader and the watcher.</param>
    /// <param name="filter">The events to select.</param>
    /// <param name="bookmark">The position, or null for all events.</param>
    /// <param name="observer">The observer that receives the events.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable StartAfter(IEventLogSource source, EventLogFilter filter, string? bookmark, IObserver<EventLogItem> observer)
    {
        EventLogSubscription subscription = new(observer);
        _ = Task.Factory.StartNew(
            static state =>
            {
                var (target, source, filter, bookmark) = ((EventLogSubscription, IEventLogSource, EventLogFilter, string?))state!;
                target.Replay(source, filter, bookmark);
            },
            (subscription, source, filter, bookmark),
            CancellationToken.None,
            TaskCreationOptions.LongRunning | TaskCreationOptions.DenyChildAttach,
            TaskScheduler.Default);
        return subscription;
    }

    /// <summary>Releases a watcher on the thread pool, because the release waits for a delivery that is still running.</summary>
    /// <param name="watcher">The watcher.</param>
    private static void Release(IEventLogItemWatcher watcher) =>
        _ = ThreadPool.UnsafeQueueUserWorkItem(static state => ((IDisposable)state!).Dispose(), watcher);

    /// <summary>Delivers the existing events, and then watches from the last one.</summary>
    /// <param name="source">Opens the reader and the watcher.</param>
    /// <param name="filter">The events to select.</param>
    /// <param name="bookmark">The position, or null for all events.</param>
    private void Replay(IEventLogSource source, EventLogFilter filter, string? bookmark)
    {
        var last = bookmark;
        try
        {
            using var reader = source.OpenReader(filter, bookmark, false);
            while (Volatile.Read(ref _hasEnded) == 0 && reader.Read() is { } item)
            {
                // A reader that starts after the last event returns that event again.
                if (item.Bookmark == last)
                {
                    continue;
                }

                last = item.Bookmark;
                Next(item);
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
            return;
        }

        if (Volatile.Read(ref _hasEnded) == 0)
        {
            Watch(source, filter, last, last is null);
        }
    }

    /// <summary>Starts a watcher.</summary>
    /// <param name="source">Opens the watcher.</param>
    /// <param name="filter">The events to select.</param>
    /// <param name="bookmark">The position, or null.</param>
    /// <param name="readsExisting">Whether the watcher starts with the oldest event.</param>
    private void Watch(IEventLogSource source, EventLogFilter filter, string? bookmark, bool readsExisting)
    {
        try
        {
            var watcher = source.OpenWatcher(filter, bookmark, readsExisting, Next, Fail);
            try
            {
                watcher.Start();
            }
            finally
            {
                // An event can end the stream before the start returned. The watcher cannot be released that early, so the slot does it now.
                _watcher.Create(Scope.Create(watcher, Release));
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    /// <summary>Delivers an event. An observer that throws loses its subscription.</summary>
    /// <param name="item">The event.</param>
    private void Next(EventLogItem item)
    {
        if (Volatile.Read(ref _hasEnded) == 0 && !GuardedDelivery.TryNext(_observer, item))
        {
            Dispose();
        }
    }

    /// <summary>Ends the stream with an error.</summary>
    /// <param name="error">The error.</param>
    private void Fail(Exception error)
    {
        if (End())
        {
            GuardedDelivery.Error(_observer, error);
        }
    }

    /// <summary>Ends the subscription once and releases the watcher that has started.</summary>
    /// <returns>Whether this call ended it.</returns>
    private bool End()
    {
        if (Interlocked.Exchange(ref _hasEnded, 1) != 0)
        {
            return false;
        }

        _watcher.Dispose();
        return true;
    }
}
