// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32.SafeHandles;
using Windows.Win32.System.JobObjects;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that processes join a job, end with it, keep its limits, and that its events arrive.</summary>
public sealed class ProcessJobTests
{
    /// <summary>The Windows error for a wrong process identifier.</summary>
    private const int InvalidParameter = 87;

    /// <summary>The Windows error for a list that is not complete.</summary>
    private const int MoreData = 234;

    /// <summary>The exit code of the test.</summary>
    private const int ExitCode = 3;

    /// <summary>The first connection of the fake.</summary>
    private const string FirstConnection = "Connect 0 1";

    /// <summary>The second connection of the fake.</summary>
    private const string SecondConnection = "Connect 1 1";

    /// <summary>The end of a connection of the fake.</summary>
    private const string Disconnection = "Disconnect";

    /// <summary>One gibibyte.</summary>
    private const long Gibibyte = 1L << 30;

    /// <summary>The native flag that ends the processes with the job.</summary>
    private const uint KillFlag = 0x2000;

    /// <summary>The position of the flags in the native limits.</summary>
    private const int FlagsOffset = 16;

    /// <summary>The size of the native accounting structure.</summary>
    private const int AccountingSize = 96;

    /// <summary>The positions in the accounting structure: the two times, the three numbers of processes, and the read and written bytes.</summary>
    private static readonly int[] AccountingOffsets = [0, 8, 36, 40, 44, 72, 80];

    /// <summary>Verifies the job lists its processes, and that it ends them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_RealProcesses_EndsThemAsync()
    {
        using var first = ProcessTestChild.Start();
        using var second = ProcessTestChild.Start();
        var job = ProcessJob.Create();
        job.Add(first.Process);
        job.Add(second.Id);
        var ids = job.GetProcessIds();
        job.Dispose();
        job.Dispose();

        await Assert.That(ids).Contains(first.Id);
        await Assert.That(ids).Contains(second.Id);
        await Assert.That(first.WaitForExit()).IsTrue();
        await Assert.That(second.WaitForExit()).IsTrue();
    }

    /// <summary>Verifies the job counts its processes and their memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatistics_RealProcess_CountsItAsync()
    {
        using var child = ProcessTestChild.Start();
        using var job = ProcessJob.Create();
        job.Add(child.Id);
        var statistics = job.GetStatistics();

        await Assert.That(statistics.ActiveProcesses).IsGreaterThanOrEqualTo(One);
        await Assert.That(statistics.TotalProcesses).IsGreaterThanOrEqualTo(statistics.ActiveProcesses);
        await Assert.That(statistics.TerminatedProcesses).IsEqualTo(Zero);
        await Assert.That(statistics.PeakJobMemoryBytes).IsGreaterThan(0UL);
        await Assert.That(statistics.PeakProcessMemoryBytes).IsGreaterThan(0UL);
    }

    /// <summary>Verifies processes live on when the job does not end them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WithoutKill_LeavesProcessesAsync()
    {
        using var child = ProcessTestChild.Start();
        using (var job = ProcessJob.Create(new() { KillOnDispose = false, AllowBreakaway = true }))
        {
            job.Add(child.Id);
        }

        await Assert.That(child.StillRuns()).IsTrue();
        await Assert.That(child.Finish()).IsTrue();
        await Assert.That(child.ExitCode).IsNotEqualTo(ExitCode);
    }

    /// <summary>Verifies the events of a real process that is in the job already.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_RealProcess_ReportsStartAndExitAsync()
    {
        using var child = ProcessTestChild.Start();
        var job = ProcessJob.Create();
        job.Add(child.Process);
        StreamRecorder<ProcessJobEvent> recorder = new();
        using var subscription = job.ObserveEvents().Subscribe(recorder);
        _ = await recorder.WaitForAsync(change => change == new ProcessJobEvent(ProcessJobEventKind.ProcessStarted, child.Id));
        await Assert.That(child.Finish()).IsTrue();
        _ = await recorder.WaitForAsync(change => change == new ProcessJobEvent(ProcessJobEventKind.ProcessExited, child.Id));
        _ = await recorder.WaitForAsync(static change => change == new ProcessJobEvent(ProcessJobEventKind.AllProcessesExited, null));
        job.Dispose();

        await Assert.That(await recorder.WaitForEndAsync()).IsNull();
    }

