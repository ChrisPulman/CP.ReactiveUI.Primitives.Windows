// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Collections.Concurrent;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies streams that read a value on the thread pool after each native signal.</summary>
public sealed class SnapshotSubscriptionTests
{
    /// <summary>The record of a completion.</summary>
    private const string Completed = "completed";

    /// <summary>The longest time to wait for the thread pool.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The time in which a wrong second read would start.</summary>
    private static readonly TimeSpan OverlapTime = TimeSpan.FromSeconds(0.2);

    /// <summary>Verifies the thread pool delivers a changed value and keeps an equal one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Signal_ChangedValue_IsDeliveredOnThreadPoolAsync()
    {
        var probe = new Probe { Value = One };
        using var subscription = probe.Create();
        subscription.Signal();
        await Assert.That(probe.WaitForReads(One)).IsTrue();
        subscription.Signal();
        await Assert.That(probe.WaitForReads(Two)).IsTrue();
        probe.Value = Two;
        subscription.Signal();
        await Assert.That(probe.WaitForCalls(Two)).IsTrue();

        await Assert.That(probe.Calls).IsEquivalentTo(["1", "2"], CollectionOrdering.Matching);
        await Assert.That(probe.IsThreadPoolThread).IsTrue();
    }

    /// <summary>Verifies signals from many threads never overlap the observer, and the last value always arrives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Signal_ManyThreads_NeverOverlapsAsync()
    {
        const int SignalCount = 10_000;
        var version = 0;
        var active = 0;
        var overlaps = 0;
        var last = 0;
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var changes = new ManualObservable<int>();
        using var observer = changes.Subscribe(value =>
        {
            overlaps += Interlocked.Increment(ref active) - 1;
            last = value;
            _ = Interlocked.Decrement(ref active);
            if (value == SignalCount)
            {
                _ = completion.TrySetResult(true);
            }
        });
        var probe = new Probe { OnCall = changes.OnNext };
        using var subscription = probe.Create((out int value) =>
        {
            value = Volatile.Read(ref version);
            return true;
        });
        _ = Parallel.For(0, SignalCount, _ =>
        {
            _ = Interlocked.Increment(ref version);
            subscription.Signal();
        });
        await TaskTimeout.WithinAsync(completion.Task, Timeout);

        await Assert.That(overlaps).IsEqualTo(0);
        await Assert.That(last).IsEqualTo(SignalCount);
    }

