// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>
/// Reads a value on the thread pool after each signal, and delivers it when it differs from the last one. Signals that arrive
/// during a read cause one more read. The observer gets its calls one at a time, also the end that another thread reports.
/// Use <see cref="StateSignal"/> when the notification is a stream and the first value must arrive during the subscription.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="observer">The observer that receives the values. One that throws loses only this subscription.</param>
/// <param name="read">Reads the current value. An exception ends the stream with an error.</param>
/// <param name="comparer">Decides whether a value differs from the last one.</param>
internal sealed class SnapshotSubscription<T>(IObserver<T> observer, SnapshotReader<T> read, IEqualityComparer<T> comparer) : IDisposable
{
    /// <summary>The native registration, which is released once.</summary>
    private readonly AssignmentSlot _registration = new();

    /// <summary>The number of requests that the active reader has not handled, or zero when no reader is active.</summary>
    private int _requests;

    /// <summary>Whether the subscription has ended.</summary>
    private int _hasEnded;

    /// <summary>Reports the end to the observer, or null while the stream runs and after the report.</summary>
    private Action? _end;

    /// <summary>Whether a value was delivered.</summary>
    private bool _hasValue;

    /// <summary>The last delivered value.</summary>
    private T? _last;

    /// <summary>Releases the registration without a notification.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _ = TryEnd();

    /// <summary>Hands over the native registration. It is released at once when the subscription has already ended.</summary>
    /// <param name="registration">The registration to release at the end.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Attach(IDisposable registration) => _registration.Create(registration);

    /// <summary>Requests a read. This never blocks and never throws, so a native callback can call it.</summary>
    internal void Signal()
    {
        if (Volatile.Read(ref _hasEnded) != 0 || Interlocked.Increment(ref _requests) != 1)
        {
            return;
        }

        _ = ThreadPool.UnsafeQueueUserWorkItem(static state => ((SnapshotSubscription<T>)state!).Drain(), this);
    }

    /// <summary>Ends the stream with an error. A value that is being delivered comes first.</summary>
    /// <param name="error">The error.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Fail(Exception error) => End(() => GuardedDelivery.Error(observer, error));

    /// <summary>Completes the stream. A value that is being delivered comes first.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Complete() => End(() => GuardedDelivery.Completed(observer));

    /// <summary>Reads and delivers until no request is left. Only one thread runs this at a time.</summary>
    internal void Drain()
    {
        int handled;
        do
        {
            handled = Volatile.Read(ref _requests);
            Deliver();
        }
        while (Interlocked.CompareExchange(ref _requests, 0, handled) != handled);
    }

    /// <summary>Ends the subscription once, and reports it on this thread unless another thread is delivering.</summary>
    /// <param name="report">Reports the end to the observer.</param>
    private void End(Action report)
    {
        if (!TryEnd())
        {
            return;
        }

        Volatile.Write(ref _end, report);
        if (Interlocked.Increment(ref _requests) == 1)
        {
            Drain();
        }
    }

    /// <summary>Reads the value once and delivers it when it changed, or reports the end.</summary>
    private void Deliver()
    {
        if (Volatile.Read(ref _hasEnded) != 0)
        {
            Interlocked.Exchange(ref _end, null)?.Invoke();
            return;
        }

        T value;
        try
        {
            if (!read(out value))
            {
                Complete();
                return;
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
            return;
        }

        if (_hasValue && comparer.Equals(_last!, value))
        {
            return;
        }

        _hasValue = true;
        _last = value;
        if (Volatile.Read(ref _hasEnded) == 0 && !GuardedDelivery.TryNext(observer, value))
        {
            Dispose();
        }
    }

    /// <summary>Ends the subscription once and releases the registration.</summary>
    /// <returns>Whether this call ended it.</returns>
    private bool TryEnd()
    {
        if (Interlocked.Exchange(ref _hasEnded, 1) != 0)
        {
            return false;
        }

        _registration.Dispose();
        return true;
    }
}
