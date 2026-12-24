// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Gives a test the subscribed observer itself, so notifications can also be sent after the stream ended.</summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="attachmentFailure">The failure of every subscription, or null when subscriptions succeed.</param>
internal sealed class UncheckedObservable<T>(Exception attachmentFailure = null) : IObservable<T>
{
    /// <summary>Gets the observer of the last subscription.</summary>
    internal IObserver<T> Observer { get; private set; }

    /// <summary>Gets the number of disposed subscriptions.</summary>
    internal int Detachments { get; private set; }

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<T> observer)
    {
        Observer = observer;
        return attachmentFailure is null ? new ActionDisposable(() => Detachments++) : throw attachmentFailure;
    }
}
