// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Runtime.ExceptionServices;
using Windows.Win32;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Runs WMI work in the multithreaded apartment, so a user interface thread never pumps messages inside a provider call.</summary>
internal static class WmiApartment
{
    /// <summary>Runs an operation in the multithreaded apartment and waits for its result.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation, which must release its COM objects before it returns.</param>
    /// <returns>The operation result.</returns>
    internal static T Run<T>(Func<T> operation)
    {
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
        {
            return RunInitialized(operation);
        }

        var call = new WorkerCall<T>(operation);
        var worker = new Thread(call.Run) { IsBackground = true, Name = "WMI" };
        worker.Start();
        worker.Join();
        return call.GetResult();
    }

    /// <summary>Holds a COM initialization reference while an operation runs on the current thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <returns>The operation result.</returns>
    private static T RunInitialized<T>(Func<T> operation)
    {
        _ = WmiError.Check(PInvoke.CoInitializeEx(COINIT.COINIT_MULTITHREADED));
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
    /// <param name="operation">The operation.</param>
    private sealed class WorkerCall<T>(Func<T> operation)
    {
        /// <summary>The operation outcome, which is set once the worker thread ends.</summary>
        private Func<T>? _outcome;

        /// <summary>Runs the operation on the worker thread.</summary>
        internal void Run()
        {
            try
            {
                var result = RunInitialized(operation);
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
