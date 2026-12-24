// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that disposing a waitable timer ends its waits with a clear error.</summary>
public sealed class WaitableTimerDisposalTests
{
    /// <summary>The native wait result for a timeout.</summary>
    private const uint WaitTimeout = 258U;

    /// <summary>The longest wait for the observed error, in seconds.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>A fixture handle value that is never closed.</summary>
    private static readonly IntPtr TimerHandle = new(0x1234);

    /// <summary>Verifies a wait reports the disposal instead of passing a missing handle to Windows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Wait_DisposedDuringWait_ThrowsObjectDisposedAsync()
    {
        using var handle = new SafeWaitHandle(TimerHandle, ownsHandle: false);
        var timer = new WaitableTimer(handle);
        var waits = 0;
        await Assert.That(timer.IsValid).IsTrue();
        using (WaitableTimer.OverrideWaitForSingleObjectForTesting((_, _) =>
               {
                   waits++;
                   timer.Dispose();
                   return WaitTimeout;
               }))
        {
            await Assert.That(() => timer.Wait(TimeSpan.FromSeconds(TimeoutSeconds))).Throws<ObjectDisposedException>();
        }

        await Assert.That(waits).IsEqualTo(1);
        await Assert.That(timer.IsValid).IsFalse();
        await Assert.That(handle.IsClosed).IsTrue();
    }

    /// <summary>Verifies a timer without a usable handle is not valid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsValid_WithoutUsableHandle_ReturnsFalseAsync()
    {
        using var invalidHandle = new SafeWaitHandle(IntPtr.Zero, ownsHandle: false);
        using var invalid = new WaitableTimer(invalidHandle);
        using var missing = new WaitableTimer(handle: null);

        await Assert.That(invalid.IsValid).IsFalse();
        await Assert.That(missing.IsValid).IsFalse();
    }

    /// <summary>Verifies an observed timer reports the disposal to its subscriber.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserveSignals_DisposedDuringWait_ReportsObjectDisposedAsync()
    {
        using var handle = new SafeWaitHandle(TimerHandle, ownsHandle: false);
        var timer = new WaitableTimer(handle);
        var reported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (WaitableTimer.OverrideWaitForSingleObjectForTesting((_, _) =>
               {
                   timer.Dispose();
                   return WaitTimeout;
               }))
        using (System.ObservableExtensions.Subscribe(timer.ObserveSignals(), static _ => { }, error => _ = reported.TrySetResult(error)))
        {
            var error = await TaskTimeout.WithinAsync(reported.Task, TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(error).IsTypeOf<ObjectDisposedException>();
        }
    }

    /// <summary>Verifies missing timer arguments fail before a native call.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SystemStateApi_MissingArguments_ThrowsAsync()
    {
        var dueTime = -1L;
        await Assert.That(static () => SystemStateApi.OpenWaitableTimer(0, inheritHandle: false, null!)).Throws<ArgumentException>();
        await Assert.That(static () => SystemStateApi.OpenWaitableTimer(0, inheritHandle: false, string.Empty)).Throws<ArgumentException>();
        await Assert.That(() => SystemStateApi.SetWaitableTimer(null!, ref dueTime, 0, IntPtr.Zero, IntPtr.Zero, resume: false)).Throws<ArgumentNullException>();
        await Assert.That(static () => SystemStateApi.CancelWaitableTimer(null!)).Throws<ArgumentNullException>();
    }
}
