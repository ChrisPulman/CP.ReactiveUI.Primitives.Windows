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

/// <summary>Verifies the starts and ends of processes are found by a comparison of two lists.</summary>
public sealed class ProcessLifetimeTests
{
    /// <summary>The name of the first program.</summary>
    private const string FirstName = "first";

    /// <summary>The name of the second program.</summary>
    private const string SecondName = "second";

    /// <summary>The time between two comparisons.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(Fifty);

    /// <summary>A start time.</summary>
    private static readonly DateTimeOffset StartTime = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    /// <summary>Verifies a process that runs, a start and an end are reported for the program with the name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveLifetime_RealProcesses_ReportsChangesAsync()
    {
        using var running = ProcessTestChild.Start();
        StreamRecorder<ProcessLifetimeChange> recorder = new();
        using var subscription = ProcessMonitoring.ObserveLifetime(Interval, "CMD").Subscribe(recorder);
        var first = await recorder.WaitForAsync(change => change.ProcessId == running.Id);
        using var started = ProcessTestChild.Start();
        var second = await recorder.WaitForAsync(change => change.ProcessId == started.Id);
        await Assert.That(started.Finish()).IsTrue();
        var third = await recorder.WaitForAsync(change => change.ProcessId == started.Id && change.Kind == ProcessLifetimeKind.Exited);

        await Assert.That(first.Kind).IsEqualTo(ProcessLifetimeKind.Running);
        await Assert.That(first.ProcessName).IsEqualTo("cmd");
        await Assert.That(first.StartTimeUtc?.UtcDateTime).IsEqualTo(running.Process.StartTime.ToUniversalTime());
        await Assert.That(second.Kind).IsEqualTo(ProcessLifetimeKind.Started);
        await Assert.That(third).IsEqualTo(second with { Kind = ProcessLifetimeKind.Exited });
        await Assert.That(recorder.Values.TrueForAll(static change => change.ProcessName.Equals("cmd", StringComparison.OrdinalIgnoreCase))).IsTrue();
    }

    /// <summary>Verifies the stream without a name has all processes, also those without a start time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveLifetime_AllProcesses_BeginsWithRunningAsync()
    {
        using var process = Process.GetCurrentProcess();
        var processId = process.Id;
        StreamRecorder<ProcessLifetimeChange> recorder = new();
        using var subscription = ProcessMonitoring.ObserveLifetime(Interval).Subscribe(recorder);
        var change = await recorder.WaitForAsync(value => value.ProcessId == processId);

        await Assert.That(change.Kind).IsEqualTo(ProcessLifetimeKind.Running);
        await Assert.That(ProcessLifetimeReader.Read(null).Count).IsGreaterThan(One);
        await Assert.That(ProcessLifetimeReader.Read("no such program")).IsEmpty();
        await Assert.That(ProcessLifetimeReader.ReadStartTime(processId)).IsNotNull();
        await Assert.That(ProcessLifetimeReader.ReadStartTime(0)).IsNull();
    }

    /// <summary>Verifies the first list gives the running processes, and later ones the ends before the starts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_ChangedList_ReportsEndsFirstAsync()
    {
        ProcessLifetimeSample first = new(One, FirstName, StartTime);
        ProcessLifetimeSample second = new(Two, SecondName, StartTime);
        ProcessLifetimeSample third = new(Three, FirstName, null);
        using ProcessLifetimeSampler sampler = new(Sequence([first, second], [first, second], [third, second], []));

        await Assert.That(sampler.Capture()).IsEquivalentTo([first.ToChange(ProcessLifetimeKind.Running), second.ToChange(ProcessLifetimeKind.Running)]);
        await Assert.That(sampler.Capture()).IsEmpty();
        var changes = sampler.Capture();
        await Assert.That(changes.Count).IsEqualTo(Two);
        await Assert.That(changes[Zero]).IsEqualTo(first.ToChange(ProcessLifetimeKind.Exited));
        await Assert.That(changes[One]).IsEqualTo(third.ToChange(ProcessLifetimeKind.Started));
        await Assert.That(sampler.Capture()).IsEquivalentTo([second.ToChange(ProcessLifetimeKind.Exited), third.ToChange(ProcessLifetimeKind.Exited)]);
    }

