// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks what a shared stream does when observers throw.</summary>
internal static class SharedStreamAssertions
{
    /// <summary>
    /// Publishes two values to observers of which two throw, one of them behind an operator. Each throwing observer gets one
    /// value and its exception is logged. The other observers get both values, and nothing is thrown to the publisher.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="stream">The shared stream.</param>
    /// <param name="publish">Makes the source of the stream publish one value.</param>
    /// <returns>A task representing the assertions.</returns>
    internal static async Task ThrowingObserversEndAloneAsync<T>(IObservable<T> stream, Action publish)
    {
        using var log = new RecordedLog();
        var failure = new InvalidOperationException("observer");
        var first = new CoreInteropCoverageTests.RecordingObserver<T>();
        var last = new CoreInteropCoverageTests.RecordingObserver<T>();
        var throwing = new ThrowingObserver<T>(failure);
        var throwingBehindOperator = new ThrowingObserver<T>(failure);
        using var firstSubscription = stream.Subscribe(first);
        using var throwingSubscription = stream.Subscribe(throwing);
        using var operatorSubscription = stream.Where(static _ => true).Subscribe(throwingBehindOperator);
        using var lastSubscription = stream.Subscribe(last);
        var initialCount = first.Values.Count;

        publish();
        publish();

        await Assert.That(first.Values.Count - initialCount).IsEqualTo(Two);
        await Assert.That(last.Values.Count).IsEqualTo(Two);
        await Assert.That(first.Error).IsNull();
        await Assert.That(last.Error).IsNull();
        await Assert.That(throwing.ValueCount).IsEqualTo(One);
        await Assert.That(throwing.Errors.Count).IsEqualTo(One);
        await Assert.That(throwing.Errors[Zero]).IsSameReferenceAs(failure);
        await Assert.That(throwingBehindOperator.ValueCount).IsEqualTo(One);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(Two);
        await Assert.That(log.ObserverFailures.TrueForAll(error => ReferenceEquals(error, failure))).IsTrue();
    }
}
