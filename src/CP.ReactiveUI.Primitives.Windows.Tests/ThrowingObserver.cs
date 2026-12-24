// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>An observer that throws for every value.</summary>
/// <typeparam name="T">The observed value type.</typeparam>
/// <param name="failure">The exception to throw.</param>
internal sealed class ThrowingObserver<T>(Exception failure) : IObserver<T>
{
    /// <summary>Gets the number of received values.</summary>
    internal int ValueCount { get; private set; }

    /// <summary>Gets the received errors.</summary>
    internal List<Exception> Errors { get; } = [];

    /// <inheritdoc />
    public void OnCompleted()
    {
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => Errors.Add(error);

    /// <inheritdoc />
    /// <exception cref="Exception">The method is called.</exception>
    public void OnNext(T value)
    {
        ValueCount++;
        throw failure;
    }
}
