// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32.SafeHandles;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the end of a process is reported once, with its exit code, and only while somebody observes it.</summary>
public sealed class ProcessExitObservationTests
{
    /// <summary>Verifies a process that ends gives its exit code and a completion, for each subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveExit_ProcessEnds_ReportsExitCodeAsync()
    {
        using var child = ProcessTestChild.Start();
        var exit = ProcessMonitoring.ObserveExit(child.Id);
        StreamRecorder<ProcessExit> first = new();
        StreamRecorder<ProcessExit> second = new();
        using var firstWait = exit.Subscribe(first);
        using var secondWait = exit.Subscribe(second);
        await Assert.That(child.StillRuns()).IsTrue();
        await Assert.That(first.HasEnded).IsFalse();
        await Assert.That(child.Finish()).IsTrue();

        await Assert.That(await first.WaitForEndAsync()).IsNull();
        await Assert.That(await second.WaitForEndAsync()).IsNull();
        await Assert.That(first.Values).IsEquivalentTo([new ProcessExit(child.Id, child.Process.ExitCode)]);
        await Assert.That(second.Values).IsEquivalentTo(first.Values);
    }

    /// <summary>Verifies a process that ended already, and that a handle keeps, is reported as well. Its exit code can be negative.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveExit_ProcessEndedBefore_ReportsExitCodeAsync()
    {
        using var child = ProcessTestChild.Start();
        child.Process.Kill();
        await Assert.That(child.WaitForExit()).IsTrue();
        StreamRecorder<ProcessExit> recorder = new();
        using var wait = ProcessMonitoring.ObserveExit(child.Id).Subscribe(recorder);

        await Assert.That(await recorder.WaitForEndAsync()).IsNull();
        await Assert.That(recorder.Values).IsEquivalentTo([new ProcessExit(child.Id, -1)]);
    }

    /// <summary>Verifies an identifier without a process is an error of the stream.</summary>
    /// <param name="processId">The identifier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task ObserveExit_NoProcess_EndsWithErrorAsync(int processId)
    {
        const int InvalidParameter = 87;
        StreamRecorder<ProcessExit> recorder = new();
        using var wait = ProcessMonitoring.ObserveExit(processId).Subscribe(recorder);
        var error = await recorder.WaitForEndAsync();

        await Assert.That((error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(recorder.Values).IsEmpty();
    }

    /// <summary>Verifies an observer that left gets nothing, also when the end of the process arrives at the same time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_BeforeEnd_StopsWaitAsync()
    {
        using var child = ProcessTestChild.Start();
        StreamRecorder<ProcessExit> recorder = new();
        var observation = (ProcessExitObservation)ProcessExitObservation.Start(child.Id, recorder);
        observation.Dispose();
        observation.Dispose();
        await Assert.That(child.Finish()).IsTrue();
        observation.Report();
        await Task.Delay(Hundred);

        await Assert.That(recorder.Values).IsEmpty();
        await Assert.That(recorder.HasEnded).IsFalse();
    }

    /// <summary>Verifies an observer that leaves with the value gets no completion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InValue_StopsCompletionAsync()
    {
        using var child = ProcessTestChild.Start();
        using var process = ProcessQueryHandle.OpenForWait(child.Id);
        StreamRecorder<ProcessExit> recorder = new();
        LeavingObserver observer = new(recorder);
        ProcessExitObservation observation = new(child.Id, process, observer);
        observer.Subscription = observation;
        await Assert.That(child.Finish()).IsTrue();
        observation.Report();

        await Assert.That(recorder.Values.Count).IsEqualTo(One);
        await Assert.That(recorder.HasEnded).IsFalse();
        await Assert.That(process.IsClosed).IsTrue();
    }

    /// <summary>Verifies the exit code of a handle that is no process is an error of the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Report_InvalidHandle_EndsWithErrorAsync()
    {
        const int InvalidHandle = 6;
        using SafeWaitHandle process = new(new(0x7FFF_FFF0), ownsHandle: false);
        StreamRecorder<ProcessExit> recorder = new();
        using ProcessExitObservation observation = new(One, process, recorder);
        observation.Report();
        var error = await recorder.WaitForEndAsync();

        await Assert.That((error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidHandle);
        await Assert.That(recorder.Values).IsEmpty();
    }

    /// <summary>Verifies an observer that throws gets its exception as an error, which is logged, and no completion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveExit_ThrowingObserver_IsLoggedAsync()
    {
        using var log = new RecordedLog();
        using var child = ProcessTestChild.Start();
        var failure = new InvalidOperationException("observer");
        TaskCompletionSource<Exception> ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using var wait = ProcessMonitoring.ObserveExit(child.Id).Subscribe(_ => throw failure, ended.SetResult);
        await Assert.That(child.Finish()).IsTrue();

        await Assert.That(await TaskTimeout.WithinAsync(ended.Task, TimeSpan.FromSeconds(Fifty))).IsSameReferenceAs(failure);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
    }

    /// <summary>Leaves the stream with the first value.</summary>
    /// <param name="recorder">Receives the values.</param>
    private sealed class LeavingObserver(StreamRecorder<ProcessExit> recorder) : IObserver<ProcessExit>
    {
        /// <summary>Gets or sets the subscription.</summary>
        internal ProcessExitObservation? Subscription { get; set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => recorder.OnCompleted();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => recorder.OnError(error);

        /// <inheritdoc />
        public void OnNext(ProcessExit value)
        {
            recorder.OnNext(value);
            Subscription!.Dispose();
        }
    }
}
