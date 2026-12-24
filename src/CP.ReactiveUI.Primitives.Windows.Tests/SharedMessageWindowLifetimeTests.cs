// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the lifetime and the error handling of the shared message window.</summary>
public sealed class SharedMessageWindowLifetimeTests
{
    /// <summary>The event id for an exception that no observer handled.</summary>
    private const int ObserverFailedEventId = 2300;

    /// <summary>Restores the logger factory of the test process.</summary>
    [After(Test)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RestoreLogging() => TestLogging.UseConsoleLogger();

    /// <summary>Verifies that a failed window creation reaches the observer and that the next subscription creates a window.</summary>
    /// <param name="canRegister">A value indicating whether the window class can be registered.</param>
    /// <param name="unregisteredCount">The expected number of unregistered classes after the failure.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 1)]
    public async Task FailedWindowCreation_EndsTheStreamAndCanBeRetriedAsync(bool canRegister, int unregisteredCount)
    {
        using var window = new FakeMessageWindow { CanRegister = canRegister, CanCreate = false };
        var failed = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var failedSubscription = SharedMessageWindow.WindowMessageEvents.Subscribe(failed);
        window.RunMessageLoop();

        await Assert.That(failed.Error).IsTypeOf<Win32Exception>();
        await Assert.That(window.UnregisteredCount).IsEqualTo(unregisteredCount);
        await Assert.That(SharedMessageWindow.Handle).IsEqualTo(0L);

        window.CanRegister = true;
        window.CanCreate = true;
        var retried = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var retriedSubscription = SharedMessageWindow.WindowMessageEvents.Subscribe(retried);
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_APP));
        window.RunMessageLoop();

