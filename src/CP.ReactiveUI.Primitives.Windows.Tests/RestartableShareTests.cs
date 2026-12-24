// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the reference counting, the restart and the error isolation of a restartable shared stream.</summary>
public sealed class RestartableShareTests
{
    /// <summary>Restores the logger factory of the test process.</summary>
    [After(Test)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RestoreLogging() => TestLogging.UseConsoleLogger();

    /// <summary>Verifies that observers share one source subscription, which ends with the last observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observers_ShareOneSourceSubscriptionAsync()
    {
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        var first = new CoreInteropCoverageTests.RecordingObserver<int>();
        var second = new CoreInteropCoverageTests.RecordingObserver<int>();
        var firstSubscription = share.Subscribe(first);
        var secondSubscription = share.Subscribe(second);

        source.Observer.OnNext(One);
        firstSubscription.Dispose();
        firstSubscription.Dispose();
        source.Observer.OnNext(Two);

        await Assert.That(source.SubscribeCount).IsEqualTo(One);
        await Assert.That(source.DisposeCount).IsEqualTo(0);
        await Assert.That(first.Values.Count).IsEqualTo(One);
        await Assert.That(second.Values.Count).IsEqualTo(Two);

        secondSubscription.Dispose();
        await Assert.That(source.DisposeCount).IsEqualTo(One);

        using var third = share.Subscribe(first);
        source.Observer.OnNext(Three);
        await Assert.That(source.SubscribeCount).IsEqualTo(Two);
        await Assert.That(first.Values.Count).IsEqualTo(Two);
        await Assert.That(() => share.Subscribe(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that an ended source notifies the observers and is subscribed again by the next one.</summary>
    /// <param name="isError">A value indicating whether the source ends with an error.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EndedSource_IsSubscribedAgainAsync(bool isError)
    {
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        var first = new CoreInteropCoverageTests.RecordingObserver<int>();
        var subscription = share.Subscribe(first);
        var failure = new InvalidOperationException("source");
        var ended = source.Observer;
        End(ended);
        End(ended);
        subscription.Dispose();

        await Assert.That(first.Completed).IsEqualTo(!isError);
        await Assert.That(first.Error).IsSameReferenceAs(isError ? failure : null);
        await Assert.That(source.DisposeCount).IsEqualTo(One);

        var second = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var secondSubscription = share.Subscribe(second);
        source.Observer.OnNext(One);
        ended.OnNext(Two);

        await Assert.That(source.SubscribeCount).IsEqualTo(Two);
        await Assert.That(second.Values.Count).IsEqualTo(One);

        void End(IObserver<int> observer)
        {
            if (isError)
            {
                observer.OnError(failure);
            }
            else
            {
                observer.OnCompleted();
            }
        }
    }

    /// <summary>Verifies that a source that ends while it is being subscribed is released and can be subscribed again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceEndingDuringSubscription_IsReleasedAsync()
    {
        var source = new CountingSource { OnSubscribe = static observer => observer.OnCompleted() };
        var share = new RestartableShare<int>(source);
        var first = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var firstSubscription = share.Subscribe(first);

        await Assert.That(first.Completed).IsTrue();
        await Assert.That(source.DisposeCount).IsEqualTo(One);

        source.OnSubscribe = null;
        using var secondSubscription = share.Subscribe(new CoreInteropCoverageTests.RecordingObserver<int>());
        await Assert.That(source.SubscribeCount).IsEqualTo(Two);
    }

    /// <summary>Verifies that a failed source subscription is thrown to its caller and sent to observers that joined meanwhile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedSourceSubscription_ReachesTheCallerAndJoinedObserversAsync()
    {
        var failure = new InvalidOperationException("subscribe");
        var first = new CoreInteropCoverageTests.RecordingObserver<int>();
        var joined = new CoreInteropCoverageTests.RecordingObserver<int>();
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        source.OnSubscribe = _ => throw failure;
        await Assert.That(() => share.Subscribe(first)).Throws<InvalidOperationException>();

        source.OnSubscribe = _ =>
        {
            GC.KeepAlive(share.Subscribe(joined));
            throw failure;
        };
        await Assert.That(() => share.Subscribe(first)).Throws<InvalidOperationException>();
        await Assert.That(first.Error).IsNull();
        await Assert.That(joined.Error).IsSameReferenceAs(failure);

        source.OnSubscribe = null;
        using var subscription = share.Subscribe(first);
        source.Observer.OnNext(One);
        await Assert.That(first.Values.Count).IsEqualTo(One);
    }

    /// <summary>Verifies that a throwing observer gets its exception, is removed and does not affect other observers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingObserver_IsRemovedAloneAsync()
    {
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        var failure = new InvalidOperationException("observer");
        List<Exception> reported = [];
        var other = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var failing = share.Subscribe(new CallbackObserver(_ => throw failure, reported.Add, static () => { }));
        var subscription = share.Subscribe(other);

        source.Observer.OnNext(One);
        source.Observer.OnNext(Two);

        await Assert.That(reported.Count).IsEqualTo(One);
        await Assert.That(reported[0]).IsSameReferenceAs(failure);
        await Assert.That(other.Values.Count).IsEqualTo(Two);
        subscription.Dispose();
        await Assert.That(source.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies that observers that throw, with and without an operator in front of them, are logged and do not affect the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingObservers_AreLoggedAndEndAloneAsync()
    {
        var source = new CountingSource();

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(new RestartableShare<int>(source), () => source.Observer.OnNext(One));

        await Assert.That(source.SubscribeCount).IsEqualTo(One);
        await Assert.That(source.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies that an exception of an error handler is logged once, also when the handler throws the exception that it got.</summary>
    /// <param name="isSameException">Whether the error handler throws the exception of the observer again.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingErrorHandler_IsLoggedOnceAsync(bool isSameException)
    {
        using var log = new RecordedLog();
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        var failure = new InvalidOperationException("observer");
        var handlerFailure = isSameException ? failure : new InvalidOperationException("handler");
        var other = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var failing = share.Subscribe(new CallbackObserver(_ => throw failure, _ => throw handlerFailure, static () => { }));
        using var subscription = share.Subscribe(other);

        source.Observer.OnNext(One);

        await Assert.That(log.ObserverFailures.Count).IsEqualTo(isSameException ? One : Two);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
        await Assert.That(log.ObserverFailures[log.ObserverFailures.Count - One]).IsSameReferenceAs(handlerFailure);
        await Assert.That(other.Values.Count).IsEqualTo(One);
    }

    /// <summary>Verifies that exceptions of the error and completion handlers are logged and the other observers are notified.</summary>
    /// <param name="isError">A value indicating whether the source ends with an error.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingTerminalHandler_IsLoggedAsync(bool isError)
    {
        List<LoggedEntry> entries = [];
        using var factory = new RecordingLoggerFactory(entries.Add);
        WindowsLogging.LoggerFactory = factory;
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        var failure = new InvalidOperationException("handler");
        var other = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var failing = share.Subscribe(new CallbackObserver(static _ => { }, _ => throw failure, () => throw failure));
        using var subscription = share.Subscribe(other);

        if (isError)
        {
            source.Observer.OnError(new InvalidOperationException("source"));
        }
        else
        {
            source.Observer.OnCompleted();
        }

        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(entries[0].Exception).IsSameReferenceAs(failure);
        await Assert.That(other.Completed || other.Error is not null).IsTrue();
        await Assert.That(source.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies that a closed stream completes its current and later observers and releases the source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_CompletesCurrentAndLaterObserversAsync()
    {
        var source = new CountingSource();
        var share = new RestartableShare<int>(source);
        var current = new CoreInteropCoverageTests.RecordingObserver<int>();
        var later = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var currentSubscription = share.Subscribe(current);
        share.Close();
        share.Close();
        using var laterSubscription = share.Subscribe(later);

        await Assert.That(current.Completed).IsTrue();
        await Assert.That(later.Completed).IsTrue();
        await Assert.That(source.SubscribeCount).IsEqualTo(One);
        await Assert.That(source.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Counts its subscriptions and exposes the current observer.</summary>
    private sealed class CountingSource : IObservable<int>
    {
        /// <summary>Gets or sets an action that runs while the source is being subscribed.</summary>
        public Action<IObserver<int>> OnSubscribe { get; set; }

        /// <summary>Gets the most recent observer.</summary>
        public IObserver<int> Observer { get; private set; }

        /// <summary>Gets the number of subscriptions.</summary>
        public int SubscribeCount { get; private set; }

        /// <summary>Gets the number of released subscriptions.</summary>
        public int DisposeCount { get; private set; }

        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<int> observer)
        {
            SubscribeCount++;
            Observer = observer;
            OnSubscribe?.Invoke(observer);
            return Scope.Create(this, static source => source.DisposeCount++);
        }
    }

    /// <summary>Forwards every notification to a callback without protecting the caller.</summary>
    /// <param name="onNext">The value callback.</param>
    /// <param name="onError">The error callback.</param>
    /// <param name="onCompleted">The completion callback.</param>
    private sealed class CallbackObserver(Action<int> onNext, Action<Exception> onError, Action onCompleted) : IObserver<int>
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => onCompleted();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => onError(error);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(int value) => onNext(value);
    }
}
