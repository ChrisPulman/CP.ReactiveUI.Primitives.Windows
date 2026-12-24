// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies what the signals of a waitable timer do when an observer throws.</summary>
public sealed class WaitableTimerObserverTests
{
    /// <summary>The longest wait for a result, in seconds.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>A fixture handle value that is never closed.</summary>
    private static readonly IntPtr TimerHandle = new(0x1234);

    /// <summary>Verifies that the exception ends the signals, is logged, and reaches the error handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingObserver_GetsItsExceptionOnceAsync()
    {
        using var log = new RecordedLog();
        using var signaled = WaitableTimer.OverrideWaitForSingleObjectForTesting(static (_, _) => 0U);
        using var handle = new SafeWaitHandle(TimerHandle, ownsHandle: false);
        using var timer = new WaitableTimer(handle);
        var failure = new InvalidOperationException("observer");
        var reported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var signalCount = 0;
        using var subscription = timer.ObserveSignals().Subscribe(
            _ =>
            {
                signalCount++;
                throw failure;
            },
            error => _ = reported.TrySetResult(error));

        var error = await TaskTimeout.WithinAsync(reported.Task, TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(error).IsSameReferenceAs(failure);
        await Assert.That(signalCount).IsEqualTo(One);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies that the exception of an observer without an error handler is logged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingObserver_WithoutErrorHandler_IsLoggedAsync()
    {
        var logged = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = new RecordingLoggerFactory(entry => _ = logged.TrySetResult(entry.Exception));
        using var signaled = WaitableTimer.OverrideWaitForSingleObjectForTesting(static (_, _) => 0U);
        using var handle = new SafeWaitHandle(TimerHandle, ownsHandle: false);
        using var timer = new WaitableTimer(handle);
        var failure = new InvalidOperationException("observer");
        try
        {
            WindowsLogging.LoggerFactory = factory;
            using var subscription = timer.ObserveSignals().Where(static _ => true).SubscribeOnNext(_ => throw failure);

            await Assert.That(await TaskTimeout.WithinAsync(logged.Task, TimeSpan.FromSeconds(TimeoutSeconds))).IsSameReferenceAs(failure);
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }
    }
}
