// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.Internals;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.Internals;
#endif
/// <summary>Shares one source subscription between all observers and connects again after the source terminated.</summary>
/// <typeparam name="T">The published value type.</typeparam>
/// <param name="connect">Subscribes an observer to the source.</param>
internal sealed class SharedClipboardStream<T>(Func<IObserver<T>, IDisposable> connect) : IObservable<T>
{
    /// <summary>The connection that serves new subscribers, or <see langword="null" /> when the next subscriber creates one.</summary>
    private Connection _current;

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<T> observer)
    {
        var current = Volatile.Read(ref _current);
        if (current is null)
        {
            Connection created = new(this, connect);
            current = Interlocked.CompareExchange(ref _current, created, null) ?? created;
        }

        return current.Shared.Subscribe(observer);
    }

    /// <summary>Makes the next subscriber create a new connection.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Reset() => Volatile.Write(ref _current, null);

    /// <summary>Shares the source until it terminates.</summary>
    private sealed class Connection
    {
        /// <summary>Initializes a new instance of the <see cref="Connection" /> class.</summary>
        /// <param name="owner">The stream that hands out this connection.</param>
        /// <param name="connect">Subscribes an observer to the source.</param>
        internal Connection(SharedClipboardStream<T> owner, Func<IObserver<T>, IDisposable> connect) =>
            Shared = ReactiveSignal.Create<T>(observer => connect(new TerminationObserver(owner, this, observer))).Publish().RefCount();

        /// <summary>Gets the observable that shares the source subscription.</summary>
        internal IObservable<T> Shared { get; }
    }

    /// <summary>Forwards the source and retires its connection before a terminal notification.</summary>
    /// <param name="owner">The stream that hands out the connection.</param>
    /// <param name="connection">The connection that ends with the source.</param>
    /// <param name="observer">The observer that receives the notifications.</param>
    private sealed class TerminationObserver(SharedClipboardStream<T> owner, Connection connection, IObserver<T> observer) : IObserver<T>
    {
        /// <inheritdoc />
        public void OnCompleted()
        {
            Retire();
            observer.OnCompleted();
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
            Retire();
            observer.OnError(error);
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(T value) => observer.OnNext(value);

        /// <summary>Stops handing out the connection, unless another one already replaced it.</summary>
        private void Retire() => _ = Interlocked.CompareExchange(ref owner._current, null, connection);
    }
}
