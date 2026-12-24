// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Bounds waits for work on other threads on every target framework.</summary>
internal static class TaskTimeout
{
    /// <summary>Waits for a result.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="task">The operation.</param>
    /// <param name="timeout">The longest wait.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="TimeoutException">The operation did not finish in time.</exception>
    internal static async Task<T> WithinAsync<T>(Task<T> task, TimeSpan timeout)
    {
        await WithinAsync((Task)task, timeout).ConfigureAwait(false);
        return await task.ConfigureAwait(false);
    }

    /// <summary>Waits for an operation.</summary>
    /// <param name="task">The operation.</param>
    /// <param name="timeout">The longest wait.</param>
    /// <returns>The wait, which fails when the operation fails.</returns>
    /// <exception cref="TimeoutException">The operation did not finish in time.</exception>
    internal static async Task WithinAsync(Task task, TimeSpan timeout)
    {
        using var stop = new CancellationTokenSource();
        var expired = Task.Delay(timeout, stop.Token);
        if (await Task.WhenAny(task, expired).ConfigureAwait(false) == expired)
        {
            throw new TimeoutException();
        }

#if NET8_0_OR_GREATER
        await stop.CancelAsync().ConfigureAwait(false);
#else
        stop.Cancel();
#endif
        await task.ConfigureAwait(false);
    }
}
