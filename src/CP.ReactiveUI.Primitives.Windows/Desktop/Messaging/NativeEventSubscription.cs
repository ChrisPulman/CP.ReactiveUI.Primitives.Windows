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
/// Owns one native registration and the thread that delivers its events in order. A native callback only stores its event,
/// so it never blocks, and an observer can unsubscribe or call Windows without a deadlock.
/// </summary>
/// <typeparam name="T">The event type.</typeparam>
/// <param name="name">The name of the delivery thread.</param>
/// <param name="open">Registers with Windows. It receives the action that stores an event.</param>
/// <param name="observer">The destination observer.</param>
internal sealed class NativeEventSubscription<T>(string name, Func<Action<T>, INativeEventSource<T>> open, IObserver<T> observer) : IDisposable
{
    /// <summary>The events that wait for delivery. It is also the monitor that wakes the delivery thread.</summary>
    private readonly Queue<T> _events = new();

    /// <summary>Completes when the registration is released.</summary>
    private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Whether no more events may be delivered.</summary>
    private bool _isDisposed;

    /// <summary>Gets the delivery operation, which completes after the registration is released.</summary>
    internal Task Completion => _completion.Task;

    /// <summary>Stops event delivery. The delivery thread releases the registration, so this never waits for Windows.</summary>
    public void Dispose()
    {
        lock (_events)
        {
            _isDisposed = true;
            Monitor.Pulse(_events);
        }
    }

    /// <summary>
    /// Creates a stream that shares one registration between its observers. For each of them, Windows has accepted or rejected the
    /// registration when the subscription returns. So a value that is read afterwards is never older than an unreported change.
    /// </summary>
    /// <param name="name">The name of the delivery thread.</param>
    /// <param name="open">Registers with Windows.</param>
    /// <returns>The shared stream, which has no initial value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<T> Share(string name, Func<Action<T>, INativeEventSource<T>> open) =>
        new SharedRegistration(ReactiveSignal.Create<T>(observer =>
        {
            var subscription = new NativeEventSubscription<T>(name, open, observer);
            subscription.Start();
            return subscription;
        }));

    /// <summary>Starts delivery and waits until Windows accepts or rejects the registration.</summary>
    internal void Start()
    {
        using var registered = new ManualResetEventSlim();
        var thread = new Thread(static state =>
        {
            var (subscription, registration) = ((NativeEventSubscription<T>, ManualResetEventSlim))state!;
            subscription.Run(registration);
        }) { IsBackground = true, Name = name };
        thread.Start((this, registered));
        registered.Wait();
    }

    /// <summary>Delivers events in the multithreaded apartment and signals the end.</summary>
    /// <param name="registered">Set when the registration exists or has failed.</param>
    private void Run(ManualResetEventSlim registered)
    {
        Exception? failure;
        try
        {
            failure = ComApartment.Run(() => Deliver(registered));
        }
        catch (Exception exception)
        {
            // An exception that leaves this thread ends the process. The subscriber still waits when COM could not start.
            failure = exception;
            registered.Set();
        }

        if (failure is not null)
        {
            GuardedDelivery.Error(observer, failure);
        }

        _ = _completion.TrySetResult(true);
    }

    /// <summary>Registers, delivers events until disposal or a failure, and releases the registration.</summary>
    /// <param name="registered">Set when the registration exists or has failed.</param>
    /// <returns>The failure of the registration or the observer, or null after disposal.</returns>
    private Exception? Deliver(ManualResetEventSlim registered)
    {
        INativeEventSource<T> source;
        try
        {
            source = open(Post);
        }
        catch (Exception exception)
        {
            return exception;
        }
        finally
        {
            // The observer may need the subscribing thread, so it only runs after this.
            registered.Set();
        }

        using (source)
        {
            while (TryTake(out var value))
            {
                source.Prepare(value);
                observer.OnNext(value);
            }
        }

        return null;
    }

    /// <summary>Stores an event for the delivery thread. Native callbacks call this.</summary>
    /// <param name="value">The event.</param>
    private void Post(T value)
    {
        lock (_events)
        {
            _events.Enqueue(value);
            Monitor.Pulse(_events);
        }
    }

    /// <summary>Waits for the next event.</summary>
    /// <param name="value">Receives the event.</param>
    /// <returns><see langword="false"/> after disposal; otherwise, <see langword="true"/>.</returns>
    private bool TryTake(out T value)
    {
        lock (_events)
        {
            while (!_isDisposed && _events.Count == 0)
            {
                _ = Monitor.Wait(_events);
            }

            value = _isDisposed ? default! : _events.Dequeue();
            return !_isDisposed;
        }
    }

    /// <summary>Shares a registration. An observer that joins while another one still registers waits until Windows has answered.</summary>
    /// <param name="registration">The stream that registers for each subscription.</param>
    private sealed class SharedRegistration(IObservable<T> registration) : IObservable<T>
    {
        /// <summary>The observers of the registration.</summary>
        private readonly RestartableShare<T> _share = new(registration);

        /// <summary>Lets one observer subscribe at a time. No observer runs on this thread while it is held, and the end of a subscription does not need it.</summary>
        private readonly Lock _gate = new();

        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<T> observer)
        {
            lock (_gate)
            {
                return _share.Subscribe(observer);
            }
        }
    }
}
