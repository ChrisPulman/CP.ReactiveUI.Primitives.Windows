// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies event ordering, release, and failure reporting without a provider.</summary>
public sealed class WmiEventSubscriptionTests
{
    /// <summary>The fixture namespace.</summary>
    private const string Namespace = @"root\fixture";

    /// <summary>The fixture query.</summary>
    private const string Wql = "SELECT * FROM FixtureEvent";

    /// <summary>The longest wait for the delivery thread, in seconds.</summary>
    private const int CompletionSeconds = 30;

    /// <summary>The number of fixture events.</summary>
    private const int EventCount = 2;

    /// <summary>Verifies events arrive in order until disposal, which releases the registration without an error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_DuringDelivery_StopsAndReleasesAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<WmiRow>();
        WmiEventSubscription? subscription = null;
        var connection = new FakeWmiConnection(
            FakeWmiConnection.Row(1),
            static () => new(WmiReadStatus.TimedOut),
            FakeWmiConnection.Row(EventCount),
            () =>
            {
                subscription!.Dispose();
                return FakeWmiConnection.Row(null)();
            });
        subscription = new(() => connection, Wql, observer);
        subscription.Start();
        await WaitAsync(subscription);

        await Assert.That(observer.Values.Count).IsEqualTo(EventCount);
        await Assert.That(observer.Values[0].Properties["Value"]).IsEqualTo(1);
        await Assert.That(observer.Values[1].Properties["Value"]).IsEqualTo(EventCount);
        await Assert.That(observer.Error).IsNull();
        await Assert.That(connection.Query).IsEqualTo(Wql);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies a failed connection reaches the observer after the subscribing thread is free.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Start_FailedConnection_ReportsErrorAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<WmiRow>();
        var subscription = new WmiEventSubscription(static () => throw new UnauthorizedAccessException(), Wql, observer);
        subscription.Start();
        await WaitAsync(subscription);

