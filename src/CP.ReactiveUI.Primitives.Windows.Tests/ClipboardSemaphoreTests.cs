// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that the clipboard lock is released, cancelled and validated correctly.</summary>
public sealed class ClipboardSemaphoreTests
{
    /// <summary>A retry count that would keep the lock waiting far longer than the test may take.</summary>
    private const int ManyRetries = 5;

    /// <summary>The window that opens the clipboard.</summary>
    private static readonly IntPtr WindowHandle = new(FortyTwo);

    /// <summary>A retry interval that would keep the lock waiting far longer than the test may take.</summary>
    private static readonly TimeSpan LongInterval = TimeSpan.FromMinutes(1);

    /// <summary>A time that is long enough for a free lock, and short for a lock that is held.</summary>
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(1);

    /// <summary>Verifies that disposing an access token more than once releases the lock once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RepeatedDisposalReleasesTheLockOnceAsync()
    {
        var closed = 0;
        using var operations = ClipboardSemaphore.OverrideOperationsForTesting(
            static _ => true,
            () =>
            {
                closed++;
                return true;
            },
            static (_, _) => WindowHandle);
        using var semaphore = new ClipboardSemaphore();

        var token = Acquire(semaphore);
        token.Dispose();
        token.Dispose();
        await Assert.That(closed).IsEqualTo(1);

        using var second = Acquire(semaphore);
        using var third = Acquire(semaphore);
        await Assert.That(second.CanAccess).IsTrue();
        await Assert.That(third.IsLockTimeout).IsTrue();
    }

    /// <summary>Verifies that a failure while opening the clipboard does not keep the lock.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailureWhileOpeningReleasesTheLockAsync()
    {
        var attempts = 0;
        using var operations = ClipboardSemaphore.OverrideOperationsForTesting(
            _ =>
            {
                attempts++;
                return attempts == 1 ? throw new InvalidOperationException() : true;
            },
            static () => true,
            static (_, _) => WindowHandle);
        using var semaphore = new ClipboardSemaphore();

        await Assert.That(() => Acquire(semaphore)).Throws<InvalidOperationException>();
        using var token = Acquire(semaphore);
        await Assert.That(token.CanAccess).IsTrue();
    }

    /// <summary>Verifies that negative retry settings are rejected before the lock is taken.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NegativeRetrySettingsAreRejectedAsync()
    {
        using var operations = ClipboardSemaphore.OverrideOperationsForTesting(static _ => true, static () => true, static (_, _) => WindowHandle);
        using var semaphore = new ClipboardSemaphore();

        await Assert.That(() => CoverageFinalClipboardSyncOperations.Acquire(semaphore, WindowHandle, -1, TimeSpan.Zero, ShortTimeout))
            .Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => CoverageFinalClipboardSyncOperations.Acquire(semaphore, WindowHandle, 0, TimeSpan.FromTicks(-1), ShortTimeout))
            .Throws<ArgumentOutOfRangeException>();
        using var token = CoverageFinalClipboardSyncOperations.Acquire(semaphore, WindowHandle, int.MaxValue, TimeSpan.Zero, ShortTimeout);
        await Assert.That(token.CanAccess).IsTrue();
    }

    /// <summary>Verifies that cancellation ends the wait between two attempts to open the clipboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancellationEndsTheWaitForTheClipboardAsync()
    {
        var attempts = 0;
        using var cancellation = new CancellationTokenSource();
        using var operations = ClipboardSemaphore.OverrideOperationsForTesting(
            _ =>
            {
                attempts++;
                cancellation.Cancel();
                return attempts > 1;
            },
            static () => true,
            static (_, _) => WindowHandle);
        using var semaphore = new ClipboardSemaphore();

        var isCanceled = IsCanceled(semaphore.LockAsync(WindowHandle, ManyRetries, LongInterval, ShortTimeout, cancellation.Token));

        await Assert.That(isCanceled).IsTrue();
        await Assert.That(attempts).IsEqualTo(1);
        using var token = Acquire(semaphore);
        await Assert.That(token.CanAccess).IsTrue();
    }

    /// <summary>Verifies that cancellation ends the wait for the shared message window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancellationEndsTheWaitForTheMessageWindowAsync()
    {
        var lookups = 0;
        using var cancellation = new CancellationTokenSource();
        using var operations = ClipboardSemaphore.UseDefaultOperationsForTesting();
        using var window = ClipboardSemaphore.OverrideSharedMessageWindowOperationsForTesting(
            static () => null,
            () =>
            {
                lookups++;
                cancellation.Cancel();
                return IntPtr.Zero;
            });
        using var semaphore = new ClipboardSemaphore();

        var isCanceled = IsCanceled(semaphore.LockAsync(IntPtr.Zero, ManyRetries, LongInterval, ShortTimeout, cancellation.Token));

        await Assert.That(isCanceled).IsTrue();
        await Assert.That(lookups).IsEqualTo(1);
    }

    /// <summary>Verifies that only the cancellation requested by the caller cancels the task.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForeignCancellationIsNotSwallowedAsync()
    {
        using var operations = ClipboardSemaphore.OverrideOperationsForTesting(
            static _ => throw new OperationCanceledException(),
            static () => true,
            static (_, _) => WindowHandle);
        using var semaphore = new ClipboardSemaphore();

        await Assert.That(() => IsCanceled(semaphore.LockAsync(WindowHandle))).Throws<OperationCanceledException>();
    }

    /// <summary>Determines whether a request for the clipboard ended with a cancellation.</summary>
    /// <param name="access">The request.</param>
    /// <returns><see langword="true" /> when the request was cancelled.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsCanceled(ValueTask<IClipboardAccessToken> access) => access.IsCanceled;

    /// <summary>Takes the lock without retries.</summary>
    /// <param name="semaphore">The lock.</param>
    /// <returns>The access token.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IClipboardAccessToken Acquire(ClipboardSemaphore semaphore) =>
        CoverageFinalClipboardSyncOperations.Acquire(semaphore, WindowHandle, 0, TimeSpan.Zero, ShortTimeout);
}
