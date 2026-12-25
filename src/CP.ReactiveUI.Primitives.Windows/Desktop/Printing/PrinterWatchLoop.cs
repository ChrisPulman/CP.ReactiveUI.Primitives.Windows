// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Waits for printer changes on its own thread, because the spooler functions can block.</summary>
/// <param name="open">Registers with the spooler. It runs on the thread of the loop.</param>
/// <param name="changed">Called once after the registration, and after each change. So no change is lost between a first read and the registration.</param>
/// <param name="failed">Called when the registration or the wait fails.</param>
internal sealed class PrinterWatchLoop(Func<IPrinterNotification> open, Action changed, Action<Exception> failed) : IDisposable
{
    /// <summary>The stop signal.</summary>
    private readonly ManualResetEvent _stop = new(false);

    /// <summary>The users of the stop signal: the thread and the owner of this object. The last one releases it.</summary>
    private int _users = 2;

    /// <summary>Asks the thread to stop. This never waits for the spooler. The owner calls it once.</summary>
    public void Dispose()
    {
        _ = _stop.Set();
        Release();
    }

    /// <summary>Starts the thread.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Start() => new Thread(static state => ((PrinterWatchLoop)state!).Run()) { IsBackground = true, Name = "Printer events" }.Start(this);

    /// <summary>Waits for changes until the owner disposes this object or the spooler reports an error.</summary>
    internal void Run()
    {
        try
        {
            using var notification = open();
            WaitHandle[] handles = [_stop, notification.Changed];
            changed();
            while (WaitHandle.WaitAny(handles) != 0)
            {
                notification.Reset();
                changed();
            }
        }
        catch (Exception exception)
        {
            // An exception that leaves this thread ends the process.
            failed(exception);
        }
        finally
        {
            Release();
        }
    }

    /// <summary>Releases the stop signal after its last user.</summary>
    private void Release()
    {
        if (Interlocked.Decrement(ref _users) == 0)
        {
            _stop.Dispose();
        }
    }
}
