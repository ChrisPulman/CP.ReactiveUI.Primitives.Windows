// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Collections.Concurrent;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies streams that read a value again for each notification.</summary>
public sealed class StateSignalTests
{
    /// <summary>The handle of a window that existed before the subscription.</summary>
    private const int ExistingWindow = 0x1234;

    /// <summary>The longest time to wait for the thread pool.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the current value arrives during the subscription, and equal values in a row once. Each notification reads once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscribe_EachObserver_GetsCurrentAndChangedValuesAsync()
    {
        const int ExpectedReads = 6;
        using var changes = new ManualObservable<string>();
        var value = One;
        var reads = 0;
        var stream = StateSignal.Create(changes, Read, EqualityComparer<int>.Default);
        List<int> first = [];
        List<int> late = [];
        using var subscription = stream.Subscribe(first.Add);
        await Assert.That(first).IsEquivalentTo([One], CollectionOrdering.Matching);

        changes.OnNext(string.Empty);
        value = Two;
        changes.OnNext(string.Empty);
        using var lateSubscription = stream.Subscribe(late.Add);
        changes.OnNext(string.Empty);

        await Assert.That(first).IsEquivalentTo([One, Two], CollectionOrdering.Matching);
        await Assert.That(late).IsEquivalentTo([Two], CollectionOrdering.Matching);
        await Assert.That(reads).IsEqualTo(ExpectedReads);

        int Read()
        {
            reads++;
            return value;
        }
    }

    /// <summary>Verifies changes during a read cause exactly one more read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnNext_DuringRead_ReadsOnceMoreAsync()
    {
        using var changes = new ManualObservable<int>();
        var reads = 0;
        List<int> values = [];
        using var subscription = StateSignal.Create(changes, Read, EqualityComparer<int>.Default).Subscribe(values.Add);

        await Assert.That(values).IsEquivalentTo([One, Two], CollectionOrdering.Matching);

        int Read()
        {
            reads++;
            if (reads == One)
            {
                changes.OnNext(One);
                changes.OnNext(Two);
            }

            return reads;
        }
    }

