// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies streams that read a value again for each notification.</summary>
public sealed class StateSignalTests
{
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

    /// <summary>Verifies a failed read ends the stream with the error and releases the notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_Fails_ReportsErrorAndUnsubscribesAsync()
    {
        using var changes = new ManualObservable<int>();
        var failure = new InvalidOperationException();
        var isBroken = false;
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = StateSignal.Create(changes, () => isBroken ? throw failure : One, EqualityComparer<int>.Default).Subscribe(observer);
        isBroken = true;
        changes.OnNext(0);

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(observer.Values).IsEquivalentTo([One], CollectionOrdering.Matching);
        await Assert.That(changes.HasObservers).IsFalse();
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
}