        await Assert.That(observer.Error).IsTypeOf<UnauthorizedAccessException>();
        await Assert.That(observer.Values).IsEmpty();
    }

    /// <summary>Verifies a rejected query releases the connection before the error is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Start_RejectedQuery_ReleasesConnectionAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<WmiRow>();
        var connection = new FakeWmiConnection { RejectQueries = true };
        var subscription = new WmiEventSubscription(() => connection, Wql, observer);
        subscription.Start();
        await WaitAsync(subscription);

        await Assert.That(observer.Error).IsTypeOf<WindowsManagementException>();
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(0);
    }

    /// <summary>Verifies a failed read ends the stream after the events that came before it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_ProviderFailure_ReportsErrorAfterEventsAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<WmiRow>();
        var failure = new WindowsManagementException("lost");
        var connection = new FakeWmiConnection(FakeWmiConnection.Row(1), () => throw failure);
        var subscription = new WmiEventSubscription(() => connection, Wql, observer);
        subscription.Start();
        await WaitAsync(subscription);

        await Assert.That(observer.Values.Count).IsEqualTo(1);
        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies the end of an event stream is a failure, because event queries never complete.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_StreamEnds_ReportsErrorAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<WmiRow>();
        var subscription = new WmiEventSubscription(static () => new FakeWmiConnection(), Wql, observer);
        subscription.Start();
        await WaitAsync(subscription);

        await Assert.That(observer.Error).IsTypeOf<WindowsManagementException>();
        await Assert.That(observer.Completed).IsFalse();
    }

    /// <summary>Verifies a failure caused by disposal stays silent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_FailureAfterDisposal_IsSilentAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<WmiRow>();
        WmiEventSubscription? subscription = null;
        var connection = new FakeWmiConnection(() =>
        {
            subscription!.Dispose();
            throw new WindowsManagementException();
        });
        subscription = new(() => connection, Wql, observer);
        subscription.Start();
        await WaitAsync(subscription);

        await Assert.That(observer.Error).IsNull();
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies another thread can dispose the subscription while the observer waits for that thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_OnOtherThreadDuringOnNext_DoesNotWaitAsync()
    {
        WmiEventSubscription? subscription = null;
        var observer = new BlockingObserver(() => subscription!.Dispose());
        var connection = new FakeWmiConnection(FakeWmiConnection.Row(1), FakeWmiConnection.Row(EventCount));
        subscription = new(() => connection, Wql, observer);
        using var registered = new ManualResetEventSlim();
        subscription.Deliver(registered);

        await Assert.That(observer.Finished).IsTrue();
        await Assert.That(observer.NextCount).IsEqualTo(1);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies an observer exception releases the registration and is not reported as a provider failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnNext_ObserverThrows_ReleasesAndSurfacesExceptionAsync()
    {
        var observer = new ThrowingObserver();
        var connection = new FakeWmiConnection(FakeWmiConnection.Row(1));
        var subscription = new WmiEventSubscription(() => connection, Wql, observer);
        using var registered = new ManualResetEventSlim();

        await Assert.That(() => subscription.Deliver(registered)).Throws<UnauthorizedAccessException>();
        await Assert.That(registered.IsSet).IsTrue();
        await Assert.That(observer.ErrorCount).IsEqualTo(0);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies the public stream is cold and opens the requested namespace for each subscription.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserveChanges_EachSubscription_OpensNamespaceAsync()
    {
        var opened = new List<string>();
        var reported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stream = WindowsManagement.ObserveChanges(Namespace, Wql, path =>
        {
            opened.Add(path);
            return new FakeWmiConnection();
        });
        await Assert.That(opened).IsEmpty();

        using var subscription = stream.Subscribe(new ErrorObserver(reported));
        var error = await TaskTimeout.WithinAsync(reported.Task, TimeSpan.FromSeconds(CompletionSeconds));

        await Assert.That(error).IsTypeOf<WindowsManagementException>();
        await Assert.That(opened.Count).IsEqualTo(1);
        await Assert.That(opened[0]).IsEqualTo(Namespace);
    }

    /// <summary>Waits for the delivery thread to release its registration.</summary>
    /// <param name="subscription">The subscription.</param>
    /// <returns>The wait.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Task WaitAsync(WmiEventSubscription subscription) =>
        TaskTimeout.WithinAsync(subscription.Completion, TimeSpan.FromSeconds(CompletionSeconds));

    /// <summary>Runs an action on another thread for each event and waits for it, as a synchronous dispatcher call does.</summary>
    /// <param name="action">The action.</param>
    private sealed class BlockingObserver(Action action) : IObserver<WmiRow>
    {
        /// <summary>Gets the number of events.</summary>
        internal int NextCount { get; private set; }

        /// <summary>Gets a value indicating whether the last action finished in time.</summary>
        internal bool Finished { get; private set; }

        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
        }

        /// <inheritdoc />
        public void OnNext(WmiRow value)
        {
            NextCount++;
            var thread = new Thread(() => action()) { IsBackground = true };
            thread.Start();
            Finished = thread.Join(TimeSpan.FromSeconds(CompletionSeconds));
        }
    }

    /// <summary>Fails while handling an event with an exception that a provider could also raise.</summary>
    private sealed class ThrowingObserver : IObserver<WmiRow>
    {
        /// <summary>Gets the number of reported errors.</summary>
        internal int ErrorCount { get; private set; }

        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        public void OnError(Exception error) => ErrorCount++;

        /// <inheritdoc />
        public void OnNext(WmiRow value) => throw new UnauthorizedAccessException();
    }

    /// <summary>Publishes the terminal error.</summary>
    /// <param name="reported">Receives the error.</param>
    private sealed class ErrorObserver(TaskCompletionSource<Exception> reported) : IObserver<WmiRow>
    {
        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => reported.TrySetResult(error);

        /// <inheritdoc />
        public void OnNext(WmiRow value)
        {
        }
    }
}