    /// <summary>Verifies all processes end with the exit code, and that the job reports the end of the last one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Terminate_RealProcess_EndsItWithExitCodeAsync()
    {
        using var child = ProcessTestChild.Start();
        using var job = ProcessJob.Create();
        StreamRecorder<ProcessJobEvent> recorder = new();
        using var subscription = job.ObserveEvents().Subscribe(recorder);
        job.Add(child.Process);
        job.Terminate(ExitCode);
        _ = await recorder.WaitForAsync(static change => change == new ProcessJobEvent(ProcessJobEventKind.AllProcessesExited, null));

        await Assert.That(child.WaitForExit()).IsTrue();
        await Assert.That(child.ExitCode).IsEqualTo(ExitCode);
    }

    /// <summary>Verifies an observer that comes after all others left gets the events of a real process as well.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_AfterLastObserverLeft_ReportsRealProcessAsync()
    {
        using var child = ProcessTestChild.Start();
        using var job = ProcessJob.Create();
        for (var round = 0; round < Three; round++)
        {
            StreamRecorder<ProcessJobEvent> recorder = new();
            using var subscription = job.ObserveEvents().Subscribe(recorder);
            if (round == 0)
            {
                job.Add(child.Id);
            }

            _ = await recorder.WaitForAsync(change => change == new ProcessJobEvent(ProcessJobEventKind.ProcessStarted, child.Id));
        }
    }

