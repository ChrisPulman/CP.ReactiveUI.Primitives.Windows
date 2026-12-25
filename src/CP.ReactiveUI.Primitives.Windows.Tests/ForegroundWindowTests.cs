// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the stream of the window that the user works with.</summary>
public sealed class ForegroundWindowTests
{
    /// <summary>The window that is in the foreground at the subscription.</summary>
    private static readonly IntPtr FirstWindow = new(One);

    /// <summary>The window that comes to the foreground later.</summary>
    private static readonly IntPtr SecondWindow = new(Two);

    /// <summary>Verifies the current window is read after the events are observed, and later windows follow without repetition.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_Changes_AreDistinctAndHaveAWindowAsync()
    {
        using var events = new ManualObservable<WinEventInfo>();
        var wasObserved = false;
        var observer = new CoreInteropCoverageTests.RecordingObserver<IInteropWindow>();
        var subscription = WinEventHook.ObserveForegroundWindow(
            events,
            () =>
            {
                wasObserved = events.HasObservers;
                return FirstWindow;
            }).Subscribe(observer);

        events.OnNext(CreateEvent(FirstWindow));
        events.OnNext(CreateEvent(IntPtr.Zero));
        events.OnNext(CreateEvent(SecondWindow));
        events.OnNext(CreateEvent(SecondWindow));
        events.OnNext(CreateEvent(FirstWindow));
        subscription.Dispose();

        await Assert.That(wasObserved).IsTrue();
        await Assert.That(observer.Values.ConvertAll(static window => window.Handle)).IsEquivalentTo([FirstWindow, SecondWindow, FirstWindow], CollectionOrdering.Matching);
        await Assert.That(events.HasObservers).IsFalse();
    }

    /// <summary>Verifies a moment without a foreground window gives no value, and the end of the events ends the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_NoWindow_GivesNoValueAsync()
    {
        using var events = new ManualObservable<WinEventInfo>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<IInteropWindow>();
        using var subscription = WinEventHook.ObserveForegroundWindow(events, static () => IntPtr.Zero).Subscribe(observer);

        events.Complete();

        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies a hook that Windows rejects gives its error and no window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_RejectedHook_GivesOnlyTheErrorAsync()
    {
        using var scope = WinEventHook.OverrideOperationsForTesting(new HookOperationsStub(IntPtr.Zero));
        var observer = new CoreInteropCoverageTests.RecordingObserver<IInteropWindow>();

        using var subscription = WinEventHook.ObserveForegroundWindow(WinEventHook.ObserveWinEvents(WinEvents.EVENT_SYSTEM_FOREGROUND), static () => FirstWindow).Subscribe(observer);

        await Assert.That(observer.Error).IsTypeOf<Win32Exception>();
        await Assert.That(observer.Values).IsEmpty();
    }

    /// <summary>Verifies an observer that throws on the first window ends its subscription and releases the events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_ObserverThrows_ReleasesTheEventsAsync()
    {
        using var log = new RecordedLog();
        using var events = new ManualObservable<WinEventInfo>();
        var failure = new InvalidOperationException("The observer failed.");
        var observer = new ThrowingObserver<IInteropWindow>(failure);

        using var subscription = WinEventHook.ObserveForegroundWindow(events, static () => FirstWindow).Subscribe(observer);

        await Assert.That(events.HasObservers).IsFalse();
        await Assert.That(observer.ValueCount).IsEqualTo(One);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies an observer that takes only the current window gets one window, and the hook is removed once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_OnlyTheCurrentWindow_RemovesTheHookOnceAsync()
    {
        var hook = new HookOperationsStub(FirstWindow);
        using var scope = WinEventHook.OverrideOperationsForTesting(hook);
        var observer = new CoreInteropCoverageTests.RecordingObserver<IInteropWindow>();
        var subscription = WinEventHook.ObserveForegroundWindow(WinEventHook.ObserveWinEvents(WinEvents.EVENT_SYSTEM_FOREGROUND), static () => FirstWindow).Take(One).Subscribe(observer);
        var removalsAtTheEnd = hook.Removals;

        subscription.Dispose();

        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(removalsAtTheEnd).IsEqualTo(One);
        await Assert.That(hook.Removals).IsEqualTo(One);
    }

    /// <summary>Verifies an observer that throws on a later window loses its hook once, and a new subscription works.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_ObserverThrowsLater_RemovesTheHookOnceAsync()
    {
        using var log = new RecordedLog();
        var hook = new HookOperationsStub(FirstWindow);
        using var scope = WinEventHook.OverrideOperationsForTesting(hook);
        var stream = WinEventHook.ObserveForegroundWindow(WinEventHook.ObserveWinEvents(WinEvents.EVENT_SYSTEM_FOREGROUND), static () => IntPtr.Zero);
        var throwing = new ThrowingObserver<IInteropWindow>(new InvalidOperationException("The observer failed."));
        var subscription = stream.Subscribe(throwing);

        hook.Raise(WinEvents.EVENT_SYSTEM_FOREGROUND, FirstWindow);
        var removalsAfterTheFailure = hook.Removals;
        subscription.Dispose();
        var removalsAfterTheEnd = hook.Removals;
        var observer = new CoreInteropCoverageTests.RecordingObserver<IInteropWindow>();
        using (stream.Subscribe(observer))
        {
            hook.Raise(WinEvents.EVENT_SYSTEM_FOREGROUND, SecondWindow);
        }

        await Assert.That(throwing.ValueCount).IsEqualTo(One);
        await Assert.That(removalsAfterTheFailure).IsEqualTo(One);
        await Assert.That(removalsAfterTheEnd).IsEqualTo(One);
        await Assert.That(observer.Values.ConvertAll(static window => window.Handle)).IsEquivalentTo([SecondWindow], CollectionOrdering.Matching);
        await Assert.That(hook.Removals).IsEqualTo(Two);
    }

    /// <summary>Verifies Windows installs and removes the hook. The desktop can have no foreground window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveForegroundWindow_RealDesktop_EndsWithoutErrorAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<IInteropWindow>();
        var subscription = WinEventHook.ObserveForegroundWindow().Subscribe(observer);

        Application.DoEvents();
        subscription.Dispose();

        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Values.TrueForAll(static window => window.Handle != IntPtr.Zero)).IsTrue();
    }

    /// <summary>Creates a foreground event.</summary>
    /// <param name="windowHandle">The window of the event.</param>
    /// <returns>The event.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WinEventInfo CreateEvent(IntPtr windowHandle) =>
        WinEventInfo.Create(IntPtr.Zero, WinEvents.EVENT_SYSTEM_FOREGROUND, windowHandle, ObjectIdentifiers.Window, Zero, UIntFour, UIntEight);
}
