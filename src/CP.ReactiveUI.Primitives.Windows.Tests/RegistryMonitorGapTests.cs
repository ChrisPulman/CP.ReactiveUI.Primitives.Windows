// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using ReactiveUI.Primitives.Concurrency;
using TUnit.Assertions.Enums;
using NativeVoid = global::ReactiveUI.Primitives.RxVoid;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>
/// Verifies that <see cref="RegistryMonitor"/> loses no change between a report and the next registration. Windows reports one
/// change for each registration, and Microsoft does not document what happens to a change while there is no registration.
/// </summary>
public sealed class RegistryMonitorGapTests
{
    /// <summary>Defines the longest time to wait for a notification.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the key is watched again before the observer runs, so a change that the observer causes is reported too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_ChangeWhileObserverRuns_IsReportedAsync()
    {
        using var registry = new SingleReportRegistry();
        var completion = CreateCompletion();
        List<bool> watched = [];
        using var subscription = Observe().Subscribe(change =>
        {
            watched.Add(registry.IsWatched);
            if (watched.Count == Two)
            {
                _ = completion.TrySetResult(true);
                return;
            }

            registry.Change();
        });
        registry.Change();
        await TaskTimeout.WithinAsync(completion.Task, Timeout);

        await Assert.That(watched).IsEquivalentTo([true, true], CollectionOrdering.Matching);
    }

