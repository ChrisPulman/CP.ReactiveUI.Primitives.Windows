// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies WMI work never runs in a single-threaded apartment.</summary>
public sealed class WmiApartmentTests
{
    /// <summary>Verifies a caller outside a single-threaded apartment keeps its thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Run_MultithreadedCaller_StaysOnThreadAsync()
    {
        var (caller, worker) = await Task.Run(static () => (Environment.CurrentManagedThreadId, WmiApartment.Run(static () => Environment.CurrentManagedThreadId)));
        await Assert.That(worker).IsEqualTo(caller);
    }

    /// <summary>Verifies a user interface thread waits for a multithreaded worker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Run_SingleThreadedCaller_UsesWorkerAsync()
    {
        var state = await RunSingleThreadedAsync(static () => WmiApartment.Run(static () => Thread.CurrentThread.GetApartmentState()));
        await Assert.That(state).IsEqualTo(ApartmentState.MTA);
    }

    /// <summary>Verifies a worker failure reaches the caller unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Run_SingleThreadedFailure_PropagatesAsync()
    {
        var failure = new InvalidOperationException();
        var caught = await RunSingleThreadedAsync(() =>
        {
            try
            {
                return WmiApartment.Run<Exception?>(() => throw failure);
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
        });
        await Assert.That(caught).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies a native query works from a user interface thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_SingleThreadedCaller_ReturnsRowsAsync()
    {
        var result = await RunSingleThreadedAsync(static () => WindowsManagement.Query(WindowsManagement.CimNamespace, "SELECT BuildNumber FROM Win32_OperatingSystem"));
        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(result.Rows.Count).IsEqualTo(1);
    }

    /// <summary>Runs a function on a single-threaded apartment thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="function">The function.</param>
    /// <returns>The function result.</returns>
    private static Task<T> RunSingleThreadedAsync<T>(Func<T> function)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => completion.TrySetResult(function())) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
