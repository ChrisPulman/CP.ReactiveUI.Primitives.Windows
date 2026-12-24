// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif
/// <summary>Keeps a shared stream running without using its values. An error of the stream is logged.</summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class KeepAliveSubscription<T> : IObserver<T>, IDisposable
{
    /// <summary>The subscription to the shared stream.</summary>
    private readonly IDisposable _subscription;

    /// <summary>A value indicating whether the stream no longer runs for this subscription.</summary>
    private volatile bool _hasEnded;

    /// <summary>Initializes a new instance of the <see cref="KeepAliveSubscription{T}"/> class.</summary>
    /// <param name="source">The shared stream.</param>
    internal KeepAliveSubscription(IObservable<T> source) => _subscription = source.Subscribe(this);

    /// <summary>Gets a value indicating whether the stream has ended or this subscription has been disposed.</summary>
    internal bool HasEnded => _hasEnded;

    /// <inheritdoc />
    public void OnCompleted() => _hasEnded = true;

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        _hasEnded = true;
        GuardedDelivery.Report(error);
    }

    /// <inheritdoc />
    public void OnNext(T value)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _hasEnded = true;
        _subscription.Dispose();
    }
}