    /// <summary>Verifies an observer of a real key gets a change that it made itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_ObserverChangesRealKey_IsReportedAsync()
    {
        var path = $@"Software\CP.ReactiveUI.Primitives.Windows.Tests\{Guid.NewGuid():N}";
        using var key = Registry.CurrentUser.CreateSubKey(path);
        try
        {
            var completion = CreateCompletion();
            var count = 0;
            using var subscription = RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, path).Subscribe(change =>
            {
                count++;
                if (count == One)
                {
                    key.SetValue("Observer", count);
                    return;
                }

                _ = completion.TrySetResult(true);
            });
            key.SetValue("Writer", One);
            await TaskTimeout.WithinAsync(completion.Task, Timeout);

            await Assert.That(count).IsEqualTo(Two);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path);
        }
    }

    /// <summary>Verifies the key is watched when the subscription returns, also inside work of the current-thread scheduler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_InsideCurrentThreadWork_WatchesBeforeSubscribeReturnsAsync()
    {
        using var registry = new SingleReportRegistry();
        bool? isWatched = null;
        IDisposable? subscription = null;
        using var work = Sequencer.CurrentThread.Schedule(() =>
        {
            subscription = Observe().Subscribe(static change => { });
            isWatched = registry.IsWatched;
        });
        subscription?.Dispose();

        await Assert.That(isWatched).IsTrue();
        await Assert.That(registry.Key?.IsClosed).IsTrue();
    }

    /// <summary>Verifies a change that happens while the observer runs waits until the observer returned.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_ChangeWhileObserverRuns_NeverOverlapsAsync()
    {
        const int ChangeCount = 200;
        using var registry = new SingleReportRegistry();
        var completion = CreateCompletion();
        var active = 0;
        var overlaps = 0;
        var count = 0;
        using var subscription = Observe().Subscribe(change =>
        {
            overlaps += Interlocked.Increment(ref active) - 1;
            count++;
            registry.Change();
            _ = Thread.Yield();
            _ = Interlocked.Decrement(ref active);
            if (count == ChangeCount)
            {
                _ = completion.TrySetResult(true);
            }
        });
        registry.Change();
        await TaskTimeout.WithinAsync(completion.Task, Timeout);

        await Assert.That(overlaps).IsEqualTo(0);
    }

    /// <summary>Verifies an observer can end the subscription. The key is then closed and never registered again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_DisposeInsideObserver_ClosesKeyAsync()
    {
        using var registry = new SingleReportRegistry();
        var completion = CreateCompletion();
        var count = 0;
        IDisposable? subscription = null;
        subscription = Observe().Subscribe(change =>
        {
            count++;
            subscription?.Dispose();
            registry.Change();
            _ = completion.TrySetResult(true);
        });
        registry.Change();
        await TaskTimeout.WithinAsync(completion.Task, Timeout);

        await Assert.That(count).IsEqualTo(1);
        await Assert.That(registry.Registrations).IsEqualTo(Two);
        await Assert.That(registry.Key?.IsClosed).IsTrue();
    }

    /// <summary>Verifies a subscription that ends before its scheduler registers the key never registers it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_DisposeBeforeScheduledRegistration_NeverRegistersAsync()
    {
        using var registry = new SingleReportRegistry();
        var scheduled = new VirtualClock();
        var count = 0;
        using (RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, @"Software\Fake", scheduled).Subscribe(change => count++))
        {
            await Assert.That(registry.IsWatched).IsFalse();
        }

        scheduled.AdvanceBy(TimeSpan.FromSeconds(One));

        await Assert.That(count).IsEqualTo(0);
        await Assert.That(registry.Registrations).IsEqualTo(0);
    }

    /// <summary>Verifies a failed registration ends the stream after the change that came before it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_KeyDeleted_ReportsChangeAndErrorAsync()
    {
        const int ErrorKeyDeleted = 1018;
        using var registry = new SingleReportRegistry();
        var completion = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var count = 0;
        using var subscription = Observe().Subscribe(change => count++, error => completion.TrySetResult(error));
        registry.Result = ErrorKeyDeleted;
        registry.Change();
        var failure = await TaskTimeout.WithinAsync(completion.Task, Timeout);

        await Assert.That(count).IsEqualTo(1);
        await Assert.That(((Win32Exception)failure).NativeErrorCode).IsEqualTo(ErrorKeyDeleted);
    }

    /// <summary>Verifies the key is closed without a call of the observer when it cannot be watched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_FirstRegistrationFails_ClosesKeyAsync()
    {
        const int ErrorAccessDenied = 5;
        using var registry = new SingleReportRegistry { Result = ErrorAccessDenied };
        var observer = new CoreInteropCoverageTests.RecordingObserver<NativeVoid>();
        _ = Observe().Subscribe(observer);

        await Assert.That(((Win32Exception?)observer.Error)?.NativeErrorCode).IsEqualTo(ErrorAccessDenied);
        await Assert.That(registry.Key?.IsClosed).IsTrue();
    }

    /// <summary>Verifies a change that arrives together with the end of the subscription is not reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Report_AfterDispose_DoesNothingAsync()
    {
        using var registry = new SingleReportRegistry();
        var observer = new CoreInteropCoverageTests.RecordingObserver<NativeVoid>();
        var watch = new RegistryKeyWatch(new(IntPtr.Zero, ownsHandle: false), RegistryNotifyFilter.ChangeName, observer);
        watch.Start();
        watch.Dispose();
        watch.Report();
        watch.Dispose();

        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Error).IsNull();
        await Assert.That(registry.Registrations).IsEqualTo(1);
    }

    /// <summary>Verifies a scheduler that starts the registration while the subscription ends never registers the closed key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_AfterDispose_NeverRegistersAsync()
    {
        using var registry = new SingleReportRegistry();
        var observer = new CoreInteropCoverageTests.RecordingObserver<NativeVoid>();
        var watch = new RegistryKeyWatch(new(IntPtr.Zero, ownsHandle: false), RegistryNotifyFilter.ChangeName, observer);
        watch.Dispose();
        watch.Start();

        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Error).IsNull();
        await Assert.That(registry.Registrations).IsEqualTo(0);
    }

    /// <summary>Observes a key of the fake registry.</summary>
    /// <returns>The notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<NativeVoid> Observe() => RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, @"Software\Fake", RegistryNotifyFilter.ChangeName);

    /// <summary>Creates a completion that never continues inside the notification.</summary>
    /// <returns>The completion.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static TaskCompletionSource<bool> CreateCompletion() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
