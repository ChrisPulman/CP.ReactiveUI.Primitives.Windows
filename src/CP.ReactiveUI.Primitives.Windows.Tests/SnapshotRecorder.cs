// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records a stream that delivers on other threads, and lets a test wait for what it expects.</summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class SnapshotRecorder<T> : IObserver<T>
{
    /// <summary>The longest time to wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Synchronizes the record.</summary>
    private readonly Lock _gate = new();

    /// <summary>The received values.</summary>
    private readonly List<T> _values = [];

    /// <summary>What the test waits for, or null.</summary>
    private Func<SnapshotRecorder<T>, bool>? _condition;

    /// <summary>Ends the wait of the test.</summary>
    private TaskCompletionSource<bool> _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the received values.</summary>
    internal T[] Values
    {
        get
        {
            lock (_gate)
            {
                return [.. _values];
            }
        }
    }

    /// <summary>Gets the received error, or null.</summary>
    internal Exception? Error { get; private set; }

    /// <summary>Gets a value indicating whether the stream completed.</summary>
    internal bool IsCompleted { get; private set; }

    /// <summary>Gets a value indicating whether the last call came from the thread pool.</summary>
    internal bool IsThreadPoolThread { get; private set; }

    /// <summary>Gets or sets what the observer does with each value after it was recorded.</summary>
    internal Action<T>? OnValue { get; set; }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnCompleted() => Record(() => IsCompleted = true);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => Record(() => Error = error);

    /// <inheritdoc />
    public void OnNext(T value)
    {
        Record(() => _values.Add(value));
        OnValue?.Invoke(value);
    }

    /// <summary>Waits for a number of values.</summary>
    /// <param name="count">The number of values.</param>
    /// <returns>The received values.</returns>
    internal async Task<T[]> WaitForValuesAsync(int count)
    {
        await WaitForAsync(recorder => recorder._values.Count >= count);
        return Values;
    }

    /// <summary>Waits for the end of the stream.</summary>
    /// <returns>The wait.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task WaitForEndAsync() => WaitForAsync(static recorder => recorder.IsCompleted || recorder.Error is not null);

    /// <summary>Waits until the record fulfils a condition.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The wait, which fails with a time-out.</returns>
    internal async Task WaitForAsync(Func<SnapshotRecorder<T>, bool> condition)
    {
        Task reached;
        lock (_gate)
        {
            _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            reached = _reached.Task;
            _condition = condition;
            if (condition(this))
            {
                _ = _reached.TrySetResult(true);
            }
        }

        await TaskTimeout.WithinAsync(reached, Timeout);
    }

    /// <summary>Records one call.</summary>
    /// <param name="change">Changes the record.</param>
    private void Record(Action change)
    {
        lock (_gate)
        {
            IsThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread;
            change();
            if (_condition?.Invoke(this) == true)
            {
                _ = _reached.TrySetResult(true);
            }
        }
    }
}
