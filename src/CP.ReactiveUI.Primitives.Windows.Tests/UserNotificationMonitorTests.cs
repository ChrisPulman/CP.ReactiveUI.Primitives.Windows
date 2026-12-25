// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the state that tells whether the user can see a notification.</summary>
public sealed class UserNotificationMonitorTests
{
    /// <summary>The handle of the shared window.</summary>
    private const int WindowHandle = 0x2468;

    /// <summary>The time between two readings.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    /// <summary>The longest time to wait for a state of this computer.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies Windows reports a documented state, or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetState_RealComputer_IsDocumentedAsync()
    {
        var state = UserNotificationMonitor.GetState();

        await Assert.That((int)state).IsBetween(Zero, Seven);
    }

    /// <summary>Verifies the numbers of the states.</summary>
    /// <param name="state">The state.</param>
    /// <param name="expected">The value in shellapi.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(UserNotificationState.NotPresent, 1)]
    [Arguments(UserNotificationState.Busy, 2)]
    [Arguments(UserNotificationState.FullScreenDirect3D, 3)]
    [Arguments(UserNotificationState.PresentationMode, 4)]
    [Arguments(UserNotificationState.AcceptsNotifications, 5)]
    [Arguments(UserNotificationState.QuietTime, 6)]
    [Arguments(UserNotificationState.AppInForeground, 7)]
    public async Task UserNotificationState_HasTheNativeValueAsync(UserNotificationState state, int expected) =>
        await Assert.That((int)state).IsEqualTo(expected);

    /// <summary>Verifies the stream of this computer starts with its state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_RealComputer_StartsWithStateAsync()
    {
        var received = new TaskCompletionSource<UserNotificationState>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = UserNotificationMonitor.ObserveState().Subscribe(state => received.TrySetResult(state));
        var state = await TaskTimeout.WithinAsync(received.Task, Timeout);

        await Assert.That((int)state).IsBetween(Zero, Seven);
        await Assert.That(UserNotificationMonitor.DefaultInterval).IsEqualTo(Interval);
    }

    /// <summary>Verifies the timer and the message of Windows cause a reading, and equal states are delivered once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_TimerAndMessage_DeliverChangesAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        var clock = new ManualTimeProvider();
        var current = UserNotificationState.AcceptsNotifications;
        var reads = 0;
        var states = new CoreInteropCoverageTests.RecordingObserver<UserNotificationState>();
        using (UserNotificationMonitor.ObserveCore(messages, Read, Interval, clock).Subscribe(states))
        {
            await Assert.That(reads).IsEqualTo(One);

            clock.Advance(Interval);
            current = UserNotificationState.Busy;
            clock.Advance(Interval);
            current = UserNotificationState.NotPresent;
            messages.OnNext(new(WindowHandle, WindowsMessages.WM_NULL, Zero, Zero));
            await Assert.That(reads).IsEqualTo(Three);
            messages.OnNext(new(WindowHandle, WindowsMessages.WM_SETTINGCHANGE, Zero, Zero));
        }

        await Assert.That(states.Values).IsEquivalentTo(
            [UserNotificationState.AcceptsNotifications, UserNotificationState.Busy, UserNotificationState.NotPresent],
            CollectionOrdering.Matching);
        await Assert.That(clock.ActiveTimers).IsEqualTo(Zero);
        await Assert.That(messages.HasObservers).IsFalse();

        UserNotificationState Read()
        {
            reads++;
            return current;
        }
    }

    /// <summary>Verifies the stream ends with the shared window, and stops its timer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_WindowError_EndsStreamAsync()
    {
        var failure = new Win32Exception(Five);
        UncheckedObservable<WindowMessage> messages = new();
        var clock = new ManualTimeProvider();
        var states = new CoreInteropCoverageTests.RecordingObserver<UserNotificationState>();
        using var subscription = UserNotificationMonitor.ObserveCore(messages, static () => UserNotificationState.Busy, Interval, clock).Subscribe(states);

        messages.Observer.OnError(failure);

        await Assert.That(states.Error).IsSameReferenceAs(failure);
        await Assert.That(clock.ActiveTimers).IsEqualTo(Zero);
    }

    /// <summary>Verifies an observer that throws ends its own subscription, also when the timer calls it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_ThrowingObserver_StopsTimerAsync()
    {
        using var log = new RecordedLog();
        using var messages = new ManualObservable<WindowMessage>();
        var clock = new ManualTimeProvider();
        var failure = new InvalidOperationException("observer");
        var state = UserNotificationState.Busy;
        var observer = new CoreInteropCoverageTests.RecordingObserver<UserNotificationState>();
        using var subscription = UserNotificationMonitor.ObserveCore(messages, () => state, Interval, clock).Subscribe(
            value =>
            {
                observer.OnNext(value);
                if (value is UserNotificationState.AcceptsNotifications)
                {
                    throw failure;
                }
            },
            observer.OnError);

        state = UserNotificationState.AcceptsNotifications;
        await Assert.That(() => clock.Advance(Interval)).ThrowsNothing();

        await Assert.That(observer.Values.Count).IsEqualTo(Two);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
        await Assert.That(clock.ActiveTimers).IsEqualTo(Zero);
    }

    /// <summary>Verifies the interval.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_InvalidInterval_ThrowsAsync() =>
        await Assert.That(static () => UserNotificationMonitor.ObserveState(TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
}
