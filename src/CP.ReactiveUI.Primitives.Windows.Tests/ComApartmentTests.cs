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

/// <summary>Verifies COM work runs in the apartment that it needs, and on the calling thread when that is possible.</summary>
public sealed class ComApartmentTests
{
    /// <summary>The longest time to wait for a thread.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the thread and the apartment of the work for each kind of caller.</summary>
    /// <param name="caller">The apartment of the caller.</param>
    /// <param name="apartment">The apartment of the work.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ApartmentState.STA, ApartmentState.STA)]
    [Arguments(ApartmentState.STA, ApartmentState.MTA)]
    [Arguments(ApartmentState.MTA, ApartmentState.STA)]
    [Arguments(ApartmentState.MTA, ApartmentState.MTA)]
    public async Task Run_EachCaller_UsesRequestedApartmentAsync(ApartmentState caller, ApartmentState apartment)
    {
        var (callerId, worker) = await RunInApartmentAsync(caller, () => (Environment.CurrentManagedThreadId, ComApartment.Run(apartment, DescribeThread)));

        await Assert.That(worker.Apartment).IsEqualTo(apartment);
        await Assert.That(worker.Id == callerId).IsEqualTo(caller == apartment);
        await Assert.That(worker.Name).IsEqualTo(caller == apartment ? "Caller" : "COM");
    }

    /// <summary>Verifies the multithreaded apartment is the default, and a thread pool thread keeps the work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Run_WithoutApartment_IsMultithreadedAsync()
    {
        var (caller, worker) = await Task.Run(static () => (Environment.CurrentManagedThreadId, ComApartment.Run(DescribeThread)));

        await Assert.That(worker.Id).IsEqualTo(caller);
        await Assert.That(worker.Apartment).IsEqualTo(ApartmentState.MTA);
    }

    /// <summary>Verifies a failure reaches the caller unchanged, on the calling thread and from another one.</summary>
    /// <param name="apartment">The apartment of the work.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ApartmentState.STA)]
    [Arguments(ApartmentState.MTA)]
    public async Task Run_Failure_PropagatesAsync(ApartmentState apartment)
    {
        var failure = new InvalidOperationException("The work failed.");
        var caught = await RunInApartmentAsync(ApartmentState.STA, () =>
        {
            try
            {
                return ComApartment.Run<Exception?>(apartment, () => throw failure);
            }
            catch (InvalidOperationException exception)
            {
                return exception;
            }
        });

        await Assert.That(caught).IsSameReferenceAs(failure);
        await Assert.That(caught!.Message).IsEqualTo("The work failed.");
    }

    /// <summary>Verifies a started operation runs on its own named background thread in a single-threaded apartment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Start_Operation_RunsOnNamedThreadAsync()
    {
        var completion = new TaskCompletionSource<WorkerThread>(TaskCreationOptions.RunContinuationsAsynchronously);
        ComApartment.Start(() => completion.TrySetResult(DescribeThread()), "Shell changes");
        var worker = await TaskTimeout.WithinAsync(completion.Task, Timeout);

        await Assert.That(worker.Name).IsEqualTo("Shell changes");
        await Assert.That(worker.Apartment).IsEqualTo(ApartmentState.STA);
        await Assert.That(worker.IsBackground).IsTrue();
    }

    /// <summary>Verifies a native query works from a user interface thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_SingleThreadedCaller_ReturnsRowsAsync()
    {
        var result = await RunInApartmentAsync(
            ApartmentState.STA,
            static () => WindowsManagement.Query(WindowsManagement.CimNamespace, "SELECT BuildNumber FROM Win32_OperatingSystem"));
        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(result.Rows.Count).IsEqualTo(1);
    }

    /// <summary>Describes the current thread.</summary>
    /// <returns>The description.</returns>
    private static WorkerThread DescribeThread()
    {
        var thread = Thread.CurrentThread;
        return new(thread.ManagedThreadId, thread.GetApartmentState(), thread.Name, thread.IsBackground);
    }

    /// <summary>Runs a function on a new thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="apartment">The apartment of the thread.</param>
    /// <param name="function">The function.</param>
    /// <returns>The function result.</returns>
    private static async Task<T> RunInApartmentAsync<T>(ApartmentState apartment, Func<T> function)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => completion.TrySetResult(function())) { IsBackground = true, Name = "Caller" };
        thread.SetApartmentState(apartment);
        thread.Start();
        return await TaskTimeout.WithinAsync(completion.Task, Timeout);
    }

    /// <summary>Describes the thread that did the work.</summary>
    /// <param name="Id">The thread identifier.</param>
    /// <param name="Apartment">The apartment.</param>
    /// <param name="Name">The thread name.</param>
    /// <param name="IsBackground">Whether the thread lets the process end.</param>
    private sealed record WorkerThread(int Id, ApartmentState Apartment, string? Name, bool IsBackground);
}