    /// <summary>Verifies a change during the initial notification is not lost.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnNext_InsideObserver_DeliversAfterwardsAsync()
    {
        using var changes = new ManualObservable<int>();
        var value = One;
        List<string> calls = [];
        using var subscription = StateSignal.Create(changes, () => value, EqualityComparer<int>.Default).Subscribe(current =>
        {
            calls.Add($"start {current}");
            if (current == One)
            {
                value = Two;
                changes.OnNext(0);
            }

            calls.Add($"end {current}");
        });

        await Assert.That(calls).IsEquivalentTo(["start 1", "end 1", "start 2", "end 2"], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a failed read releases the notifications and then ends the stream with the error, so the observer can subscribe again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_Fails_ReportsErrorAndUnsubscribesAsync()
    {
        using var changes = new ManualObservable<int>();
        var failure = new InvalidOperationException();
        var isBroken = false;
        List<int> values = [];
        Exception? reported = null;
        var isObserved = true;
        using var subscription = StateSignal
            .Create(changes, () => isBroken ? throw failure : One, EqualityComparer<int>.Default)
            .Subscribe(values.Add, error =>
            {
                reported = error;
                isObserved = changes.HasObservers;
            });
        isBroken = true;
        changes.OnNext(0);

        await Assert.That(reported).IsSameReferenceAs(failure);
        await Assert.That(isObserved).IsFalse();
        await Assert.That(values).IsEquivalentTo([One], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the end of the notifications ends the stream after the last value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_End_EndStreamAsync()
    {
        var changes = new UncheckedObservable<int>();
        var failure = new InvalidOperationException();
        var value = One;
        var failed = new CoreInteropCoverageTests.RecordingObserver<int>();
        var completed = new CoreInteropCoverageTests.RecordingObserver<int>();
        var stream = StateSignal.Create(changes, () => value, EqualityComparer<int>.Default);
        using (stream.Subscribe(failed))
        {
            value = Two;
            changes.Observer.OnError(failure);
        }

        using (stream.Subscribe(completed))
        {
            changes.Observer.OnCompleted();
            changes.Observer.OnCompleted();
        }

        await Assert.That(failed.Values).IsEquivalentTo([One, Two], CollectionOrdering.Matching);
        await Assert.That(failed.Error).IsSameReferenceAs(failure);
        await Assert.That(completed.Values).IsEquivalentTo([Two], CollectionOrdering.Matching);
        await Assert.That(completed.Completed).IsTrue();
        await Assert.That(completed.Error).IsNull();
    }

    /// <summary>Verifies an observer can end its subscription, twice, and late notifications then read nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InsideObserver_StopsReadingAsync()
    {
        var changes = new UncheckedObservable<int>();
        var reads = 0;
        List<int> values = [];
        IDisposable? subscription = null;
        subscription = StateSignal.Create(changes, () => ++reads, EqualityComparer<int>.Default).Subscribe(value =>
        {
            values.Add(value);
            if (subscription is not null)
            {
                changes.Observer.OnNext(0);
                subscription.Dispose();
            }
        });
        changes.Observer.OnNext(0);
        subscription.Dispose();
        changes.Observer.OnNext(0);
        changes.Observer.OnCompleted();

        await Assert.That(values).IsEquivalentTo([One, Two], CollectionOrdering.Matching);
        await Assert.That(reads).IsEqualTo(Two);
        await Assert.That(changes.Detachments).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies a change before the shared window exists is not lost, although no message can report it. The observer does not run on
    /// the thread of the window then, because that thread holds a lock.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateFromMessages_ChangeBeforeWindowExists_IsDeliveredAsync()
    {
        using var window = new FakeMessageWindow();
        var state = One;
        var values = new ConcurrentQueue<int>();
        var isThreadPoolThread = false;
        var isDelivered = false;
        using var subscription = ObserveSettings(() => Volatile.Read(ref state)).Subscribe(value =>
        {
            isThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread;
            values.Enqueue(value);
        });
        await Assert.That(values).IsEquivalentTo([One], CollectionOrdering.Matching);

        Volatile.Write(ref state, Two);
        window.Enqueue(() => isDelivered = SpinWait.SpinUntil(() => values.Count == Two, Timeout));
        window.RunMessageLoop();

        await Assert.That(isDelivered).IsTrue();
        await Assert.That(isThreadPoolThread).IsTrue();
        await Assert.That(values).IsEquivalentTo([One, Two], CollectionOrdering.Matching);
    }

    /// <summary>Verifies only the selected messages cause a read when the window exists, and the end releases both streams of the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateFromMessages_ExistingWindow_ReadsForSelectedMessagesAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new BehaviorSignal<nint>(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        var reads = 0;
        List<int> values = [];
        using (ObserveSettings(() => ++reads).Subscribe(values.Add))
        {
            messages.OnNext(new(ExistingWindow, WindowsMessages.WM_APP, 0, 0));
            messages.OnNext(new(ExistingWindow, WindowsMessages.WM_SETTINGCHANGE, 0, 0));
            handles.OnNext(0);
            await Assert.That(handles.HasObservers).IsTrue();
        }

        await Assert.That(values).IsEquivalentTo([One, Two], CollectionOrdering.Matching);
        await Assert.That(reads).IsEqualTo(Two);
        await Assert.That(messages.HasObservers).IsFalse();
        await Assert.That(handles.HasObservers).IsFalse();
    }

    /// <summary>
    /// Verifies a slow value is read on the thread pool after a message, so the thread of the window continues, also with more messages and
    /// with the end of the subscription. Only the first read runs on the subscribing thread.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateFromMessages_SlowValue_DoesNotStopTheWindowAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new BehaviorSignal<nint>(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        using var started = new ManualResetEventSlim();
        using var released = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var isReleased = false;
        var threads = new ConcurrentQueue<(int Id, bool IsPooled)>();
        var values = new ConcurrentQueue<int>();
        var subscriber = Environment.CurrentManagedThreadId;
        var subscription = ObserveSettings(Read, readsOnThreadPool: true).Subscribe(values.Enqueue);
        messages.OnNext(new(ExistingWindow, WindowsMessages.WM_SETTINGCHANGE, 0, 0));
        var isStarted = started.Wait(Timeout);
        messages.OnNext(new(ExistingWindow, WindowsMessages.WM_SETTINGCHANGE, 0, 0));
        subscription.Dispose();
        released.Set();
        var isFinished = finished.Wait(Timeout);

        await Assert.That(isStarted && isFinished).IsTrue();
        await Assert.That(isReleased).IsTrue();
        await Assert.That(threads.Count).IsEqualTo(Two);
        await Assert.That(threads.TryDequeue(out var first) && first.Id == subscriber && !first.IsPooled).IsTrue();
        await Assert.That(threads.TryDequeue(out var second) && second.IsPooled).IsTrue();
        await Assert.That(values).IsEquivalentTo([One], CollectionOrdering.Matching);
        await Assert.That(messages.HasObservers).IsFalse();

        int Read()
        {
            threads.Enqueue((Environment.CurrentManagedThreadId, Thread.CurrentThread.IsThreadPoolThread));
            if (values.IsEmpty)
            {
                return One;
            }

            started.Set();
            isReleased = released.Wait(Timeout);
            finished.Set();
            return Two;
        }
    }

    /// <summary>
    /// Verifies the end of the messages reaches a slow value on the thread pool too, so the other streams of the window get their end in time.
    /// The value is read once more before the end.
    /// </summary>
    /// <param name="isFailure">Whether the messages end with an error.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CreateFromMessages_EndWithSlowValue_DoesNotStopTheWindowAsync(bool isFailure)
    {
        var messages = new UncheckedObservable<WindowMessage>();
        using var handles = new BehaviorSignal<nint>(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        using var continued = new ManualResetEventSlim();
        var failure = new InvalidOperationException();
        var observer = new SnapshotRecorder<int>();
        using var subscription = ObserveSettings(Read, readsOnThreadPool: true).Subscribe(observer);
        if (isFailure)
        {
            messages.Observer.OnError(failure);
        }
        else
        {
            messages.Observer.OnCompleted();
        }

        continued.Set();
        await observer.WaitForEndAsync();

        await Assert.That(observer.Values).IsEquivalentTo([One, Two], CollectionOrdering.Matching);
        await Assert.That(observer.IsThreadPoolThread).IsTrue();
        await Assert.That(ReferenceEquals(observer.Error, failure)).IsEqualTo(isFailure);
        await Assert.That(observer.IsCompleted).IsEqualTo(!isFailure);

        int Read()
        {
            if (observer.Values.Length == 0)
            {
                return One;
            }

            return continued.Wait(Timeout) ? Two : Zero;
        }
    }

    /// <summary>Verifies the real shared window: the state is whether the window exists, which no message reports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateFromMessages_RealWindow_ReportsStateAfterCreationAsync()
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = StateSignal
            .CreateFromMessages(SharedMessageWindow.ObserveWindowMessages(), static _ => false, static () => SharedMessageWindow.Handle != 0, EqualityComparer<bool>.Default)
            .Subscribe(exists =>
            {
                if (exists)
                {
                    _ = completion.TrySetResult(exists);
                }
            });

        await Assert.That(await TaskTimeout.WithinAsync(completion.Task, Timeout)).IsTrue();
    }

    /// <summary>Verifies an observer that throws loses only its subscription, and the exception is logged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observer_Throws_IsUnsubscribedAndLoggedAsync()
    {
        using var log = new RecordedLog();
        using var changes = new ManualObservable<int>();
        var failure = new InvalidOperationException();
        var observer = new ThrowingObserver<int>(failure);
        var reads = 0;
        using var subscription = StateSignal.Create(changes, () => ++reads, EqualityComparer<int>.Default).Subscribe(observer);
        changes.OnNext(0);

        await Assert.That(observer.ValueCount).IsEqualTo(1);
        await Assert.That(changes.HasObservers).IsFalse();
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(1);
        await Assert.That(log.ObserverFailures[0]).IsSameReferenceAs(failure);
    }

    /// <summary>Observes a value that changes with the settings of Windows.</summary>
    /// <param name="read">Reads the value.</param>
    /// <param name="readsOnThreadPool">Whether a message causes the read on a thread pool thread.</param>
    /// <returns>The stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<int> ObserveSettings(Func<int> read, bool readsOnThreadPool = false) => StateSignal.CreateFromMessages(
        SharedMessageWindow.ObserveWindowMessages(),
        static message => message.Msg == WindowsMessages.WM_SETTINGCHANGE,
        read,
        EqualityComparer<int>.Default,
        readsOnThreadPool);
}
