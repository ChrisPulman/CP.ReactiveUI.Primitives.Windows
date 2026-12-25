// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Sends the changes of each list one by one, and stops at once when the observer leaves. An exception of the observer reaches the caller.</summary>
/// <param name="observer">The observer.</param>
internal sealed class ProcessLifetimeSubscription(IObserver<ProcessLifetimeChange> observer) : IObserver<IReadOnlyList<ProcessLifetimeChange>>, IDisposable
{
    /// <summary>The subscription to the lists.</summary>
    private readonly AssignmentSlot _lists = new();

    /// <summary>A value indicating whether the observer left.</summary>
    private volatile bool _isDisposed;

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _lists.Dispose();
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnCompleted() => observer.OnCompleted();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnError(Exception error) => observer.OnError(error);

    /// <inheritdoc />
    public void OnNext(IReadOnlyList<ProcessLifetimeChange> value)
    {
        foreach (var change in value)
        {
            if (_isDisposed)
            {
                return;
            }

            observer.OnNext(change);
        }
    }

    /// <summary>Subscribes to the lists.</summary>
    /// <param name="lists">The lists.</param>
    /// <returns>This subscription.</returns>
    internal IDisposable Start(IObservable<IReadOnlyList<ProcessLifetimeChange>> lists)
    {
        _lists.Create(lists.Subscribe(this));
        return this;
    }
}
