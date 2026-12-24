// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the delivery thread for registrations whose callbacks may not run user code.</summary>
public sealed class NativeEventSubscriptionTests
{
    /// <summary>The name of the delivery thread.</summary>
    private const string ThreadName = "Test events";

    /// <summary>The longest time to wait for the delivery thread.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies observers share one registration, get all events in order, and release it with the last of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Share_TwoObservers_UseOneRegistrationAsync()
    {
        const int EventCount = 1000;
        var source = new FakeEvents();
        var stream = NativeEventSubscription<int>.Share(ThreadName, source.Open);
        List<int> first = [];
        List<int> second = [];
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = string.Empty;
        using (stream.Subscribe(first.Add))
        {
            using (stream.Subscribe(value =>
            {
                second.Add(value);
                thread = $"{Thread.CurrentThread.Name} {Thread.CurrentThread.GetApartmentState()} {Thread.CurrentThread.IsBackground}";
                if (second.Count == EventCount)
                {
                    _ = completion.TrySetResult(true);
                }
            }))
            {
                for (var value = 0; value < EventCount; value++)
                {
                    source.Post(value);
                }

                await TaskTimeout.WithinAsync(completion.Task, Timeout);
            }

            await Assert.That(source.Releases).IsEqualTo(0);
        }

        await Assert.That(source.WaitForReleases(One)).IsTrue();
        await Assert.That(first).IsEquivalentTo(Enumerable.Range(0, EventCount), CollectionOrdering.Matching);
        await Assert.That(second).IsEquivalentTo(Enumerable.Range(0, EventCount), CollectionOrdering.Matching);
        await Assert.That(thread).IsEqualTo("Test events MTA True");
        await Assert.That(source.Registrations).IsEqualTo(1);

        using (stream.Subscribe(static _ => { }))
        {
            await Assert.That(source.Registrations).IsEqualTo(Two);
        }

        await Assert.That(source.WaitForReleases(Two)).IsTrue();
    }

    /// <summary>
    /// Verifies an observer that joins during the registration waits for Windows too. It reads its first value after the
    /// subscription, and a change before the registration would never be reported.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Share_SecondObserverDuringRegistration_WaitsForItAsync()
    {
        using var opening = new ManualResetEventSlim();
        using var accept = new ManualResetEventSlim();
        var source = new FakeEvents();
        var stream = NativeEventSubscription<int>.Share(ThreadName, post =>
        {
            opening.Set();
            accept.Wait();
            return source.Open(post);
        });
        var registrations = new int[Two];
        var threads = Array.ConvertAll<int, Thread>([0, One], index => new(() =>
        {
            using (stream.Subscribe(static _ => { }))
            {
                registrations[index] = source.Registrations;
            }
        }) { IsBackground = true });
        threads[0].Start();
        await Assert.That(opening.Wait(Timeout)).IsTrue();
        threads[1].Start();
        await Assert.That(SpinWait.SpinUntil(() => (threads[1].ThreadState & System.Threading.ThreadState.WaitSleepJoin) != 0 || !threads[1].IsAlive, Timeout)).IsTrue();
        accept.Set();
        await Assert.That(Array.TrueForAll(threads, static thread => thread.Join(Timeout))).IsTrue();

        await Assert.That(registrations).DoesNotContain(0);
    }

