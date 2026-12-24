// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the background loop that observes Citrix session events.</summary>
public sealed class CitrixWinFrameLifecycleTests
{
    /// <summary>The number of releases that disposal issues before it gives up.</summary>
    private const int MaximumFlushCount = 10;

    /// <summary>The longest time that a test waits for the loop.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies that every event in a mask is published once, and that empty and flush results are skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventMasksArePublishedAsTypedEventsAsync()
    {
        using var events = new FakeSystemEvents();
        var states = new Queue<ConnectStates?>([ConnectStates.Connected, ConnectStates.Active]);
        using var observer = new BlockingObserver();
        events.Return(EventMask.None);
        events.Return(WinFrame.FlushEvent);
        events.Return(EventMask.Create | EventMask.Connect | EventMask.Disconnect | EventMask.Logon | EventMask.Logoff | EventMask.StateChange);
        events.Return(EventMask.StateChange);
        using var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, states.Dequeue).ObserveLifecycleEvents().Subscribe(observer);

        await Assert.That(observer.Take()).IsTypeOf<CitrixConnectEvent>();
        await Assert.That(observer.Take()).IsTypeOf<CitrixDisconnectEvent>();
        await Assert.That(observer.Take()).IsTypeOf<CitrixLoginEvent>();
        await Assert.That(observer.Take()).IsTypeOf<CitrixLogoffEvent>();
        await Assert.That(((CitrixSessionStateChangeEvent)observer.Take()).PreviousState).IsNull();
        var change = (CitrixSessionStateChangeEvent)observer.Take();
        await Assert.That(change.PreviousState).IsEqualTo(ConnectStates.Connected);
        await Assert.That(change.CurrentState).IsEqualTo(ConnectStates.Active);
    }

    /// <summary>Verifies that disposal releases the wait again when the first release came too early.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposalRepeatsTheReleaseUntilTheLoopEndsAsync()
    {
        using var events = new FakeSystemEvents { RequiredFlushes = Three };
        using var observer = new BlockingObserver();
        var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => null).ObserveLifecycleEvents().Subscribe(observer);
        await Assert.That(events.WaitUntilWaiting(Timeout)).IsTrue();

        subscription.Dispose();

        await Assert.That(events.WaitUntilLoopEnded(Timeout)).IsTrue();
        await Assert.That(events.FlushCount).IsGreaterThanOrEqualTo(Three);

        var flushes = events.FlushCount;
        subscription.Dispose();
        await Assert.That(events.FlushCount).IsEqualTo(flushes);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies that disposal gives up after a limited number of releases while an observer keeps the loop busy.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposalDoesNotWaitForeverForABusyObserverAsync()
    {
        using var events = new FakeSystemEvents();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var observer = new BlockingObserver(() =>
        {
            entered.Set();
            release.Wait();
        });
        events.Return(EventMask.Logon);
        var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => null).ObserveLifecycleEvents().Subscribe(observer);
        await Assert.That(entered.Wait(Timeout)).IsTrue();

        subscription.Dispose();
        await Assert.That(events.FlushCount).IsEqualTo(MaximumFlushCount);

        release.Set();
        await Assert.That(events.WaitUntilLoopEnded(Timeout)).IsTrue();
    }

    /// <summary>Verifies that an observer can dispose its subscription while it handles an event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserverCanDisposeItsSubscriptionAsync()
    {
        using var events = new FakeSystemEvents();
        using var subscribed = new ManualResetEventSlim();
        IDisposable subscription = null;
        using var observer = new BlockingObserver(() =>
        {
            subscribed.Wait();
            subscription.Dispose();
        });
        events.Return(EventMask.Logon);
        subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => null).ObserveLifecycleEvents().Subscribe(observer);
        subscribed.Set();

        await Assert.That(observer.Take()).IsTypeOf<CitrixLoginEvent>();
        await Assert.That(events.WaitUntilLoopEnded(Timeout)).IsTrue();
        await Assert.That(events.FlushCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a failed wait is reported, and that disposal afterwards tolerates a WFAPI that cannot be used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailuresEndTheLoopAndDoNotEscapeDisposalAsync()
    {
        Exception[] failures =
        [
            new Win32Exception(),
            new DllNotFoundException(),
            new EntryPointNotFoundException(),
            new BadImageFormatException(),
        ];
        foreach (var failure in failures)
        {
            using var events = new FakeSystemEvents { FlushFailure = failure };
            using var observer = new BlockingObserver();
            events.Fail(failure);
            var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => null).ObserveLifecycleEvents().Subscribe(observer);
            await Assert.That(events.WaitUntilLoopEnded(Timeout)).IsTrue();

            subscription.Dispose();

            await Assert.That(observer.Error).IsSameReferenceAs(failure);
            await Assert.That(events.FlushCount).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that disposal does not hide a failure that WFAPI cannot cause.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnexpectedFailureEscapesDisposalAsync()
    {
        using var events = new FakeSystemEvents { FlushFailure = new InvalidOperationException() };
        using var observer = new BlockingObserver();
        events.Fail(new InvalidOperationException());
        var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => null).ObserveLifecycleEvents().Subscribe(observer);
        await Assert.That(events.WaitUntilLoopEnded(Timeout)).IsTrue();

        await Assert.That(() => subscription.Dispose()).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that the shared source is created once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedSourceIsCreatedOnceAsync() =>
        await Assert.That(CitrixWinFrameLifecycleEventSource.Instance).IsSameReferenceAs(CitrixWinFrameLifecycleEventSource.Instance);

    /// <summary>Verifies that a wait that fails because of the disposal is not reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailureAfterDisposalIsNotReportedAsync()
    {
        using var events = new FakeSystemEvents { ReleaseFailure = new Win32Exception() };
        using var observer = new BlockingObserver();
        var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => null).ObserveLifecycleEvents().Subscribe(observer);
        await Assert.That(events.WaitUntilWaiting(Timeout)).IsTrue();

        subscription.Dispose();

        await Assert.That(events.WaitUntilLoopEnded(Timeout)).IsTrue();
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies that a wait which reports only a logoff is published for the current session.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LogoffIsPublishedAsync()
    {
        using var events = new FakeSystemEvents();
        using var observer = new BlockingObserver();
        events.Return(EventMask.Logoff);
        using var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => ConnectStates.Active)
            .ObserveLifecycleEvents()
            .Subscribe(observer);

        var logoff = (CitrixLogoffEvent)observer.Take();
        await Assert.That(logoff.EventMask).IsEqualTo(EventMask.Logoff);
        await Assert.That(logoff.Session.SessionId).IsEqualTo(-1);
        await Assert.That(logoff.Session.ConnectState).IsEqualTo(ConnectStates.Active);
        await Assert.That(logoff.Session.UserName).IsNull();
        await Assert.That(logoff.Session.DomainName).IsNull();
        await Assert.That(logoff.Session.ClientName).IsNull();
        await Assert.That(logoff.Session.ClientAddress).IsNull();
    }

    /// <summary>Verifies that an event is published without a state when the state cannot be queried.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventIsPublishedWithoutAStateWhenTheQueryFailsAsync()
    {
        using var events = new FakeSystemEvents();
        using var observer = new BlockingObserver();
        events.Return(EventMask.StateChange);
        using var subscription = new CitrixWinFrameLifecycleEventSource(events.Wait, static () => throw new Win32Exception())
            .ObserveLifecycleEvents()
            .Subscribe(observer);

        await Assert.That(((CitrixSessionStateChangeEvent)observer.Take()).CurrentState).IsNull();
    }

    /// <summary>Plays the WFAPI function that waits for events, including its flush behavior.</summary>
    private sealed class FakeSystemEvents : IDisposable
    {
        /// <summary>The results of the coming waits.</summary>
        private readonly BlockingCollection<Func<EventMask>> _results = new();

        /// <summary>Signals that a wait has no result yet.</summary>
        private readonly ManualResetEventSlim _waiting = new();

        /// <summary>The thread that runs the loop.</summary>
        private Thread _loop;

        /// <summary>The number of flushes.</summary>
        private int _flushCount;

        /// <summary>Gets the number of flushes that a wait needs before it returns.</summary>
        internal int RequiredFlushes { get; init; } = 1;

        /// <summary>Gets the failure of a flush, or <see langword="null" />.</summary>
        internal Exception FlushFailure { get; init; }

        /// <summary>Gets the failure of a wait that is released, or <see langword="null" />.</summary>
        internal Exception ReleaseFailure { get; init; }

        /// <summary>Gets the number of flushes.</summary>
        internal int FlushCount => Volatile.Read(ref _flushCount);

        /// <inheritdoc />
        public void Dispose()
        {
            _waiting.Dispose();
            _results.Dispose();
        }

        /// <summary>Lets a coming wait return events.</summary>
        /// <param name="mask">The events.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Return(EventMask mask) => _results.Add(() => mask);

        /// <summary>Lets a coming wait fail.</summary>
        /// <param name="failure">The failure.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception failure) => _results.Add(() => throw failure);

        /// <summary>Waits for events, or releases the wait in progress.</summary>
        /// <param name="mask">The requested events, or the flush mask.</param>
        /// <returns>The events.</returns>
        internal EventMask Wait(EventMask mask)
        {
            if (mask == WinFrame.FlushEvent)
            {
                Flush();
                return EventMask.None;
            }

            _loop = Thread.CurrentThread;
            if (_results.Count == 0)
            {
                _waiting.Set();
            }

            return _results.Take()();
        }

        /// <summary>Waits until the loop has no more results.</summary>
        /// <param name="timeout">The longest time to wait.</param>
        /// <returns><see langword="true" /> when the loop waits.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitUntilWaiting(TimeSpan timeout) => _waiting.Wait(timeout);

        /// <summary>Waits until the loop ended.</summary>
        /// <param name="timeout">The longest time to wait.</param>
        /// <returns><see langword="true" /> when the loop ended.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitUntilLoopEnded(TimeSpan timeout) => SpinWait.SpinUntil(() => _loop is { IsAlive: false }, timeout);

        /// <summary>Counts a flush and releases the wait when enough flushes were made.</summary>
        private void Flush()
        {
            var count = Interlocked.Increment(ref _flushCount);
            if (FlushFailure is not null)
            {
                throw FlushFailure;
            }

            if (count < RequiredFlushes)
            {
                return;
            }

            _results.Add(() => ReleaseFailure is null ? WinFrame.FlushEvent : throw ReleaseFailure);
        }
    }

    /// <summary>Collects events from the loop.</summary>
    /// <param name="onNext">Runs after every event, or <see langword="null" />.</param>
    private sealed class BlockingObserver(Action onNext = null) : IObserver<CitrixLifecycleEvent>, IDisposable
    {
        /// <summary>The events that were not taken yet.</summary>
        private readonly BlockingCollection<CitrixLifecycleEvent> _events = new();

        /// <summary>Gets the reported failure, or <see langword="null" />.</summary>
        internal Exception Error { get; private set; }

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The loop never completes its observers.</exception>
        public void OnCompleted() => throw new NotSupportedException();

        /// <inheritdoc />
        public void OnError(Exception error) => Error = error;

        /// <inheritdoc />
        public void OnNext(CitrixLifecycleEvent value)
        {
            _events.Add(value);
            onNext?.Invoke();
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _events.Dispose();

        /// <summary>Takes the next event.</summary>
        /// <returns>The event, or <see langword="null" /> when none arrives in time.</returns>
        internal CitrixLifecycleEvent Take()
        {
            _ = _events.TryTake(out var value, Timeout);
            return value;
        }
    }
}