    /// <summary>
    /// Verifies Windows refuses a process above the limit. Its documentation says that this process ends, but Windows Server 2025 lets it run, so
    /// the test does not check that.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_AboveActiveProcessCount_ThrowsAsync()
    {
        using var first = ProcessTestChild.Start();
        using var second = ProcessTestChild.Start();
        using var job = ProcessJob.Create(new() { ActiveProcessCount = 1 });
        job.Add(first.Id);

        await Assert.That(() => job.Add(second.Id)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(job.GetProcessIds()).Contains(first.Id).And.DoesNotContain(second.Id);
        await Assert.That(first.StillRuns()).IsTrue();
    }

    /// <summary>Verifies Windows accepts limits for memory, and that it keeps them for a running process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetLimits_RealMemoryLimits_AreAcceptedAsync()
    {
        using var child = ProcessTestChild.Start();
        using var job = ProcessJob.Create(new() { ProcessMemoryBytes = Gibibyte, JobMemoryBytes = Gibibyte });
        job.Add(child.Id);
        job.SetLimits(new() { AllowBreakaway = true });

        await Assert.That(job.GetProcessIds()).Contains(child.Id);
        await Assert.That(child.Process.HasExited).IsFalse();
    }

    /// <summary>
    /// Verifies Windows accepts a limit for the processors and its removal. A server that shares its processors between users refuses the limit.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetLimits_RealCpuLimit_IsAcceptedAndRemovedAsync()
    {
        using var child = ProcessTestChild.Start();
        using var job = ProcessJob.Create();
        job.Add(child.Id);
        var failure = GetFailure(() =>
        {
            job.SetLimits(new() { CpuPercent = Fifty });
            job.SetLimits(new());
        });

        await Assert.That(failure?.NativeErrorCode ?? Fifty).IsEqualTo(Fifty);
        await Assert.That(child.Process.HasExited).IsFalse();
    }

    /// <summary>Verifies a process that does not exist and one that did not start are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_WrongProcess_ThrowsAsync()
    {
        using var job = ProcessJob.Create();
        using var process = new Process();
        var missing = await Assert.That(() => job.Add(int.MaxValue)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(missing!.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(() => job.Add(process)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => job.Add(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies all members refuse a disposed job, and that a stream from before completes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_DisposedJob_ThrowAsync()
    {
        var job = ProcessJob.Create();
        var events = job.ObserveEvents();
        job.Dispose();
        var observer = new CoreInteropCoverageTests.RecordingObserver<ProcessJobEvent>();
        using var subscription = events.Subscribe(observer);

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(() => job.Add(One)).Throws<ObjectDisposedException>();
        await Assert.That(() => job.SetLimits(new())).Throws<ObjectDisposedException>();
        await Assert.That(job.GetProcessIds).Throws<ObjectDisposedException>();
        await Assert.That(() => job.GetStatistics()).Throws<ObjectDisposedException>();
        await Assert.That(() => job.Terminate(One)).Throws<ObjectDisposedException>();
        await Assert.That(job.ObserveEvents).Throws<ObjectDisposedException>();
        await Assert.That(static () => ProcessJob.Create(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies each limit has its flag and its value, and that the limit for processors is removed only when it was set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetLimits_EachLimit_WritesNativeValueAsync()
    {
        const uint AllFlags = 0x2B08;

        // The product of this share and the native scale is a little below the whole number.
        const int ProcessorRate = 1999;
        const double ProcessorPercent = 19.99;
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        job.SetLimits(new() { AllowBreakaway = true, ActiveProcessCount = Seven, ProcessMemoryBytes = Gibibyte, JobMemoryBytes = Gibibyte + 1, CpuPercent = ProcessorPercent });
        job.SetLimits(new() { KillOnDispose = false });
        job.SetLimits(new());
        var full = MemoryMarshal.Read<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>(api.Changes[One].Value);

        await Assert.That(api.Changes.ConvertAll(static change => change.InformationClass)).IsEquivalentTo(
        [
            JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation,
            JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation,
            JOBOBJECTINFOCLASS.JobObjectCpuRateControlInformation,
            JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation,
            JOBOBJECTINFOCLASS.JobObjectCpuRateControlInformation,
            JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation,
        ]);
        await Assert.That(BitConverter.ToUInt32(api.Changes[Zero].Value, FlagsOffset)).IsEqualTo(KillFlag);
        await Assert.That((uint)full.BasicLimitInformation.LimitFlags).IsEqualTo(AllFlags);
        await Assert.That(full.BasicLimitInformation.ActiveProcessLimit).IsEqualTo((uint)Seven);
        await Assert.That((long)full.ProcessMemoryLimit).IsEqualTo(Gibibyte);
        await Assert.That((long)full.JobMemoryLimit).IsEqualTo(Gibibyte + 1);
        await Assert.That(BitConverter.ToInt32(api.Changes[Two].Value, Zero)).IsEqualTo(Five);
        await Assert.That(BitConverter.ToInt32(api.Changes[Two].Value, Four)).IsEqualTo(ProcessorRate);
        await Assert.That(BitConverter.ToUInt32(api.Changes[Three].Value, FlagsOffset)).IsEqualTo(0U);
        await Assert.That(BitConverter.ToInt32(api.Changes[Four].Value, Zero)).IsEqualTo(Zero);
    }

    /// <summary>Verifies each resource comes from its native field.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatistics_NativeValues_FillEachPropertyAsync()
    {
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        api.Answer = static bytes =>
        {
            // The two peaks are the last fields of the limits.
            var offsets = bytes.Length == AccountingSize ? AccountingOffsets : [bytes.Length - (Two * UIntPtr.Size), bytes.Length - UIntPtr.Size];
            for (var index = 0; index < offsets.Length; index++)
            {
                bytes[offsets[index]] = (byte)(offsets.Length + index);
            }

            return 0;
        };

        await Assert.That(job.GetStatistics()).IsEqualTo(new(TimeSpan.FromTicks(Seven), TimeSpan.FromTicks(Eight), Nine, Ten, Eleven, Twelve, Thirteen, Two, Three));
    }

    /// <summary>Verifies wrong limits are refused before anything changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetLimits_WrongLimit_ThrowsAsync()
    {
        const double TooSmallPercent = 0.009;
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        ProcessJobLimits[] limits =
        [
            new() { ActiveProcessCount = 0 },
            new() { ProcessMemoryBytes = -1 },
            new() { JobMemoryBytes = 0 },
            new() { CpuPercent = TooSmallPercent },
            new() { CpuPercent = Hundred + 1 },
            new() { CpuPercent = double.NaN },
        ];
        foreach (var limit in limits)
        {
            await Assert.That(() => job.SetLimits(limit)).ThrowsExactly<ArgumentOutOfRangeException>();
        }

        await Assert.That(static () => new ProcessJobLimits { JobMemoryBytes = Gibibyte * Four }.ToNative(uint.MaxValue)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => job.SetLimits(null!)).Throws<ArgumentNullException>();
        await Assert.That(api.Changes.Count).IsEqualTo(One);
    }

    /// <summary>Verifies each native failure throws, and that a job that cannot be created stays closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_NativeFailure_ThrowAsync()
    {
        using var api = new FakeProcessJobApi { Failing = { nameof(IProcessJobApi.CreateJob) } };
        await AssertFailsAsync(() => ProcessJob.Create(new(), api));
        api.Failing.Clear();
        using var job = ProcessJob.Create(new(), api);
        (string Name, Action Call)[] calls =
        [
            (nameof(IProcessJobApi.OpenProcess), () => job.Add(One)),
            (nameof(IProcessJobApi.Assign), () => job.Add(One)),
            (nameof(IProcessJobApi.Terminate), () => job.Terminate(One)),
            (nameof(JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation), () => job.SetLimits(new())),
            (nameof(JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation), () => job.GetStatistics()),
            (nameof(JOBOBJECTINFOCLASS.JobObjectBasicAndIoAccountingInformation), () => job.GetStatistics()),
            (nameof(JOBOBJECTINFOCLASS.JobObjectBasicProcessIdList), () => job.GetProcessIds()),
            (nameof(JOBOBJECTINFOCLASS.JobObjectCpuRateControlInformation), () => ProcessJob.Create(new() { CpuPercent = One }, api)),
        ];
        foreach (var (name, call) in calls)
        {
            _ = api.Failing.Add(name);
            await AssertFailsAsync(call);
            api.Failing.Clear();
        }

        await Assert.That(api.Job.IsClosed).IsTrue();
    }

    /// <summary>Verifies the list grows until all processes fit, and that a short list with a wrong count is complete.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProcessIds_ManyProcesses_GrowsListAsync()
    {
        const int Processes = 300;
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        List<int> capacities = [];
        api.Answer = bytes =>
        {
            var capacity = (bytes.Length - Eight) / UIntPtr.Size;
            capacities.Add(capacity);
            var listed = Math.Min(capacity, Processes);
            WriteList(bytes, Processes, listed);

            // The first answer has a full list without an error, and the second one has an error.
            return capacities.Count == Two ? MoreData : 0;
        };
        var ids = job.GetProcessIds();
        api.Answer = static bytes =>
        {
            WriteList(bytes, Two, One);
            return 0;
        };

        await Assert.That(ids.Count).IsEqualTo(Processes);
        await Assert.That(ids[Processes - 1]).IsEqualTo(Processes);
        await Assert.That(capacities.Count).IsEqualTo(Three);
        await Assert.That(job.GetProcessIds()).IsEquivalentTo([One]);
    }

    /// <summary>Verifies each message becomes its event, and that messages without a meaning are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_EachMessage_HasItsKindAsync()
    {
        const uint LastNumber = 14;
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        StreamRecorder<ProcessJobEvent> recorder = new();
        using var subscription = job.ObserveEvents().Subscribe(recorder);
        for (var number = 0U; number < LastNumber; number++)
        {
            api.Send(number, Hundred + (int)number);
        }

        api.Send((uint)ProcessJobEventKind.AllProcessesExited, 0);
        _ = await recorder.WaitForAsync(static change => change.ProcessId is null);

        await Assert.That(string.Join(" ", recorder.Values.ConvertAll(static change => $"{(int)change.Kind}:{change.ProcessId}"))).IsEqualTo("3:103 4:104 6:106 7:107 8:108 9:109 10:110 4:");
    }

    /// <summary>Verifies the job is disconnected after the last observer, and connected again for the next one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_LastObserverLeaves_DisconnectsAsync()
    {
        using var api = new FakeProcessJobApi { Failing = { nameof(IProcessJobApi.Disconnect) } };
        var job = ProcessJob.Create(new(), api);
        StreamRecorder<ProcessJobEvent> first = new();
        StreamRecorder<ProcessJobEvent> second = new();
        var firstSubscription = job.ObserveEvents().Subscribe(first);
        var secondSubscription = job.ObserveEvents().Subscribe(second);
        firstSubscription.Dispose();
        await Assert.That(api.Connections).IsEquivalentTo([FirstConnection]);
        secondSubscription.Dispose();
        await Assert.That(api.Connections).IsEquivalentTo([FirstConnection, Disconnection]);
        await Assert.That(SpinWait.SpinUntil(() => api.Ports[Zero].IsClosed, TimeSpan.FromSeconds(Fifty))).IsTrue();
        using var again = job.ObserveEvents().Subscribe(first);
        job.Dispose();

        await Assert.That(api.Connections).IsEquivalentTo([FirstConnection, Disconnection, SecondConnection, Disconnection]);
        await Assert.That(await first.WaitForEndAsync()).IsNull();
        await Assert.That(second.HasEnded).IsFalse();
        await Assert.That(SpinWait.SpinUntil(() => api.Ports[One].IsClosed, TimeSpan.FromSeconds(Fifty))).IsTrue();
    }

    /// <summary>Verifies the port stays open while its thread handles an event, although the last observer left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_ObserverLeavesDuringEvent_ClosesPortAfterThreadAsync()
    {
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        List<int?> processes = [];
        var subscription = job.ObserveEvents().Subscribe(change =>
        {
            processes.Add(change.ProcessId);
            entered.Set();
            _ = release.Wait(TimeSpan.FromSeconds(Fifty));
        });
        api.Send((uint)ProcessJobEventKind.ProcessStarted, One);
        api.Send((uint)ProcessJobEventKind.ProcessStarted, Two);
        await Assert.That(entered.Wait(TimeSpan.FromSeconds(Fifty))).IsTrue();
        subscription.Dispose();
        await Assert.That(api.Ports[Zero].IsClosed).IsFalse();
        release.Set();

        await Assert.That(SpinWait.SpinUntil(() => api.Ports[Zero].IsClosed, TimeSpan.FromSeconds(Fifty))).IsTrue();
        await Assert.That(processes).IsEquivalentTo([(int?)One]);
    }

    /// <summary>Verifies a completion port that cannot be created or connected ends the stream and is closed.</summary>
    /// <param name="call">The name of the call that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IProcessJobApi.CreatePort))]
    [Arguments(nameof(IProcessJobApi.Connect))]
    public async Task ObserveEvents_PortFailure_EndsStreamAsync(string call)
    {
        using var api = new FakeProcessJobApi { Failing = { call } };
        using var job = ProcessJob.Create(new(), api);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ProcessJobEvent>();
        using var subscription = job.ObserveEvents().Subscribe(observer);

        await Assert.That(((NativeWin32Exception)observer.Error).NativeErrorCode).IsEqualTo(FakeProcessJobApi.Failure);
        await Assert.That(api.Ports[Zero].IsClosed).IsTrue();
    }

    /// <summary>Verifies a failed wait ends the stream, and that an observer can subscribe again from its error handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_WaitFailure_AllowsNewSubscriptionAsync()
    {
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        StreamRecorder<ProcessJobEvent> second = new();
        TaskCompletionSource<Exception> failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? again = null;
        using var subscription = job.ObserveEvents().Subscribe(static _ => { }, error =>
        {
            again = job.ObserveEvents().Subscribe(second);
            failure.SetResult(error);
        });
        api.FailWait();
        var error = await TaskTimeout.WithinAsync(failure.Task, TimeSpan.FromSeconds(Fifty));
        await Assert.That(SpinWait.SpinUntil(() => api.Ports[Zero].IsClosed, TimeSpan.FromSeconds(Fifty))).IsTrue();

        // The end of the first connection does not touch the second one.
        await Assert.That(api.Connections).IsEquivalentTo([FirstConnection, Disconnection, SecondConnection]);
        again!.Dispose();

        await Assert.That(((NativeWin32Exception)error).NativeErrorCode).IsEqualTo(FakeProcessJobApi.Failure);
        await Assert.That(api.Connections).IsEquivalentTo([FirstConnection, Disconnection, SecondConnection, Disconnection]);
    }

    /// <summary>Verifies an observer that comes while the job closes only completes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_DuringDispose_CompletesAsync()
    {
        using var api = new FakeProcessJobApi();
        var job = ProcessJob.Create(new(), api);
        var events = job.ObserveEvents();
        var observer = new CoreInteropCoverageTests.RecordingObserver<ProcessJobEvent>();
        IDisposable? subscription = null;
        api.Job.Closing = () => subscription = events.Subscribe(observer);
        job.Dispose();
        subscription!.Dispose();

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(api.Ports).IsEmpty();
    }

    /// <summary>Verifies an observer that throws ends alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_ThrowingObserver_EndsAloneAsync()
    {
        using var api = new FakeProcessJobApi();
        using var job = ProcessJob.Create(new(), api);
        var sent = 0;
        StreamRecorder<ProcessJobEvent> last = new();
        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(job.ObserveEvents(), () =>
        {
            // The recorder is the last observer, so the others have the event when it arrives.
            using var subscription = job.ObserveEvents().Subscribe(last);
            var processId = ++sent;
            api.Send((uint)ProcessJobEventKind.ProcessStarted, processId);
            _ = SpinWait.SpinUntil(() => last.Values.Count == processId, TimeSpan.FromSeconds(Fifty));
        });

        await Assert.That(last.Values.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies the native functions report the error of a handle that is not valid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProcessJobApi_InvalidHandle_ReturnsErrorAsync()
    {
        const int InvalidHandle = 0x7FFF_FFF0;
        var api = new ProcessJobApi();
        using SafeFileHandle invalid = new(new(InvalidHandle), ownsHandle: false);
        using ProcessJobPort port = new(new(InvalidHandle), ownsHandle: false);

        await Assert.That(api.Assign(invalid, invalid)).IsNotEqualTo(Zero);
        await Assert.That(api.Terminate(invalid, One)).IsNotEqualTo(Zero);
        await Assert.That(api.Connect(invalid, One, port)).IsNotEqualTo(Zero);
        await Assert.That(api.Disconnect(invalid)).IsNotEqualTo(Zero);
        await Assert.That(api.Wait(port, out _)).IsNotEqualTo(Zero);
        await Assert.That(api.Post(port, One)).IsNotEqualTo(Zero);
        await Assert.That(api.Query(invalid, JOBOBJECTINFOCLASS.JobObjectBasicProcessIdList, new byte[Hundred])).IsNotEqualTo(Zero);
    }

    /// <summary>Writes the native list of processes, with the numbers from one as identifiers.</summary>
    /// <param name="bytes">The buffer.</param>
    /// <param name="assigned">The number of processes in the job.</param>
    /// <param name="listed">The number of processes in the list.</param>
    private static void WriteList(byte[] bytes, int assigned, int listed)
    {
        BitConverter.GetBytes(assigned).CopyTo(bytes, Zero);
        BitConverter.GetBytes(listed).CopyTo(bytes, Four);
        for (var index = 0; index < listed; index++)
        {
            BitConverter.GetBytes(index + 1).CopyTo(bytes, Eight + (index * UIntPtr.Size));
        }
    }

    /// <summary>Verifies a call throws the error of the fake.</summary>
    /// <param name="call">The call.</param>
    /// <returns>A task representing the assertion.</returns>
    private static async Task AssertFailsAsync(Action call)
    {
        var failure = await Assert.That(call).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(FakeProcessJobApi.Failure);
    }

    /// <summary>Runs a call and returns its exception.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The exception, or null.</returns>
    private static NativeWin32Exception? GetFailure(Action call)
    {
        try
        {
            call();
            return null;
        }
        catch (NativeWin32Exception exception)
        {
            return exception;
        }
    }
}
