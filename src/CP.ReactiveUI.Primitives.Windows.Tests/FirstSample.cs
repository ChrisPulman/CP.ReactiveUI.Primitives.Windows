// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Reads one sample from a polling stream.</summary>
internal static class FirstSample
{
    /// <summary>The longest wait for a sample, in seconds.</summary>
    private const int TimeoutSeconds = 60;

    /// <summary>Subscribes, waits for the first sample, and unsubscribes.</summary>
    /// <typeparam name="T">The sample type.</typeparam>
    /// <param name="source">The stream.</param>
    /// <returns>The first sample, or the failure that came before one.</returns>
    internal static async Task<T> ReadAsync<T>(IObservable<T> source)
    {
        var observer = new Observer<T>();
        using var subscription = source.Subscribe(observer);
        return await TaskTimeout.WithinAsync(observer.First, TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Publishes the first notification.</summary>
    /// <typeparam name="T">The sample type.</typeparam>
    private sealed class Observer<T> : IObserver<T>
    {
        /// <summary>The first notification.</summary>
        private readonly TaskCompletionSource<T> _first = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the first sample, or the failure that came before one.</summary>
        internal Task<T> First => _first.Task;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => _first.TrySetCanceled();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => _first.TrySetException(error);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(T value) => _first.TrySetResult(value);
    }
}
