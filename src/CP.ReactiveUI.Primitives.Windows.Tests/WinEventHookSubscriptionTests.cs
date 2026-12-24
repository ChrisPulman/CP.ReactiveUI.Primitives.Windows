// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the lifetime and failure handling of event hooks without installing a native hook.</summary>
public sealed class WinEventHookSubscriptionTests
{
    /// <summary>The handle of the synthetic hook.</summary>
    private static readonly IntPtr HookHandle = new(FourThousandThreeHundredTwentyOne);

    /// <summary>Verifies the callback stays reachable and silent when Windows keeps the hook.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedRemovalKeepsCallbackReachableAndStopsDeliveryAsync()
    {
        var operations = new RecordingHookOperations { UnhookResult = false };
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var observer = new CoreInteropCoverageTests.RecordingObserver<WinEventInfo>();
        var subscription = WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_NAMECHANGE).Subscribe(observer);
        var installed = WinEventHook.IsCallbackInstalled(HookHandle);

        operations.Raise();
        subscription.Dispose();
        operations.Raise();

        await Assert.That(installed).IsTrue();
        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(operations.UnhookedHandles.Count).IsEqualTo(One);
        await Assert.That(WinEventHook.IsCallbackInstalled(HookHandle)).IsTrue();

        operations.UnhookResult = true;
        WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_NAMECHANGE).Subscribe(observer).Dispose();

        await Assert.That(WinEventHook.IsCallbackInstalled(HookHandle)).IsFalse();
        await Assert.That(operations.UnhookedHandles[One]).IsEqualTo(HookHandle);
    }

    /// <summary>Verifies disposal on another thread removes the hook through the installing context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposalOnAnotherThreadPostsRemovalToInstallingContextAsync()
    {
        var operations = new RecordingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var context = new RecordingContext();
        var observer = new CoreInteropCoverageTests.RecordingObserver<WinEventInfo>();
        var subscription = SubscribeWithContext(context, observer);

        DisposeOnAnotherThread(subscription);
        operations.Raise();

        await Assert.That(operations.UnhookedHandles).IsEmpty();
        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(WinEventHook.IsCallbackInstalled(HookHandle)).IsTrue();

        context.RunPosted();

        await Assert.That(operations.UnhookedHandles.Count).IsEqualTo(One);
        await Assert.That(WinEventHook.IsCallbackInstalled(HookHandle)).IsFalse();
    }

    /// <summary>Verifies removal is still attempted when the installing thread has no synchronization context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposalWithoutInstallingContextAttemptsRemovalOnThreadPoolAsync()
    {
        var operations = new RecordingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var subscription = SubscribeWithContext(null, new CoreInteropCoverageTests.RecordingObserver<WinEventInfo>());

        DisposeOnAnotherThread(subscription);
        var completed = await Task.WhenAny(operations.Unhooked.Task, Task.Delay(TimeSpan.FromSeconds(Ten)));

        await Assert.That(completed).IsSameReferenceAs(operations.Unhooked.Task);
        await Assert.That(await operations.Unhooked.Task).IsEqualTo(HookHandle);
    }

    /// <summary>Verifies an observer failure ends only that subscription and keeps the hook for the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserverFailureEndsOnlyThatSubscriptionAsync()
    {
        var operations = new RecordingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_NAMECHANGE), operations.Raise);

        await Assert.That(operations.Requests.Count).IsEqualTo(One);
        await Assert.That(operations.UnhookedHandles.Count).IsEqualTo(One);
    }

    /// <summary>Verifies the failure of the only observer removes the hook, reaches the observer, and leaves nothing to raise later.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailureOfTheOnlyObserverRemovesTheHookAsync()
    {
        var operations = new RecordingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        using var log = new RecordedLog();
        var context = new RecordingContext();
        var failure = new InvalidOperationException("The observer failed.");
        var observer = new ThrowingObserver<WinEventInfo>(failure);
        using var subscription = SubscribeWithContext(context, observer);

        operations.Raise();
        operations.Raise();

        await Assert.That(observer.ValueCount).IsEqualTo(One);
        await Assert.That(observer.Errors.Count).IsEqualTo(One);
        await Assert.That(observer.Errors[Zero]).IsSameReferenceAs(failure);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
        await Assert.That(operations.UnhookedHandles.Count).IsEqualTo(One);
        await Assert.That(context.PostedCount).IsEqualTo(Zero);
    }

    /// <summary>Verifies a hook that Windows rejects ends the sequence with the native error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectedHookPublishesNativeErrorAsync()
    {
        var operations = new RecordingHookOperations { Handle = IntPtr.Zero };
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var observer = new CoreInteropCoverageTests.RecordingObserver<WinEventInfo>();

        using var subscription = WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_NAMECHANGE).Subscribe(observer);

        await Assert.That(observer.Error).IsTypeOf<Win32Exception>();
        await Assert.That(operations.UnhookedHandles).IsEmpty();
        await Assert.That(static () => WinEventHook.OverrideOperationsForTesting(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the overloads pass the event range, sources, and flags to the hook.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OverloadsPassSourcesAndFlagsToHookAsync()
    {
        var operations = new RecordingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var observer = new CoreInteropCoverageTests.RecordingObserver<WinEventInfo>();
        IObservable<WinEventInfo>[] sources =
        [
            WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_CREATE),
            WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_CREATE, WinEvents.EVENT_OBJECT_DESTROY, Two, Three),
            WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_CREATE, WinEvents.EVENT_OBJECT_DESTROY, Two, Three, WinEventHookFlags.SkipOwnProcess),
        ];

        foreach (var source in sources)
        {
            source.Subscribe(observer).Dispose();
        }

        await Assert.That(operations.Requests[Zero]).IsEqualTo((WinEvents.EVENT_OBJECT_CREATE, WinEvents.EVENT_OBJECT_CREATE, Zero, Zero, WinEventHookFlags.None));
        await Assert.That(operations.Requests[One]).IsEqualTo((WinEvents.EVENT_OBJECT_CREATE, WinEvents.EVENT_OBJECT_DESTROY, Two, Three, WinEventHookFlags.None));
        await Assert.That(operations.Requests[Two]).IsEqualTo((WinEvents.EVENT_OBJECT_CREATE, WinEvents.EVENT_OBJECT_DESTROY, Two, Three, WinEventHookFlags.SkipOwnProcess));
    }

    /// <summary>Subscribes while a synchronization context is current.</summary>
    /// <param name="context">The context of the installing thread.</param>
    /// <param name="observer">The observer to subscribe.</param>
    /// <returns>The subscription.</returns>
    private static IDisposable SubscribeWithContext(SynchronizationContext context, IObserver<WinEventInfo> observer)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            return WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_NAMECHANGE).Subscribe(observer);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Disposes a subscription on a new thread and waits for it.</summary>
    /// <param name="subscription">The subscription to dispose.</param>
    private static void DisposeOnAnotherThread(IDisposable subscription)
    {
        var thread = new Thread(subscription.Dispose);
        thread.Start();
        thread.Join();
    }

    /// <summary>Records hook requests and raises events through the installed callback.</summary>
    private sealed class RecordingHookOperations : WinEventHook.WinEventHookOperations
    {
        /// <summary>The installed callback.</summary>
        private WinEventHook.WinEventDelegate _callback;

        /// <summary>Gets or sets the handle returned for a hook request.</summary>
        internal IntPtr Handle { get; set; } = HookHandle;

        /// <summary>Gets or sets a value indicating whether hook removal succeeds.</summary>
        internal bool UnhookResult { get; set; } = true;

        /// <summary>Gets the hook requests.</summary>
        internal List<(WinEvents Start, WinEvents End, int Process, int Thread, WinEventHookFlags Flags)> Requests { get; } = [];

        /// <summary>Gets the handles passed to hook removal.</summary>
        internal List<IntPtr> UnhookedHandles { get; } = [];

        /// <summary>Gets the first handle passed to hook removal.</summary>
        internal TaskCompletionSource<IntPtr> Unhooked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        internal override IntPtr SetWinEventHook(
            WinEvents eventMin,
            WinEvents eventMax,
            WinEventHook.WinEventDelegate callback,
            int processId,
            int threadId,
            WinEventHookFlags hookFlags)
        {
            _callback = callback;
            Requests.Add((eventMin, eventMax, processId, threadId, hookFlags));
            return Handle;
        }

        /// <inheritdoc />
        internal override bool UnhookWinEvent(IntPtr hookHandle)
        {
            UnhookedHandles.Add(hookHandle);
            _ = Unhooked.TrySetResult(hookHandle);
            return UnhookResult;
        }

        /// <summary>Raises one event the way Windows does.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Raise() => _callback(HookHandle, WinEvents.EVENT_OBJECT_NAMECHANGE, new(One), ObjectIdentifiers.Window, Zero, UIntFour, UIntEight);
    }

    /// <summary>Keeps posted work until the test runs it.</summary>
    private sealed class RecordingContext : SynchronizationContext
    {
        /// <summary>The posted work.</summary>
        private readonly ConcurrentQueue<Action> _posted = new();

        /// <summary>Gets the number of posted work items that have not run.</summary>
        internal int PostedCount => _posted.Count;

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object state) => _posted.Enqueue(() => d(state));

        /// <summary>Runs the posted work.</summary>
        internal void RunPosted()
        {
            while (_posted.TryDequeue(out var work))
            {
                work();
            }
        }
    }
}
