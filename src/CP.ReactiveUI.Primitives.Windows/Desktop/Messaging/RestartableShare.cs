// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif
/// <summary>
/// Shares one subscription to a source between all observers. The first observer starts it, and it is released when the last
/// observer leaves or the source ends. The next observer then starts a new subscription.
/// An observer that throws is removed; the other observers are not affected. The exception is logged and passed to the error
/// handler of that observer.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="source">The source to share.</param>
internal sealed class RestartableShare<T>(IObservable<T> source) : IObservable<T>
{
    /// <summary>Synchronizes the connection and its subscriptions.</summary>
    private readonly Lock _gate = new();

    /// <summary>The current connection to the source, or <see langword="null"/> when there is none.</summary>
    private Connection _connection;

    /// <summary>A value indicating whether the stream has been closed.</summary>
    private bool _isClosed;

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<T> observer)
    {
        Throw.IfNull(observer);
        Subscription subscription = null;
        var isFirst = false;
        lock (_gate)
        {
            if (!_isClosed)
            {
                isFirst = _connection is null;
                _connection ??= new(this);
                subscription = _connection.Add(observer);
            }
        }

        if (subscription is null)
        {
            observer.OnCompleted();
            return EmptyDisposable.Instance;
        }

        if (isFirst)
        {
            subscription.Connect(source);
        }

        return subscription;
    }

    /// <summary>Completes all observers, releases the source and completes every later observer immediately.</summary>
    internal void Close()
    {
        Connection connection;
        lock (_gate)
        {
            _isClosed = true;
            connection = _connection;
        }

        connection?.OnCompleted();
    }

    /// <summary>Forwards one subscription of the source to the observers that share it.</summary>
    /// <param name="owner">The stream that owns this connection.</param>
    private sealed class Connection(RestartableShare<T> owner) : IObserver<T>
    {
        /// <summary>The current subscriptions. The array is replaced on every change.</summary>
        private Subscription[] _subscriptions = [];

        /// <summary>The subscription to the source, or <see langword="null"/> before it is connected and after it ended.</summary>
        private IDisposable _sourceSubscription;

        /// <summary>A value indicating whether this connection has ended.</summary>
        private bool _hasEnded;

        /// <inheritdoc />
        public void OnNext(T value)
        {
            foreach (var subscription in Volatile.Read(ref _subscriptions))
            {
                if (!GuardedDelivery.TryNext(subscription.Observer, value))
                {
                    Remove(subscription);
                }
            }
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
            var subscriptions = End(out var sourceSubscription);
            foreach (var subscription in subscriptions)
            {
                GuardedDelivery.Error(subscription.Observer, error);
            }

            sourceSubscription?.Dispose();
        }

        /// <inheritdoc />
        public void OnCompleted()
        {
            var subscriptions = End(out var sourceSubscription);
            foreach (var subscription in subscriptions)
            {
                GuardedDelivery.Completed(subscription.Observer);
            }

            sourceSubscription?.Dispose();
        }

        /// <summary>Adds an observer. The caller holds the gate of the owner.</summary>
        /// <param name="observer">The observer to add.</param>
        /// <returns>The subscription of the observer.</returns>
        internal Subscription Add(IObserver<T> observer)
        {
            Subscription subscription = new(this, observer);
            _subscriptions = [.. _subscriptions, subscription];
            return subscription;
        }

        /// <summary>Subscribes to the source. When that throws, the observers that joined meanwhile get the exception as an error.</summary>
        /// <param name="source">The source to subscribe to.</param>
        /// <param name="first">The subscription whose caller gets the exception.</param>
        internal void Connect(IObservable<T> source, Subscription first)
        {
            IDisposable sourceSubscription;
            try
            {
                sourceSubscription = source.Subscribe(this);
            }
            catch (Exception exception)
            {
                Remove(first);
                OnError(exception);
                throw;
            }

            lock (owner._gate)
            {
                if (!_hasEnded)
                {
                    _sourceSubscription = sourceSubscription;
                    return;
                }
            }

            sourceSubscription.Dispose();
        }

        /// <summary>Removes a subscription, and releases the source when it was the last one.</summary>
        /// <param name="subscription">The subscription to remove.</param>
        internal void Remove(Subscription subscription)
        {
            IDisposable sourceSubscription;
            lock (owner._gate)
            {
                _subscriptions = Array.FindAll(_subscriptions, candidate => !ReferenceEquals(candidate, subscription));
                if (_hasEnded || _subscriptions.Length != 0)
                {
                    return;
                }

                _ = End(out sourceSubscription);
            }

            sourceSubscription?.Dispose();
        }

        /// <summary>Ends this connection, so that the next observer starts a new one.</summary>
        /// <param name="sourceSubscription">The subscription to release, or <see langword="null"/> when there is none.</param>
        /// <returns>The subscriptions that were active.</returns>
        private Subscription[] End(out IDisposable sourceSubscription)
        {
            lock (owner._gate)
            {
                var subscriptions = _subscriptions;
                sourceSubscription = _sourceSubscription;
                _subscriptions = [];
                _sourceSubscription = null;
                if (!_hasEnded)
                {
                    _hasEnded = true;
                    owner._connection = null;
                }

                return subscriptions;
            }
        }
    }

    /// <summary>Connects one observer to a connection.</summary>
    /// <param name="connection">The connection that notifies the observer.</param>
    /// <param name="observer">The observer to notify.</param>
    private sealed class Subscription(Connection connection, IObserver<T> observer) : IDisposable
    {
        /// <summary>Gets the observer to notify.</summary>
        internal IObserver<T> Observer { get; } = observer;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => connection.Remove(this);

        /// <summary>Starts the connection for this observer, which is its first one.</summary>
        /// <param name="source">The source to subscribe to.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Connect(IObservable<T> source) => connection.Connect(source, this);
    }
}