    /// <summary>Verifies a rejected registration is reported after the subscription started, and nothing is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_OpenFails_ReportsErrorAsync()
    {
        var failure = new NativeWin32Exception(Five);
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = new NativeEventSubscription<int>(ThreadName, _ => throw failure, observer);
        subscription.Start();
        await TaskTimeout.WithinAsync(subscription.Completion, Timeout);

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies a failure of the preparation ends the stream after the registration was released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Prepare_Fails_ReleasesAndReportsErrorAsync()
    {
        var source = new FakeEvents { PrepareFailure = new InvalidOperationException() };
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = new NativeEventSubscription<int>(ThreadName, source.Open, observer);
        subscription.Start();
        source.Post(One);
        await TaskTimeout.WithinAsync(subscription.Completion, Timeout);

        await Assert.That(observer.Error).IsSameReferenceAs(source.PrepareFailure);
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(source.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies a failure of the release is reported and does not end the process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Release_Fails_ReportsErrorAsync()
    {
        var source = new FakeEvents { ReleaseFailure = new InvalidOperationException() };
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        var subscription = new NativeEventSubscription<int>(ThreadName, source.Open, observer);
        subscription.Start();
        subscription.Dispose();
        await TaskTimeout.WithinAsync(subscription.Completion, Timeout);

        await Assert.That(observer.Error).IsSameReferenceAs(source.ReleaseFailure);
    }

    /// <summary>Verifies an observer can end the subscription while it handles an event. Waiting events are dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InsideObserver_DropsWaitingEventsAsync()
    {
        var source = new FakeEvents();
        NativeEventSubscription<int>? subscription = null;
        List<int> values = [];
        using var observable = new ManualObservable<int>();
        using var observer = observable.Subscribe(value =>
        {
            values.Add(value);
            source.Post(Two);
            subscription?.Dispose();
        });
        subscription = new(ThreadName, source.Open, new ForwardingObserver(observable.OnNext));
        subscription.Start();
        source.Post(One);
        await TaskTimeout.WithinAsync(subscription.Completion, Timeout);
        source.Post(Three);

        await Assert.That(values).IsEquivalentTo([One], CollectionOrdering.Matching);
        await Assert.That(source.Prepared).IsEquivalentTo([One], CollectionOrdering.Matching);
        await Assert.That(source.Releases).IsEqualTo(1);
    }

    /// <summary>Passes values to a method.</summary>
    /// <param name="onNext">The method.</param>
    private sealed class ForwardingObserver(Action<int> onNext) : IObserver<int>
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(int value) => onNext(value);

        /// <inheritdoc />
        /// <exception cref="Exception">The stream failed.</exception>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc />
        public void OnCompleted()
        {
        }
    }

    /// <summary>Opens registrations whose events the test posts.</summary>
    private sealed class FakeEvents
    {
        /// <summary>The method that posts an event.</summary>
        private Action<int> _post = static _ => { };

        /// <summary>The number of releases, which the delivery thread changes.</summary>
        private int _releases;

        /// <summary>Gets the number of registrations.</summary>
        internal int Registrations { get; private set; }

        /// <summary>Gets the number of releases.</summary>
        internal int Releases => Volatile.Read(ref _releases);

        /// <summary>Gets the prepared events.</summary>
        internal List<int> Prepared { get; } = [];

        /// <summary>Gets the failure of the preparation, or null.</summary>
        internal Exception? PrepareFailure { get; init; }

        /// <summary>Gets the failure of the release, or null.</summary>
        internal Exception? ReleaseFailure { get; init; }

        /// <summary>Opens a registration.</summary>
        /// <param name="post">The method that posts an event.</param>
        /// <returns>The registration.</returns>
        internal INativeEventSource<int> Open(Action<int> post)
        {
            Registrations++;
            _post = post;
            return new Registration(this);
        }

        /// <summary>Posts an event as a native callback does.</summary>
        /// <param name="value">The event.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Post(int value) => _post(value);

        /// <summary>Waits until the delivery thread released a registration.</summary>
        /// <param name="expected">The number of releases afterwards.</param>
        /// <returns>Whether the number is right in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForReleases(int expected) => SpinWait.SpinUntil(() => Releases == expected, Timeout);

        /// <summary>Counts a release.</summary>
        /// <exception cref="Exception">The release fails.</exception>
        private void Release()
        {
            _ = Interlocked.Increment(ref _releases);
            if (ReleaseFailure is not null)
            {
                throw ReleaseFailure;
            }
        }

        /// <summary>One registration.</summary>
        /// <param name="owner">The events.</param>
        private sealed class Registration(FakeEvents owner) : INativeEventSource<int>
        {
            /// <inheritdoc />
            /// <exception cref="Exception">The preparation fails.</exception>
            public void Prepare(int value)
            {
                owner.Prepared.Add(value);
                if (owner.PrepareFailure is not null)
                {
                    throw owner.PrepareFailure;
                }
            }

            /// <inheritdoc />
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose() => owner.Release();
        }
    }
}
