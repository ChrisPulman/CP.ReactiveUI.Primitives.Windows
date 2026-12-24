// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>
/// Shares the values that its owner publishes. New observers are possible after an error, until the owner closes the stream.
/// An observer that throws loses only its own subscription.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class NotificationIconStream<T> : IObservable<T>
{
    /// <summary>Shares the connection between the observers.</summary>
    private readonly RestartableShare<T> _share;

    /// <summary>The connection that receives the values, or null when nobody observes the stream.</summary>
    private IObserver<T>? _connection;

    /// <summary>Initializes a new instance of the <see cref="NotificationIconStream{T}"/> class.</summary>
    internal NotificationIconStream() => _share = new(ReactiveSignal.Create<T>(Connect));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IDisposable Subscribe(IObserver<T> observer) => _share.Subscribe(observer);

    /// <summary>Sends a value to the current observers.</summary>
    /// <param name="value">The value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Publish(T value) => Volatile.Read(ref _connection)?.OnNext(value);

    /// <summary>Ends the subscriptions of the current observers with an error.</summary>
    /// <param name="error">The error.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Fail(Exception error) => Volatile.Read(ref _connection)?.OnError(error);

    /// <summary>Completes the subscriptions of all current and later observers.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Close() => _share.Close();

    /// <summary>Remembers the connection of the shared stream until it ends.</summary>
    /// <param name="connection">The connection.</param>
    /// <returns>The end of the connection.</returns>
    private IDisposable Connect(IObserver<T> connection)
    {
        Volatile.Write(ref _connection, connection);
        return Scope.Create((Stream: this, connection), static ended => _ = Interlocked.CompareExchange(ref ended.Stream._connection, null, ended.connection));
    }
}
