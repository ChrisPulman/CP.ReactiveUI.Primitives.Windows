// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records the values of a stream that publishes on other threads, so that a test can wait for each of them.</summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class QueueObserver<T> : IObserver<T>
{
    /// <summary>The longest wait for one value.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(Thirty);

    /// <summary>Synchronizes the values.</summary>
    private readonly Lock _gate = new();

    /// <summary>The values that the test has not read.</summary>
    private readonly Queue<T> _values = new();

    /// <summary>The error of the stream.</summary>
    private readonly TaskCompletionSource<Exception> _error = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Tells the waiting test about the next value.</summary>
    private TaskCompletionSource<bool> _next = CreateSignal();

    /// <summary>Gets the number of values that the test has not read.</summary>
    internal int Count
    {
        get
        {
            lock (_gate)
            {
                return _values.Count;
            }
        }
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => _ = _error.TrySetResult(error);

    /// <inheritdoc />
    public void OnNext(T value)
    {
        lock (_gate)
        {
            _values.Enqueue(value);
            _ = _next.TrySetResult(true);
        }
    }

    /// <summary>Waits for the next value.</summary>
    /// <returns>The value.</returns>
    /// <exception cref="TimeoutException">No value came in time.</exception>
    internal async Task<T> NextAsync()
    {
        while (true)
        {
            Task<bool> next;
            lock (_gate)
            {
                if (_values.Count != 0)
                {
                    return _values.Dequeue();
                }

                _next = CreateSignal();
                next = _next.Task;
            }

            _ = await TaskTimeout.WithinAsync(next, Timeout);
        }
    }

    /// <summary>Reads values until one passes a check.</summary>
    /// <param name="isExpected">The check.</param>
    /// <returns>The first value that passes.</returns>
    /// <exception cref="TimeoutException">No value came in time.</exception>
    internal async Task<T> NextAsync(Func<T, bool> isExpected)
    {
        while (true)
        {
            var value = await NextAsync();
            if (isExpected(value))
            {
                return value;
            }
        }
    }

    /// <summary>Waits for the error of the stream.</summary>
    /// <returns>The error.</returns>
    /// <exception cref="TimeoutException">The stream did not end in time.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<Exception> GetErrorAsync() => TaskTimeout.WithinAsync(_error.Task, Timeout);

    /// <summary>Creates the signal for the next value.</summary>
    /// <returns>The signal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static TaskCompletionSource<bool> CreateSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
