// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Opens native registrations whose events the test posts.</summary>
/// <typeparam name="T">The event type.</typeparam>
internal sealed class FakeNativeEvents<T>
{
    /// <summary>The longest time to wait for the delivery thread.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The method that posts an event.</summary>
    private Action<T> _post = static _ => { };

    /// <summary>The number of releases, which the delivery thread changes.</summary>
    private int _releases;

    /// <summary>Gets or sets the failure of the next registrations, or null.</summary>
    internal Exception? Failure { get; set; }

    /// <summary>Gets the number of registrations.</summary>
    internal int Registrations { get; private set; }

    /// <summary>Opens a registration.</summary>
    /// <param name="post">The method that posts an event.</param>
    /// <returns>The registration.</returns>
    /// <exception cref="Exception">The registration fails.</exception>
    internal INativeEventSource<T> Open(Action<T> post)
    {
        Registrations++;
        if (Failure is not null)
        {
            throw Failure;
        }

        _post = post;
        return new Registration(this);
    }

    /// <summary>Posts an event as a native callback does.</summary>
    /// <param name="value">The event.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Post(T value) => _post(value);

    /// <summary>Waits until the delivery thread released a registration.</summary>
    /// <param name="expected">The number of releases afterwards.</param>
    /// <returns>Whether the number is right in time.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool WaitForReleases(int expected) => SpinWait.SpinUntil(() => Volatile.Read(ref _releases) == expected, Timeout);

    /// <summary>One registration.</summary>
    /// <param name="owner">The events.</param>
    private sealed class Registration(FakeNativeEvents<T> owner) : INativeEventSource<T>
    {
        /// <inheritdoc />
        public void Prepare(T value)
        {
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _ = Interlocked.Increment(ref owner._releases);
    }
}