    /// <summary>Verifies a signal during a delivery causes no read before the observer returned, and one read afterwards.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Signal_DuringDelivery_ReadsAfterwardsAsync()
    {
        var probe = new Probe { Value = One };
        using var subscription = probe.Create();
        var hasOverlapped = false;
        probe.OnCall = value =>
        {
            if (value == One)
            {
                probe.Value = Two;
                subscription.Signal();
                hasOverlapped = probe.WaitForReads(Two, OverlapTime);
            }
        };
        subscription.Signal();
        await Assert.That(probe.WaitForCalls(Two)).IsTrue();

        await Assert.That(hasOverlapped).IsFalse();
        await Assert.That(probe.Calls).IsEquivalentTo(["1", "2"], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the stream completes and releases the registration when the watched object is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_ObjectGone_CompletesAsync()
    {
        var probe = new Probe { Exists = false };
        using var subscription = probe.Create();
        subscription.Attach(probe);
        subscription.Drain();
        subscription.Signal();

        await Assert.That(probe.Calls).IsEquivalentTo([Completed], CollectionOrdering.Matching);
        await Assert.That(probe.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies a failed read ends the stream with the error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_ReadFails_ReportsErrorAsync()
    {
        var probe = new Probe();
        using var subscription = probe.Create(static (out int _) => throw new InvalidOperationException("Gone"));
        subscription.Attach(probe);
        subscription.Drain();

        await Assert.That(probe.Calls).IsEquivalentTo(["Gone"], CollectionOrdering.Matching);
        await Assert.That(probe.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies a failure and a completion end the stream once, on the calling thread when nothing is being delivered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fail_IdleStream_ReportsErrorOnceAsync()
    {
        var probe = new Probe();
        using var subscription = probe.Create();
        subscription.Attach(probe);
        subscription.Fail(new InvalidOperationException("Failed"));
        subscription.Complete();
        subscription.Fail(new InvalidOperationException("Again"));
        subscription.Signal();
        subscription.Drain();

        await Assert.That(probe.Calls).IsEquivalentTo(["Failed"], CollectionOrdering.Matching);
        await Assert.That(probe.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies the end waits for the value that is being delivered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Complete_DuringDelivery_ReportsAfterValueAsync()
    {
        var probe = new Probe { Value = One };
        using var subscription = probe.Create();
        probe.OnCall = _ =>
        {
            subscription.Complete();
            probe.Calls.Enqueue("value handled");
        };
        subscription.Signal();
        await Assert.That(probe.WaitForCalls(Three)).IsTrue();

        await Assert.That(probe.Calls).IsEquivalentTo(["1", "value handled", Completed], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a registration that arrives after the end is released at once, and disposal reports nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_AfterDispose_ReleasesAtOnceAsync()
    {
        var probe = new Probe { Value = One };
        var subscription = probe.Create();
        subscription.Dispose();
        subscription.Dispose();
        subscription.Attach(probe);
        subscription.Drain();

        await Assert.That(probe.Releases).IsEqualTo(1);
        await Assert.That(probe.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a value that was read before the end is not delivered after it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_DuringRead_DropsValueAsync()
    {
        var probe = new Probe();
        SnapshotSubscription<int>? subscription = null;
        subscription = probe.Create((out int value) =>
        {
            value = One;
            subscription?.Dispose();
            return true;
        });
        subscription.Drain();

        await Assert.That(probe.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies an observer that throws loses its subscription, and the exception is logged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observer_Throws_IsUnsubscribedAndLoggedAsync()
    {
        using var log = new RecordedLog();
        var probe = new Probe { Value = One };
        var failure = new InvalidOperationException("Observer");
        probe.OnCall = _ => throw failure;
        using var subscription = probe.Create();
        subscription.Attach(probe);
        subscription.Drain();
        subscription.Drain();

        await Assert.That(probe.Calls).IsEquivalentTo(["1", "Observer"], CollectionOrdering.Matching);
        await Assert.That(probe.Releases).IsEqualTo(1);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(1);
        await Assert.That(log.ObserverFailures[0]).IsSameReferenceAs(failure);
    }

    /// <summary>The observer, the watched object and the registration of a test.</summary>
    private sealed class Probe : IObserver<int>, IDisposable
    {
        /// <summary>The number of reads.</summary>
        private int _reads;

        /// <summary>Gets or sets the value of the watched object.</summary>
        internal int Value
        {
            get => Volatile.Read(ref field);
            set => Volatile.Write(ref field, value);
        }

        /// <summary>Gets a value indicating whether the watched object exists.</summary>
        internal bool Exists { get; init; } = true;

        /// <summary>Gets or sets what the observer does with a value.</summary>
        internal Action<int> OnCall { get; set; } = static _ => { };

        /// <summary>Gets the calls of the observer.</summary>
        internal ConcurrentQueue<string> Calls { get; } = new();

        /// <summary>Gets a value indicating whether the last value arrived on a thread pool thread.</summary>
        internal bool IsThreadPoolThread { get; private set; }

        /// <summary>Gets the number of releases of the registration.</summary>
        internal int Releases { get; private set; }

        /// <inheritdoc />
        public void OnNext(int value)
        {
            IsThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread;
            Calls.Enqueue($"{value}");
            OnCall(value);
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => Calls.Enqueue(error.Message);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => Calls.Enqueue(Completed);

        /// <inheritdoc />
        public void Dispose() => Releases++;

        /// <summary>Creates a subscription for this observer.</summary>
        /// <param name="read">Reads the value, or null for the value of this object.</param>
        /// <returns>The subscription.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal SnapshotSubscription<int> Create(SnapshotReader<int>? read = null) => new(this, read ?? Read, EqualityComparer<int>.Default);

        /// <summary>Waits until the thread pool read the value as often as expected.</summary>
        /// <param name="expected">The number of reads.</param>
        /// <returns>Whether the number is right in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForReads(int expected) => WaitForReads(expected, Timeout);

        /// <summary>Waits until the thread pool read the value as often as expected.</summary>
        /// <param name="expected">The number of reads.</param>
        /// <param name="limit">The longest time to wait.</param>
        /// <returns>Whether the number is right in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForReads(int expected, TimeSpan limit) => SpinWait.SpinUntil(() => Volatile.Read(ref _reads) == expected, limit);

        /// <summary>Waits until the observer got as many calls as expected.</summary>
        /// <param name="expected">The number of calls.</param>
        /// <returns>Whether the number is right in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForCalls(int expected) => SpinWait.SpinUntil(() => Calls.Count == expected, Timeout);

        /// <summary>Reads the value of the watched object.</summary>
        /// <param name="value">Receives the value.</param>
        /// <returns>Whether the object exists.</returns>
        private bool Read(out int value)
        {
            value = Value;
            _ = Interlocked.Increment(ref _reads);
            return Exists;
        }
    }
}
