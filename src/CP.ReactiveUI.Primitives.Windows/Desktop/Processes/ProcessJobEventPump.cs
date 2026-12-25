// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// Reads the messages of a completion port on its own background thread, until the owner stops it or the port fails. The port is closed
/// when both the thread and the owner are finished, so that neither of them uses a closed handle.
/// </summary>
internal sealed class ProcessJobEventPump
{
    /// <summary>The key of the messages of the job.</summary>
    internal const ulong JobKey = 1;

    /// <summary>The key of the message that stops the thread.</summary>
    private const ulong StopKey = 0;

    /// <summary>The native functions.</summary>
    private readonly IProcessJobApi _api;

    /// <summary>The completion port.</summary>
    private readonly SafeHandle _port;

    /// <summary>The observer of the events.</summary>
    private readonly IObserver<ProcessJobEvent> _observer;

    /// <summary>The number of users of the port: the thread and the owner.</summary>
    private int _users = 2;

    /// <summary>Initializes a new instance of the <see cref="ProcessJobEventPump"/> class.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="port">The completion port, which this object closes.</param>
    /// <param name="observer">The observer of the events.</param>
    internal ProcessJobEventPump(IProcessJobApi api, SafeHandle port, IObserver<ProcessJobEvent> observer)
    {
        _api = api;
        _port = port;
        _observer = observer;
    }

    /// <summary>Starts the thread.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Start() => new Thread(Run) { IsBackground = true, Name = "Process job events" }.Start();

    /// <summary>Stops the thread without waiting for it, because an observer on this thread can call this method. The owner calls it once.</summary>
    internal void Stop()
    {
        _ = _api.Post(_port, StopKey);
        Release();
    }

    /// <summary>Checks whether a message is an event. The other messages belong to limits that a <see cref="ProcessJob"/> never sets.</summary>
    /// <param name="kind">The number of the message.</param>
    /// <returns><see langword="true"/> for an event.</returns>
    private static bool IsEvent(ProcessJobEventKind kind) => kind
        is ProcessJobEventKind.ActiveProcessLimitReached
        or ProcessJobEventKind.AllProcessesExited
        or (>= ProcessJobEventKind.ProcessStarted and <= ProcessJobEventKind.JobMemoryLimitReached);

    /// <summary>Forwards messages until the stop message or a failure arrives.</summary>
    private void Run()
    {
        var error = _api.Wait(_port, out var message);
        while (error == 0 && message.Key == JobKey)
        {
            var kind = (ProcessJobEventKind)message.Number;
            if (IsEvent(kind))
            {
                _observer.OnNext(new(kind, message.ProcessId == 0 ? null : message.ProcessId));
            }

            error = _api.Wait(_port, out message);
        }

        if (error != 0)
        {
            _observer.OnError(new Win32Exception(error));
        }

        Release();
    }

    /// <summary>Closes the port after the last use.</summary>
    private void Release()
    {
        if (Interlocked.Decrement(ref _users) == 0)
        {
            _port.Dispose();
        }
    }
}
