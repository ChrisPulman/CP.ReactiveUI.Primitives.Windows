// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Wmi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns one WMI event registration and the thread that delivers its events in order.</summary>
internal sealed class WmiEventSubscription : IDisposable
{
    /// <summary>The longest time a disposed subscription keeps its registration, in milliseconds.</summary>
    private const int PollMilliseconds = 250;

    /// <summary>Opens the provider namespace on the delivery thread.</summary>
    private readonly Func<IWmiConnection> _connect;

    /// <summary>The event query.</summary>
    private readonly string _wql;

    /// <summary>The destination observer.</summary>
    private readonly IObserver<WmiRow> _observer;

    /// <summary>Completes when the registration is released.</summary>
    private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Whether no more events may be delivered.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="WmiEventSubscription"/> class.</summary>
    /// <param name="connect">Opens the provider namespace.</param>
    /// <param name="wql">The event query.</param>
    /// <param name="observer">The destination observer.</param>
    internal WmiEventSubscription(Func<IWmiConnection> connect, string wql, IObserver<WmiRow> observer)
    {
        _connect = connect;
        _wql = wql;
        _observer = observer;
    }

    /// <summary>Gets the delivery operation, which completes after the registration is released.</summary>
    internal Task Completion => _completion.Task;

    /// <summary>Stops event delivery. The delivery thread releases the registration, so this never waits for a provider.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Volatile.Write(ref _disposed, true);

    /// <summary>Starts delivery and waits until WMI accepts or rejects the event query.</summary>
    internal void Start()
    {
        using var registered = new ManualResetEventSlim();
        var thread = new Thread(static state =>
        {
            var (subscription, registration) = ((WmiEventSubscription, ManualResetEventSlim))state!;
            subscription.Run(registration);
        }) { IsBackground = true, Name = "WMI events" };
        thread.Start((this, registered));
        registered.Wait();
    }

    /// <summary>
    /// Registers the query, delivers its events, releases it, and then reports any provider failure.
    /// An exception from the observer ends delivery and reaches the caller.
    /// </summary>
    /// <param name="registered">Set when the query is registered or has failed.</param>
    internal void Deliver(ManualResetEventSlim registered)
    {
        IWmiConnection? connection = null;
        IWmiReader? reader = null;
        Exception? failure = null;
        try
        {
            try
            {
                connection = _connect();
                reader = connection.ExecuteNotificationQuery(_wql);
            }
            catch (Exception exception) when (WmiError.IsProviderFailure(exception))
            {
                failure = exception;
            }
            finally
            {
                // The observer may need the subscribing thread, so it only runs after this.
                registered.Set();
            }

            if (reader is not null)
            {
                failure = Pump(reader);
            }
        }
        finally
        {
            reader?.Dispose();
            connection?.Dispose();
        }

        if (failure is not null && !Volatile.Read(ref _disposed))
        {
            _observer.OnError(failure);
        }
    }

    /// <summary>Waits briefly for an event.</summary>
    /// <param name="reader">The event reader.</param>
    /// <param name="failure">Receives the provider failure that ended the event stream, or null.</param>
    /// <returns>The event, or null when none arrived.</returns>
    private static WmiRow? Read(IWmiReader reader, out Exception? failure)
    {
        try
        {
            var read = reader.Read(TimeSpan.FromMilliseconds(PollMilliseconds));
            failure = read.Status == WmiReadStatus.Completed
                ? new WindowsManagementException("WMI stopped delivering events.", (int)WBEMSTATUS.WBEM_E_CALL_CANCELLED)
                : null;
            return read.Row;
        }
        catch (Exception exception) when (WmiError.IsProviderFailure(exception))
        {
            failure = exception;
            return null;
        }
    }

    /// <summary>Delivers events in the multithreaded apartment and signals the end.</summary>
    /// <param name="registered">Set when the query is registered or has failed.</param>
    private void Run(ManualResetEventSlim registered)
    {
        try
        {
            _ = ComApartment.Run(() =>
            {
                Deliver(registered);
                return true;
            });
        }
        finally
        {
            _ = _completion.TrySetResult(true);
        }
    }

    /// <summary>Delivers events until disposal or a provider failure.</summary>
    /// <param name="reader">The event reader.</param>
    /// <returns>The provider failure, or null after disposal.</returns>
    private Exception? Pump(IWmiReader reader)
    {
        Exception? failure = null;
        while (failure is null && !Volatile.Read(ref _disposed))
        {
            var row = Read(reader, out failure);
            if (row is not null && !Volatile.Read(ref _disposed))
            {
                _observer.OnNext(row);
            }
        }

        return failure;
    }
}
