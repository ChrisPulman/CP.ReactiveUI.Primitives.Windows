// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Passes a stream on, and ends a power request before the observer gets the end of the stream.</summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="observer">The observer.</param>
/// <param name="request">The request, which this object owns. It accepts more than one disposal.</param>
internal sealed class PowerRequestObserver<T>(IObserver<T> observer, IDisposable request) : IObserver<T>, IDisposable
{
    /// <summary>The subscription to the source.</summary>
    private readonly AssignmentSlot _subscription = new();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnNext(T value) => observer.OnNext(value);

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        request.Dispose();
        observer.OnError(error);
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        request.Dispose();
        observer.OnCompleted();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _subscription.Dispose();
        request.Dispose();
    }

    /// <summary>Subscribes to the source.</summary>
    /// <param name="source">The source.</param>
    internal void Connect(IObservable<T> source)
    {
        try
        {
            _subscription.Create(source.Subscribe(this));
        }
        catch
        {
            request.Dispose();
            throw;
        }
    }
}
