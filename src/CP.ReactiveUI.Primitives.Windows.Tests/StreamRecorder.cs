// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records a stream that publishes on other threads, and waits for its values and its end.</summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class StreamRecorder<T> : IObserver<T>
{
    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Synchronizes the values and the waits.</summary>
    private readonly Lock _gate = new();

    /// <summary>The received values.</summary>
    private readonly List<T> _values = [];

    /// <summary>The waits for a value.</summary>
    private readonly List<(Predicate<T> Condition, TaskCompletionSource<T> Found)> _waits = [];

    /// <summary>The end of the stream, with its error or null.</summary>
    private readonly TaskCompletionSource<Exception?> _end = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The error that ended the stream.</summary>
    private Exception? _error;

    /// <summary>Gets a copy of the received values.</summary>
    internal List<T> Values
    {
        get
        {
            lock (_gate)
            {
                return [.. _values];
            }
        }
    }

    /// <summary>Gets a value indicating whether the stream has ended.</summary>
    internal bool HasEnded => _end.Task.IsCompleted;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnCompleted() => End(null);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => End(error);

    /// <inheritdoc />
    public void OnNext(T value)
    {
        lock (_gate)
        {
            _values.Add(value);
            _waits.FindAll(wait => wait.Condition(value)).ForEach(wait => _ = wait.Found.TrySetResult(value));
        }
    }

    /// <summary>Waits for a value, which can have arrived already.</summary>
    /// <param name="condition">The condition for the value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="TimeoutException">The value did not arrive. The message lists the other values.</exception>
    internal async Task<T> WaitForAsync(Predicate<T> condition)
    {
        TaskCompletionSource<T> found = new(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            var index = _values.FindIndex(condition);
            if (index >= 0)
            {
                found.SetResult(_values[index]);
            }
            else if (HasEnded)
            {
                found.SetException(_error ?? new InvalidOperationException("The stream ended without the value."));
            }

            _waits.Add((condition, found));
        }

        try
        {
            return await TaskTimeout.WithinAsync(found.Task, Timeout).ConfigureAwait(false);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException($"The value did not arrive after: {string.Join("; ", Values)}", exception);
        }
    }

    /// <summary>Waits for the end of the stream.</summary>
    /// <returns>The error, or null after a completion.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<Exception?> WaitForEndAsync() => TaskTimeout.WithinAsync(_end.Task, Timeout);

    /// <summary>Records the end of the stream. A wait for a value that did not arrive fails.</summary>
    /// <param name="error">The error, or null after a completion.</param>
    private void End(Exception? error)
    {
        lock (_gate)
        {
            _error = error;
            _end.SetResult(error);
            _waits.ForEach(wait => _ = wait.Found.TrySetException(error ?? new InvalidOperationException("The stream ended before the value arrived.")));
        }
    }
}
