// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the subscription that keeps a shared stream running without using its values.</summary>
public sealed class KeepAliveSubscriptionTests
{
    /// <summary>Verifies that the subscription holds the stream until it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscription_HoldsTheStreamUntilDisposalAsync()
    {
        using var source = new ManualObservable<int>();
        var subscription = new KeepAliveSubscription<int>(source);
        source.OnNext(One);

        await Assert.That(source.HasObservers).IsTrue();
        await Assert.That(subscription.HasEnded).IsFalse();

        subscription.Dispose();

        await Assert.That(source.HasObservers).IsFalse();
        await Assert.That(subscription.HasEnded).IsTrue();
    }

    /// <summary>Verifies that the end of the stream is reported, and that its error is logged.</summary>
    /// <param name="isError">Whether the stream ends with an error.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EndedStream_IsReportedAsync(bool isError)
    {
        using var log = new RecordedLog();
        using var source = new ManualObservable<int>();
        var failure = new InvalidOperationException("source");
        using var subscription = new KeepAliveSubscription<int>(source);

        if (isError)
        {
            subscription.OnError(failure);
        }
        else
        {
            source.Complete();
        }

        await Assert.That(subscription.HasEnded).IsTrue();
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(isError ? One : Zero);
        await Assert.That(log.ObserverFailures.Contains(failure)).IsEqualTo(isError);
    }
}
