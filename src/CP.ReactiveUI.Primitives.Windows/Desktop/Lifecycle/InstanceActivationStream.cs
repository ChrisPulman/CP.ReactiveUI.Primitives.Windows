// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>
/// Keeps later starts until somebody observes them, and delivers them one after another on a thread pool thread. A slow observer does
/// not block the pipe, so the next start gets its answer in time.
/// </summary>
internal sealed class InstanceActivationStream
{
    /// <summary>The number of starts to keep. The oldest one is dropped when there are more.</summary>
    internal const int MaximumWaiting = 100;

    /// <summary>Synchronizes the fields. It is never held while an observer runs.</summary>
    private readonly Lock _gate = new();

    /// <summary>The starts that nobody received yet.</summary>
    private readonly Queue<InstanceActivation> _waiting = new();

    /// <summary>Shares the starts between all observers.</summary>
    private readonly RestartableShare<InstanceActivation> _activations;

    /// <summary>Receives the starts, or null while nobody observes them.</summary>
    private IObserver<InstanceActivation>? _observer;

    /// <summary>Whether a thread delivers the starts.</summary>
    private bool _isDelivering;

    /// <summary>Initializes a new instance of the <see cref="InstanceActivationStream" /> class.</summary>
    internal InstanceActivationStream() => _activations = new(ReactiveSignal.Create<InstanceActivation>(Connect));

    /// <summary>Gets the starts.</summary>
    internal IObservable<InstanceActivation> Activations => _activations;

    /// <summary>Adds a start.</summary>
    /// <param name="activation">The start.</param>
    internal void Add(InstanceActivation activation)
    {
        lock (_gate)
        {
            if (_waiting.Count == MaximumWaiting)
            {
                _ = _waiting.Dequeue();
            }

            _waiting.Enqueue(activation);
        }

        Deliver();
    }

    /// <summary>Completes the observers. Later ones complete at once.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Close() => _activations.Close();

    /// <summary>Starts the delivery to the observers.</summary>
    /// <param name="observer">Receives the starts for all observers.</param>
    /// <returns>An object that stops the delivery to this observer.</returns>
    internal IDisposable Connect(IObserver<InstanceActivation> observer)
    {
        lock (_gate)
        {
            _observer = observer;
        }

        Deliver();
        return Scope.Create((Stream: this, Observer: observer), static connection => connection.Stream.Disconnect(connection.Observer));
    }

    /// <summary>Stops the delivery to an observer, unless a new one replaced it already.</summary>
    /// <param name="observer">The observer.</param>
    private void Disconnect(IObserver<InstanceActivation> observer)
    {
        lock (_gate)
        {
            _observer = ReferenceEquals(_observer, observer) ? null : _observer;
        }
    }

    /// <summary>Delivers the starts on the thread pool, unless a thread does so already.</summary>
    private void Deliver()
    {
        lock (_gate)
        {
            if (_isDelivering)
            {
                return;
            }

            _isDelivering = true;
        }

        _ = ThreadPool.UnsafeQueueUserWorkItem(static state => ((InstanceActivationStream)state!).Drain(), this);
    }

    /// <summary>Delivers the starts until there are no more or nobody observes them.</summary>
    private void Drain()
    {
        while (TryTake() is { } next)
        {
            next.Observer.OnNext(next.Activation);
        }
    }

    /// <summary>Takes the next start. When there is none, the next change starts a new delivery.</summary>
    /// <returns>The start and its receiver, or null.</returns>
    private (IObserver<InstanceActivation> Observer, InstanceActivation Activation)? TryTake()
    {
        lock (_gate)
        {
            if (_observer is not null && _waiting.Count != 0)
            {
                return (_observer, _waiting.Dequeue());
            }

            _isDelivering = false;
            return null;
        }
    }
}
