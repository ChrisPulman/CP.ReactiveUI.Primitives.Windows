// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using WindowChange = global::ReactiveUI.Primitives.RxVoid;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Turns change notifications into the current value: every observer gets it when it subscribes and after each change.</summary>
internal static class StateSignal
{
    /// <summary>Creates the state stream. Equal values in a row are delivered once.</summary>
    /// <typeparam name="TChange">The notification type.</typeparam>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="changes">The shared change notifications.</param>
    /// <param name="read">Reads the current value.</param>
    /// <param name="comparer">Compares two values.</param>
    /// <returns>A stream that starts with the current value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<T> Create<TChange, T>(IObservable<TChange> changes, Func<T> read, IEqualityComparer<T> comparer) =>
        ReactiveSignal.Create<T>(observer => new StateObservation<TChange, T>(read, comparer, observer).Connect(changes));

    /// <summary>
    /// Creates the state stream for a value that changes with messages of the shared message window, for example a setting of Windows.
    /// The first read runs on the subscribing thread. A message, and the end of the messages, causes a read on the thread of the window or on
    /// a thread pool thread. When the window does not exist yet, no message reports a change until it exists. So the value is then read once
    /// more, on a thread pool thread.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="messages">The messages of <see cref="SharedMessageWindow"/>.</param>
    /// <param name="isChange">Whether a message can mean a new value.</param>
    /// <param name="read">Reads the current value.</param>
    /// <param name="comparer">Compares two values.</param>
    /// <param name="readsOnThreadPool">
    /// Whether the messages and their end cause the read on a thread pool thread. Use it for a read that asks another process, because all
    /// streams of the window would wait for the answer.
    /// </param>
    /// <returns>A stream that starts with the current value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<T> CreateFromMessages<T>(
        IObservable<WindowMessage> messages,
        Func<WindowMessage, bool> isChange,
        Func<T> read,
        IEqualityComparer<T> comparer,
        bool readsOnThreadPool = false) => Create(ObserveWindowChanges(messages, isChange, readsOnThreadPool), read, comparer);

    /// <summary>Observes the messages that can mean a new value, and the creation of a window that does not exist yet.</summary>
    /// <param name="messages">The messages of <see cref="SharedMessageWindow"/>.</param>
    /// <param name="isChange">Whether a message can mean a new value.</param>
    /// <param name="usesThreadPool">Whether the messages and their end are reported on a thread pool thread.</param>
    /// <returns>The changes, which end with the messages.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<WindowChange> ObserveWindowChanges(IObservable<WindowMessage> messages, Func<WindowMessage, bool> isChange, bool usesThreadPool) =>
        ReactiveSignal.Create<WindowChange>(observer =>
        {
            var isSubscribed = false;
            DisposableBag subscriptions = new();
            Action reportChange = () => observer.OnNext(WindowChange.Default);
            Action<Action> run = usesThreadPool ? Queue : static report => report();
            subscriptions.Add(messages.Where(isChange).Subscribe(
                _ => run(reportChange),
                error => run(() => observer.OnError(error)),
                () => run(observer.OnCompleted)));
            subscriptions.Add(SharedMessageWindow.ObserveHandleChanges().Subscribe(windowHandle =>
            {
                // The first read runs after the subscription, so it already sees everything from before a window that exists by then.
                if (windowHandle != 0 && Volatile.Read(ref isSubscribed))
                {
                    // The window publishes its handle under a lock, which an observer must not hold.
                    Queue(reportChange);
                }
            }));
            Volatile.Write(ref isSubscribed, true);
            return subscriptions;
        });

    /// <summary>Runs a report on a thread pool thread. The observer accepts reports from several threads at once and in any order.</summary>
    /// <param name="report">The report.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Queue(Action report) => _ = ThreadPool.UnsafeQueueUserWorkItem(static state => ((Action)state!)(), report);

    /// <summary>Reads and delivers the value for one observer. Reads never overlap, and changes during a read cause one more read.</summary>
    /// <typeparam name="TChange">The notification type.</typeparam>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="read">Reads the current value.</param>
    /// <param name="comparer">Compares two values.</param>
    /// <param name="observer">The destination observer.</param>
    private sealed class StateObservation<TChange, T>(Func<T> read, IEqualityComparer<T> comparer, IObserver<T> observer) : IObserver<TChange>, IDisposable
    {
        /// <summary>Synchronizes the flags. It is never held while a value is read or delivered.</summary>
        private readonly Lock _gate = new();

        /// <summary>The subscription to the notifications.</summary>
        private IDisposable _subscription = EmptyDisposable.Instance;

        /// <summary>Reports the end of the notifications, or null while they run.</summary>
        private Action? _end;

        /// <summary>The last delivered value.</summary>
        private T _value = default!;

        /// <summary>Whether a value has been delivered.</summary>
        private bool _hasValue;

        /// <summary>Whether a thread reads and delivers the value.</summary>
        private bool _isReading;

        /// <summary>Whether a change arrived during the current read.</summary>
        private bool _isStale;

        /// <summary>Whether the observer gets no more calls.</summary>
        private bool _isDisposed;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(TChange value) => Refresh(null);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => Refresh(() => GuardedDelivery.Error(observer, error));

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => Refresh(() => GuardedDelivery.Completed(observer));

        /// <inheritdoc />
        public void Dispose()
        {
            lock (_gate)
            {
                _isDisposed = true;
            }

            _subscription.Dispose();
        }

        /// <summary>Subscribes to the notifications, so that no change is missed, and then delivers the current value.</summary>
        /// <param name="changes">The change notifications.</param>
        /// <returns>The subscription.</returns>
        internal StateObservation<TChange, T> Connect(IObservable<TChange> changes)
        {
            lock (_gate)
            {
                _isReading = true;
            }

            _subscription = changes.Subscribe(this);
            Drain();
            return this;
        }

        /// <summary>Records a change or the end, and delivers it unless another thread already does.</summary>
        /// <param name="end">Reports the end, or null for a change.</param>
        private void Refresh(Action? end)
        {
            lock (_gate)
            {
                _end ??= end;
                _isStale = _isReading;
                if (_isReading || _isDisposed)
                {
                    return;
                }

                _isReading = true;
            }

            Drain();
        }

        /// <summary>Delivers values until there is nothing new.</summary>
        private void Drain()
        {
            Action? end;
            do
            {
                Deliver();
            }
            while (IsStale(out end));

            if (end is null)
            {
                return;
            }

            Dispose();
            end();
        }

        /// <summary>Decides whether a change arrived since the last read. If not, the next change starts a new read.</summary>
        /// <param name="end">Receives the report of the end when the notifications ended.</param>
        /// <returns><see langword="true"/> when the value must be read again.</returns>
        private bool IsStale(out Action? end)
        {
            lock (_gate)
            {
                end = _isDisposed ? null : _end;
                var isStale = _isStale && !_isDisposed && end is null;
                _isStale = false;
                _isReading = isStale || end is not null;
                return isStale;
            }
        }

        /// <summary>Reads the value and delivers it when it differs from the last one.</summary>
        private void Deliver()
        {
            T value;
            try
            {
                value = read();
            }
            catch (Exception exception)
            {
                lock (_gate)
                {
                    _end ??= () => GuardedDelivery.Error(observer, exception);
                }

                return;
            }

            if (_hasValue && comparer.Equals(_value, value))
            {
                return;
            }

            _hasValue = true;
            _value = value;
            if (!Volatile.Read(ref _isDisposed) && !GuardedDelivery.TryNext(observer, value))
            {
                Dispose();
            }
        }
    }
}