    /// <summary>Verifies an identifier that Windows uses again gives an end and a start.</summary>
    /// <param name="name">The name of the new process.</param>
    /// <param name="seconds">The time between both starts.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(FirstName, 1)]
    [Arguments(SecondName, 0)]
    public async Task Capture_ReusedIdentifier_ReportsBothAsync(string name, int seconds)
    {
        ProcessLifetimeSample old = new(One, FirstName, StartTime);
        ProcessLifetimeSample current = new(One, name, StartTime.AddSeconds(seconds));
        using ProcessLifetimeSampler sampler = new(Sequence([old], [current]));
        _ = sampler.Capture();
        var changes = sampler.Capture();

        await Assert.That(changes.Count).IsEqualTo(Two);
        await Assert.That(changes[Zero]).IsEqualTo(old.ToChange(ProcessLifetimeKind.Exited));
        await Assert.That(changes[One]).IsEqualTo(current.ToChange(ProcessLifetimeKind.Started));
    }

    /// <summary>Verifies a start time that cannot be read at one moment does not look like another process, and that a known one is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_UnknownStartTime_KeepsProcessAsync()
    {
        ProcessLifetimeSample unknown = new(One, FirstName, null);
        var known = unknown with { StartTimeUtc = StartTime };
        using ProcessLifetimeSampler sampler = new(Sequence([unknown], [known], [unknown], []));
        _ = sampler.Capture();

        await Assert.That(sampler.Capture()).IsEmpty();
        await Assert.That(sampler.Capture()).IsEmpty();
        await Assert.That(sampler.Capture()).IsEquivalentTo([known.ToChange(ProcessLifetimeKind.Exited)]);
    }

    /// <summary>Verifies an observer that leaves inside a list gets no other change of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InValue_StopsListAsync()
    {
        ManualObservable<IReadOnlyList<ProcessLifetimeChange>> lists = new();
        ProcessLifetimeChange change = new(ProcessLifetimeKind.Started, One, FirstName, null);
        List<ProcessLifetimeChange> values = [];
        ProcessLifetimeSubscription? subscription = null;
        subscription = new(new ActionObserver(value =>
        {
            values.Add(value);
            subscription!.Dispose();
        }));
        _ = subscription.Start(lists);
        await Assert.That(lists.HasObservers).IsTrue();
        lists.OnNext([change, change]);

        await Assert.That(values).IsEquivalentTo([change]);
        await Assert.That(lists.HasObservers).IsFalse();
    }

    /// <summary>Verifies a list that cannot be read ends the stream with the error, and that the completion passes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveLifetime_ReadFails_EndsWithErrorAsync()
    {
        var failure = new InvalidOperationException("list");
        StreamRecorder<ProcessLifetimeChange> failed = new();
        using var subscription = ProcessMonitoring.ObserveLifetime(Interval, () => throw failure).Subscribe(failed);
        ManualObservable<IReadOnlyList<ProcessLifetimeChange>> lists = new();
        StreamRecorder<ProcessLifetimeChange> completed = new();
        using var other = new ProcessLifetimeSubscription(completed).Start(lists);
        lists.Complete();

        await Assert.That(await failed.WaitForEndAsync()).IsSameReferenceAs(failure);
        await Assert.That(await completed.WaitForEndAsync()).IsNull();
    }

    /// <summary>Verifies wrong arguments are refused at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveLifetime_WrongArgument_ThrowsAsync()
    {
        await Assert.That(static () => ProcessMonitoring.ObserveLifetime(TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => ProcessMonitoring.ObserveLifetime(TimeSpan.Zero, FirstName)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => ProcessMonitoring.ObserveLifetime(Interval, (string)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ProcessMonitoring.ObserveLifetime(Interval, " ")).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Gives one list after the other.</summary>
    /// <param name="lists">The lists.</param>
    /// <returns>The function that reads them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Func<IReadOnlyList<ProcessLifetimeSample>> Sequence(params ProcessLifetimeSample[][] lists) => new Queue<ProcessLifetimeSample[]>(lists).Dequeue;

    /// <summary>Calls a method for each change.</summary>
    /// <param name="onNext">The method.</param>
    private sealed class ActionObserver(Action<ProcessLifetimeChange> onNext) : IObserver<ProcessLifetimeChange>
    {
        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(ProcessLifetimeChange value) => onNext(value);
    }
}
