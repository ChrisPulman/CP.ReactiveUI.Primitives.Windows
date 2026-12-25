// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records the values and the error of a stream that delivers on another thread.</summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class WaitingObserver<T> : IObserver<T>
{
    /// <summary>The longest time to wait for a value.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The received values, which also guard themselves.</summary>
    private readonly List<T> _values = [];

    /// <summary>The received error.</summary>
    private Exception? _error;

    /// <summary>Gets the received error, or null.</summary>
    internal Exception? Error => Volatile.Read(ref _error);

    /// <summary>Gets a copy of the received values.</summary>
    internal T[] Values
    {
        get
        {
            lock (_values)
            {
                return [.. _values];
            }
        }
    }

    /// <inheritdoc />
    public void OnNext(T value)
    {
        lock (_values)
        {
            _values.Add(value);
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => Volatile.Write(ref _error, error);

    /// <inheritdoc />
    public void OnCompleted()
    {
    }

    /// <summary>Waits for values.</summary>
    /// <param name="count">The number of values.</param>
    /// <returns>The values that arrived in time.</returns>
    internal T[] WaitForValues(int count)
    {
        _ = SpinWait.SpinUntil(() => Values.Length >= count, Timeout);
        return Values;
    }

    /// <summary>Waits for the end of the stream.</summary>
    /// <returns>The error, or null when none arrived in time.</returns>
    internal Exception? WaitForError()
    {
        _ = SpinWait.SpinUntil(() => Error is not null, Timeout);
        return Error;
    }
}