        await Assert.That(retried.Values.Count).IsEqualTo(One);
        await Assert.That(retried.Values[0].Msg).IsEqualTo(WindowsMessages.WM_APP);
        await Assert.That(retried.Error).IsNull();
        await Assert.That(window.CreatedCount).IsEqualTo(One);
    }

    /// <summary>Verifies that a WM_CLOSE from another process does not destroy the window, and that disposal does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExternalClose_IsPublishedAndOnlyDisposalDestroysTheWindowAsync()
    {
        using var window = new FakeMessageWindow();
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        var subscription = SharedMessageWindow.WindowMessageEvents.Subscribe(observer);
        nuint closeResult = One;
        var destroyedByClose = -1;
        var handle = 0L;
        window.Enqueue(() =>
        {
            handle = SharedMessageWindow.Handle;
            closeResult = window.Send(WindowsMessages.WM_CLOSE);
            destroyedByClose = window.DestroyedCount;
        });
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_APP));
        window.Enqueue(subscription.Dispose);
        window.RunMessageLoop();

        await Assert.That(handle).IsEqualTo(FakeMessageWindow.WindowHandle);
        await Assert.That(closeResult).IsEqualTo((nuint)0U);
        await Assert.That(destroyedByClose).IsEqualTo(0);
        await Assert.That(observer.Values.Count).IsEqualTo(Two);
        await Assert.That(observer.Values[0].Msg).IsEqualTo(WindowsMessages.WM_CLOSE);
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(window.DestroyedCount).IsEqualTo(One);
        await Assert.That(window.UnregisteredCount).IsEqualTo(One);
        await Assert.That(SharedMessageWindow.Handle).IsEqualTo(0L);
    }

    /// <summary>Verifies that a destroyed window completes the stream and that the next subscription creates a new one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DestroyedWindow_CompletesTheStreamAndCanBeReplacedAsync()
    {
        using var window = new FakeMessageWindow();
        var stream = SharedMessageWindow.WindowMessageEvents;
        var first = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var firstSubscription = stream.Subscribe(first);
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_DESTROY));
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_APP));
        window.RunMessageLoop();

        await Assert.That(first.Values).IsEmpty();
        await Assert.That(first.Completed).IsTrue();

        var second = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var secondSubscription = stream.Subscribe(second);
        window.RunMessageLoop();

        await Assert.That(second.Values.Count).IsEqualTo(One);
        await Assert.That(window.CreatedCount).IsEqualTo(Two);
    }

    /// <summary>Verifies that a subscription disposed before the window exists closes the window without publishing its handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposalBeforeCreation_ClosesTheWindowAsync()
    {
        using var window = new FakeMessageWindow();
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        List<long> handles = [];
        using var handleSubscription = SharedMessageWindow.ObserveHandleChanges().Subscribe(handles.Add);
        SharedMessageWindow.WindowMessageEvents.Subscribe(observer).Dispose();
        window.RunMessageLoop();

        await Assert.That(window.DestroyedCount).IsEqualTo(One);
        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(handles.Exists(static handle => handle != 0)).IsFalse();
    }

    /// <summary>Verifies that a setup callback that throws on the message loop ends only its own stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingSetup_ReachesTheObserverAndTheLoopContinuesAsync()
    {
        using var window = new FakeMessageWindow();
        var failure = new InvalidOperationException("setup");
        var teardownCount = 0;
        var other = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        var failing = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var otherSubscription = SharedMessageWindow.WindowMessageEvents.Subscribe(other);
        using var failingSubscription = SharedMessageWindow
            .ObserveWindowMessages(_ => throw failure, _ => teardownCount++)
            .Subscribe(failing);
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_APP));
        window.RunMessageLoop();

        await Assert.That(failing.Error).IsSameReferenceAs(failure);
        await Assert.That(failing.Values).IsEmpty();
        await Assert.That(teardownCount).IsEqualTo(0);
        await Assert.That(other.Values.Count).IsEqualTo(One);
        await Assert.That(other.Error).IsNull();
    }

    /// <summary>Verifies that an exception of a handle observer is logged and does not end the message loop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingHandleObserver_IsLoggedAndTheLoopContinuesAsync()
    {
        List<LoggedEntry> entries = [];
        using var factory = new RecordingLoggerFactory(entries.Add);
        WindowsLogging.LoggerFactory = factory;
        using var window = new FakeMessageWindow();
        var failure = new InvalidOperationException("handle");
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var handleSubscription = SharedMessageWindow.ObserveHandleChanges().Subscribe(handle =>
        {
            if (handle != 0)
            {
                throw failure;
            }
        });
        using var subscription = SharedMessageWindow.WindowMessageEvents.Subscribe(observer);
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_APP));
        window.RunMessageLoop();

        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(entries[0].EventId).IsEqualTo(ObserverFailedEventId);
        await Assert.That(entries[0].Level).IsEqualTo(LogLevel.Error);
        await Assert.That(entries[0].Exception).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies that a handle observer that throws does not end the handle changes of the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingHandleObserver_EndsAloneAsync()
    {
        using var log = new RecordedLog();
        using var window = new FakeMessageWindow();
        List<long> before = [];
        List<long> after = [];
        var failingCount = 0;
        using var beforeSubscription = SharedMessageWindow.ObserveHandleChanges().Subscribe(before.Add);
        using var failingSubscription = SharedMessageWindow.ObserveHandleChanges().Where(static handle => handle != 0).Subscribe(_ =>
        {
            failingCount++;
            throw new InvalidOperationException("handle");
        });
        using var afterSubscription = SharedMessageWindow.ObserveHandleChanges().Subscribe(after.Add);
        for (var windowCount = 0; windowCount < Two; windowCount++)
        {
            using var subscription = SharedMessageWindow.WindowMessageEvents.Subscribe(new CoreInteropCoverageTests.RecordingObserver<WindowMessage>());
            window.RunMessageLoop();
        }

        await Assert.That(before.FindAll(static handle => handle == FakeMessageWindow.WindowHandle).Count).IsEqualTo(Two);
        await Assert.That(after.FindAll(static handle => handle == FakeMessageWindow.WindowHandle).Count).IsEqualTo(Two);
        await Assert.That(failingCount).IsEqualTo(One);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
    }

    /// <summary>Verifies that observers that throw end alone and never throw into the window procedure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingMessageObservers_EndAloneAsync()
    {
        using var window = new FakeMessageWindow();
        using var isolation = SharedMessageWindow.WindowMessageEvents.Subscribe(new CoreInteropCoverageTests.RecordingObserver<WindowMessage>());
        Task assertions = null;
        window.Enqueue(() => assertions = SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            SharedMessageWindow.WindowMessageEvents,
            () => _ = window.Send(WindowsMessages.WM_APP)));
        window.RunMessageLoop();

        await assertions;
    }

    /// <summary>Verifies that an observer exception stays inside the window procedure and reaches the error handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingMessageObserver_DoesNotLeaveTheWindowProcedureAsync()
    {
        using var window = new FakeMessageWindow();
        var failure = new InvalidOperationException("message");
        Exception reported = null;
        var other = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        using var failing = SharedMessageWindow.WindowMessageEvents.Subscribe(_ => throw failure, error => reported = error, static () => { });
        using var subscription = SharedMessageWindow.WindowMessageEvents.Subscribe(other);
        nuint result = 0;
        window.Enqueue(() => result = window.Send(WindowsMessages.WM_APP));
        window.Enqueue(() => _ = window.Send(WindowsMessages.WM_APP));
        window.RunMessageLoop();

        await Assert.That(reported).IsSameReferenceAs(failure);
        await Assert.That(result).IsEqualTo((nuint)FakeMessageWindow.DefaultResult);
        await Assert.That(other.Values.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies that the window procedure returns the default result when a direct observer throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowProcedure_ContainsObserverExceptionsAndLargeResultsAsync()
    {
        using var window = new FakeMessageWindow();
        var failure = new InvalidOperationException("direct");
        var observer = new ThrowingObserver<WindowMessage>(failure);
        var defaultResult = SharedMessageWindow.ProcessWindowMessageForTesting(observer, 0, WindowsMessages.WM_APP, 0, 0);
        var largeResult = SharedMessageWindow.ProcessWindowMessageForTesting(new AnsweringObserver(ulong.MaxValue), 0, WindowsMessages.WM_APP, 0, 0);

        await Assert.That(defaultResult).IsEqualTo((nuint)FakeMessageWindow.DefaultResult);
        await Assert.That(observer.Errors.Count).IsEqualTo(One);
        await Assert.That(observer.Errors[Zero]).IsSameReferenceAs(failure);
        await Assert.That(largeResult).IsEqualTo(unchecked((nuint)ulong.MaxValue));
    }

    /// <summary>Verifies that a handle published while a listener is disposed does not start a setup without a teardown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlePublishedDuringDisposal_DoesNotRunSetupAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        List<long> setupHandles = [];
        List<long> teardownHandles = [];
        var subscription = SharedMessageWindow.ObserveWindowMessages(setupHandles.Add, TearDown).Subscribe(static _ => { });
        handles.OnNext((nint)FakeMessageWindow.WindowHandle);

        subscription.Dispose();

        await Assert.That(setupHandles.Count).IsEqualTo(One);
        await Assert.That(setupHandles[0]).IsEqualTo(FakeMessageWindow.WindowHandle);
        await Assert.That(teardownHandles.Count).IsEqualTo(One);
        await Assert.That(teardownHandles[0]).IsEqualTo(FakeMessageWindow.WindowHandle);

        void TearDown(long handle)
        {
            teardownHandles.Add(handle);
            handles.OnNext(One);
        }
    }

    /// <summary>Verifies that a teardown callback that throws ends the stream, and never runs twice for one handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingTeardown_ReachesTheObserverOnceAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        var failure = new InvalidOperationException("teardown");
        var teardownCount = 0;
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        var subscription = SharedMessageWindow.ObserveWindowMessages(static _ => { }, _ => Fail()).Subscribe(observer);

        handles.OnNext((nint)FakeMessageWindow.WindowHandle);
        handles.OnNext(0);
        subscription.Dispose();

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(teardownCount).IsEqualTo(One);

        void Fail()
        {
            teardownCount++;
            throw failure;
        }
    }

    /// <summary>Verifies that disposal releases both subscriptions when the teardown callback throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingTeardownDuringDisposal_ReleasesTheSubscriptionsAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        var setupCount = 0;
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowMessage>();
        var subscription = SharedMessageWindow
            .ObserveWindowMessages(_ => setupCount++, static _ => throw new InvalidOperationException("teardown"))
            .Subscribe(observer);
        handles.OnNext((nint)FakeMessageWindow.WindowHandle);

        await Assert.That(subscription.Dispose).Throws<InvalidOperationException>();
        handles.OnNext((nint)FakeMessageWindow.WindowHandle);
        messages.OnNext(new(0, WindowsMessages.WM_APP, 0, 0));

        await Assert.That(setupCount).IsEqualTo(One);
        await Assert.That(observer.Values).IsEmpty();
    }

    /// <summary>Verifies that a missing lifecycle callback is rejected before a stream exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingLifecycleCallback_IsRejectedAsync()
    {
        await Assert.That(static () => SharedMessageWindow.ObserveWindowMessages(null, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(static () => SharedMessageWindow.ObserveWindowMessages(static _ => { }, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Answers every message.</summary>
    /// <param name="result">The message result.</param>
    private sealed class AnsweringObserver(ulong result) : IObserver<WindowMessage>
    {
        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => GC.KeepAlive(error);

        /// <inheritdoc />
        public void OnNext(WindowMessage value)
        {
            value.Handled = true;
            value.Result = result;
        }
    }
}
