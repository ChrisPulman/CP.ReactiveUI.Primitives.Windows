// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Exercises synchronous clipboard acquisition independently of asynchronous assertions.</summary>
internal static class CoverageFinalClipboardSyncOperations
{
    /// <summary>Acquires through the parameterless synchronous overload.</summary>
    /// <param name="semaphore">The semaphore to exercise.</param>
    /// <returns>The acquired token.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IClipboardAccessToken Acquire(ClipboardSemaphore semaphore) => semaphore.Lock();

    /// <summary>Acquires through the owner-only synchronous overload.</summary>
    /// <param name="semaphore">The semaphore to exercise.</param>
    /// <param name="owner">The owner window.</param>
    /// <returns>The acquired token.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IClipboardAccessToken Acquire(ClipboardSemaphore semaphore, IntPtr owner) => semaphore.Lock(owner);

    /// <summary>Acquires through the retry-count synchronous overload.</summary>
    /// <param name="semaphore">The semaphore to exercise.</param>
    /// <param name="owner">The owner window.</param>
    /// <param name="retries">The retry count.</param>
    /// <returns>The acquired token.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IClipboardAccessToken Acquire(ClipboardSemaphore semaphore, IntPtr owner, int retries) => semaphore.Lock(owner, retries);

    /// <summary>Acquires through the retry-interval synchronous overload.</summary>
    /// <param name="semaphore">The semaphore to exercise.</param>
    /// <param name="owner">The owner window.</param>
    /// <param name="retries">The retry count.</param>
    /// <param name="interval">The retry interval.</param>
    /// <returns>The acquired token.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IClipboardAccessToken Acquire(ClipboardSemaphore semaphore, IntPtr owner, int retries, TimeSpan interval) => semaphore.Lock(owner, retries, interval);

    /// <summary>Acquires through the full synchronous overload.</summary>
    /// <param name="semaphore">The semaphore to exercise.</param>
    /// <param name="owner">The owner window.</param>
    /// <param name="retries">The retry count.</param>
    /// <param name="interval">The retry interval.</param>
    /// <param name="timeout">The lock timeout.</param>
    /// <returns>The acquired token.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IClipboardAccessToken Acquire(ClipboardSemaphore semaphore, IntPtr owner, int retries, TimeSpan interval, TimeSpan timeout) => semaphore.Lock(owner, retries, interval, timeout);
}
