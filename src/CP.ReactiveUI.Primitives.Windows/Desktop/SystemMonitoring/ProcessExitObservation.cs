// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Waits for the end of one process on the thread pool, and reports it once.</summary>
/// <param name="processId">The process identifier.</param>
/// <param name="process">The process, which this object closes. While it is open, Windows does not use the identifier for another process.</param>
/// <param name="observer">The observer.</param>
internal sealed class ProcessExitObservation(int processId, SafeWaitHandle process, IObserver<ProcessExit> observer) : IDisposable
{
    /// <summary>Protects the state. No observer runs while a thread holds it.</summary>
    private readonly Lock _gate = new();

    /// <summary>The object that waits for the process.</summary>
    private readonly ProcessWaitHandle _process = new(process);

    /// <summary>The wait.</summary>
    private RegisteredWaitHandle? _wait;

    /// <summary>A value indicating whether the observation ended.</summary>
    private volatile bool _isDisposed;

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            _ = _wait?.Unregister(null);
        }

        _process.Dispose();
    }

    /// <summary>Opens a process and waits for its end.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <param name="observer">The observer, which gets an error when the process cannot be opened.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable Start(int processId, IObserver<ProcessExit> observer)
    {
        SafeWaitHandle process;
        try
        {
            process = ProcessQueryHandle.OpenForWait(processId);
        }
        catch (NativeWin32Exception exception)
        {
            observer.OnError(exception);
            return EmptyDisposable.Instance;
        }

        ProcessExitObservation observation = new(processId, process, observer);
        observation.Start();
        return observation;
    }

    /// <summary>Reports the end of the process, unless the observer left.</summary>
    internal void Report()
    {
        uint exitCode;
        int error;
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            error = PInvoke.GetExitCodeProcess(process, out exitCode) ? 0 : Marshal.GetLastWin32Error();
        }

        if (error != 0)
        {
            GuardedDelivery.Error(observer, new NativeWin32Exception(error));
        }
        else if (GuardedDelivery.TryNext(observer, new(processId, unchecked((int)exitCode))) && !_isDisposed)
        {
            GuardedDelivery.Completed(observer);
        }

        Dispose();
    }

    /// <summary>Starts the wait. A process that ended already is reported at once.</summary>
    private void Start()
    {
        lock (_gate)
        {
            _wait = ThreadPool.RegisterWaitForSingleObject(
                _process,
                static (state, _) => ((ProcessExitObservation)state!).Report(),
                this,
                Timeout.Infinite,
                executeOnlyOnce: true);
        }
    }

    /// <summary>Waits for a process, which is signaled after its end.</summary>
    private sealed class ProcessWaitHandle : WaitHandle
    {
        /// <summary>Initializes a new instance of the <see cref="ProcessWaitHandle"/> class.</summary>
        /// <param name="process">The process.</param>
        internal ProcessWaitHandle(SafeWaitHandle process) => SafeWaitHandle = process;
    }
}
