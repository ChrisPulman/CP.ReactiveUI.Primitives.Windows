// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Runtime.ExceptionServices;
using Windows.Win32;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>
/// Runs COM work in a chosen apartment. WMI, audio and network objects need the multithreaded apartment, so that a user
/// interface thread never pumps messages inside a call. Shell and taskbar objects need a single-threaded apartment.
/// </summary>
internal static class ComApartment
{
    /// <summary>Runs an operation in the multithreaded apartment and waits for its result.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation, which must release its COM objects before it returns.</param>
    /// <returns>The operation result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static T Run<T>(Func<T> operation) => Run(ApartmentState.MTA, operation);

    /// <summary>
    /// Runs an operation in an apartment and waits for its result. The operation runs on the current thread when this thread
    /// is in the apartment, so a dialog belongs to the user interface thread that asked for it. Otherwise it runs on a new thread.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="apartment">The apartment that the COM objects need.</param>
    /// <param name="operation">The operation, which must release its COM objects before it returns.</param>
    /// <returns>The operation result.</returns>
    internal static T Run<T>(ApartmentState apartment, Func<T> operation)
    {
        var isCurrentSingleThreaded = Thread.CurrentThread.GetApartmentState() == ApartmentState.STA;
        if (isCurrentSingleThreaded == (apartment == ApartmentState.STA))
        {
            return RunInitialized(apartment, operation);
        }

        var call = new WorkerCall<T>(apartment, operation);
        var worker = new Thread(call.Run) { IsBackground = true, Name = "COM" };
        worker.SetApartmentState(apartment);
        worker.Start();
        worker.Join();
        return call.GetResult();
    }

    /// <summary>Starts an operation on a new background thread in a single-threaded apartment and returns at once.</summary>
    /// <param name="operation">
    /// The operation. It must catch its errors and send them to its observer, because an exception that leaves it ends the process.
    /// </param>
    /// <param name="threadName">The name of the thread.</param>
    internal static void Start(Action operation, string threadName)
    {
        var worker = new Thread(operation.Invoke) { IsBackground = true, Name = threadName };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    /// <summary>Holds a COM initialization reference while an operation runs on the current thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="apartment">The apartment of the current thread.</param>
    /// <param name="operation">The operation.</param>
    /// <returns>The operation result.</returns>
    private static T RunInitialized<T>(ApartmentState apartment, Func<T> operation)
    {
        NativeError.ThrowIfFailed(PInvoke.CoInitializeEx(apartment == ApartmentState.STA ? COINIT.COINIT_APARTMENTTHREADED : COINIT.COINIT_MULTITHREADED));
        try
        {
            return operation();
        }
        finally
        {
            PInvoke.CoUninitialize();
        }
    }

    /// <summary>Carries an operation to a worker thread and its outcome back.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="apartment">The apartment of the worker thread.</param>
    /// <param name="operation">The operation.</param>
    private sealed class WorkerCall<T>(ApartmentState apartment, Func<T> operation)
    {
        /// <summary>The operation outcome, which is set once the worker thread ends.</summary>
        private Func<T>? _outcome;

        /// <summary>Runs the operation on the worker thread.</summary>
        internal void Run()
        {
            try
            {
                var result = RunInitialized(apartment, operation);
                _outcome = () => result;
            }
            catch (Exception exception)
            {
                var failure = ExceptionDispatchInfo.Capture(exception);
                _outcome = () =>
                {
                    failure.Throw();
                    return default!;
                };
            }
        }

        /// <summary>Returns the result, or rethrows the failure with its original stack trace.</summary>
        /// <returns>The operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal T GetResult() => _outcome!();
    }
}
