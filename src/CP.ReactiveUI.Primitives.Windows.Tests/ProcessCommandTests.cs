// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that programs run with their arguments, streams and limits, and that each kind of end is reported once.</summary>
public sealed class ProcessCommandTests
{
    /// <summary>The exit code of the scripts.</summary>
    private const int ExitCode = 3;

    /// <summary>The first line of the scripts.</summary>
    private const string FirstLine = "one";

    /// <summary>A text with letters that have different bytes in each encoding.</summary>
    private const string SpecialText = "Größe €";

    /// <summary>A script that waits for a line, and ends without one when the input is closed.</summary>
    private const string WaitingScript = "echo one& set /p line=";

    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan LongTime = TimeSpan.FromSeconds(60);

    /// <summary>Verifies the messages of a program arrive in their order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_RealProgram_ReportsStartLinesAndExitAsync()
    {
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script("echo one& echo two>&2& exit 3").Observe().Subscribe(recorder);
        var error = await recorder.WaitForEndAsync();
        var messages = recorder.Values;
        var processId = messages[Zero].ProcessId;

        await Assert.That(error).IsNull();
        await Assert.That(processId).IsGreaterThan(Zero);
        await Assert.That(messages.Count).IsEqualTo(Four);
        await Assert.That(messages[Zero]).IsEqualTo(new(ProcessMessageKind.Started, processId, null, null));
        await Assert.That(messages).Contains(new ProcessMessage(ProcessMessageKind.Output, processId, FirstLine, null));
        await Assert.That(messages).Contains(new ProcessMessage(ProcessMessageKind.Error, processId, "two", null));
        await Assert.That(messages[Three]).IsEqualTo(new(ProcessMessageKind.Exited, processId, null, ExitCode));
    }

    /// <summary>Verifies the result has the exit code and the lines of both streams.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_RealProgram_CollectsLinesAsync()
    {
        var result = await Script("echo one& echo two>&2& echo three& exit 3").RunAsync();

        await Assert.That(result.ExitCode).IsEqualTo(ExitCode);
        await Assert.That(result.Output).IsEquivalentTo([FirstLine, "three"]);
        await Assert.That(result.Errors).IsEquivalentTo(["two"]);
    }

    /// <summary>Verifies a program that fills both pipes does not block.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_ManyLines_DoesNotBlockAsync()
    {
        const int Lines = 2000;
        var result = await Script("(for /L %i in (1,1,2000) do @echo %i some text)& for /L %i in (1,1,2000) do @echo %i some text>&2").RunAsync(CancellationToken.None);

        await Assert.That(result.Output.Count).IsEqualTo(Lines);
        await Assert.That(result.Errors.Count).IsEqualTo(Lines);
        await Assert.That(result.Output[Lines - 1]).StartsWith("2000 ");
    }

    /// <summary>Verifies each subscription runs its own process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_TwoSubscriptions_StartTwoProcessesAsync()
    {
        var messages = Script(WaitingScript).Observe();
        StreamRecorder<ProcessMessage> first = new();
        StreamRecorder<ProcessMessage> second = new();
        using var firstRun = messages.Subscribe(first);
        using var secondRun = messages.Subscribe(second);
        _ = await first.WaitForEndAsync();
        _ = await second.WaitForEndAsync();

        await Assert.That(first.Values[Zero].ProcessId).IsNotEqualTo(second.Values[Zero].ProcessId);
    }

    /// <summary>Verifies the environment, the folder and the encoding of the program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_Configuration_ReachesProgramAsync()
    {
        using var folder = ProcessTestFolder.Create();
        var result = await Script($"echo [%CP_FIRST%][%CP_SECOND%][%TEMP%]& cd& echo {SpecialText}", "/u")
            .WithEnvironmentVariable("CP_FIRST", "old")
            .WithEnvironmentVariable("cp_first", "new value")
            .WithEnvironmentVariable("CP_SECOND", string.Empty)
            .WithEnvironmentVariable("TEMP", null)
            .WithWorkingDirectory(folder.FullPath)
            .WithEncoding(Encoding.Unicode)
            .RunAsync(CancellationToken.None);

        await Assert.That(result.Output[Zero]).StartsWith("[new value][").And.EndsWith("[%TEMP%]");
        await Assert.That(result.Output[One]).EndsWith(Path.GetFileName(folder.FullPath));
        await Assert.That(result.Output[Two]).IsEqualTo(SpecialText);
    }

    /// <summary>Verifies the program reads the lines of a stream, without a byte order mark.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithInput_Lines_ReachProgramAsync()
    {
        var result = await ProcessCommand.ForExecutable(Path.Combine(Environment.SystemDirectory, "findstr.exe"))
            .WithArguments("e")
            .WithEncoding(Encoding.UTF8)
            .WithInput(new ListObservable(SpecialText, FirstLine))
            .RunAsync(CancellationToken.None);

        await Assert.That(new List<string>(result.Output).FindAll(static line => line.Length != 0)).IsEquivalentTo([SpecialText, FirstLine]);
    }

    /// <summary>Verifies an open input lets the program wait, and that the run ends without the end of the input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithInput_ProgramEndsFirst_CompletesAsync()
    {
        var input = new ManualObservable<string>();
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script(WaitingScript).WithInput(input).Observe().Subscribe(recorder);
        _ = await recorder.WaitForAsync(static message => message.Line == FirstLine);
        await Assert.That(recorder.HasEnded).IsFalse();
        await Assert.That(input.HasObservers).IsTrue();
        input.OnNext("answer");

        await Assert.That(await recorder.WaitForEndAsync()).IsNull();
        await Assert.That(input.HasObservers).IsFalse();
    }

    /// <summary>Verifies an error of the input ends the program and the run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithInput_Error_EndsProgramAsync()
    {
        var failure = new InvalidOperationException("input");
        TaskCompletionSource<IObserver<string>> source = new(TaskCreationOptions.RunContinuationsAsynchronously);
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script(WaitingScript).WithInput(new DelegateObservable(observer =>
        {
            source.SetResult(observer);
            return EmptyDisposable.Instance;
        })).Observe().Subscribe(recorder);
        using var process = Process.GetProcessById(recorder.Values[Zero].ProcessId);
        var input = await source.Task;
        input.OnError(failure);
        input.OnError(new InvalidOperationException("late"));

        await Assert.That(await recorder.WaitForEndAsync()).IsSameReferenceAs(failure);
        await Assert.That(WaitForExit(process)).IsTrue();
    }

    /// <summary>Verifies an observer that leaves while an error ends the program does not get the error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithInput_ErrorAfterObserverLeft_IsNotReportedAsync()
    {
        IObserver<string>? input = null;
        using AssignmentSlot run = new();
        StreamRecorder<ProcessMessage> recorder = new();

        // The run leaves its input before it reports the error, and at this moment the observer leaves the run.
        DelegateObservable lines = new(observer =>
        {
            input = observer;
            return run;
        });
        run.Create(ProcessCommandRun.Start(CreateOptions(WaitingScript) with { Input = lines }, ProcessCommandSettings.Default, recorder));
        using var process = Process.GetProcessById(recorder.Values[Zero].ProcessId);
        input!.OnError(new InvalidOperationException("input"));

        await Assert.That(WaitForExit(process)).IsTrue();
        await Assert.That(recorder.HasEnded).IsFalse();
    }

    /// <summary>Verifies a program that does not exist is an error of the stream and of the task.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_MissingProgram_EndsWithErrorAsync()
    {
        const int FileNotFound = 2;
        var command = ProcessCommand.ForExecutable(@"C:\CP.ReactiveUI.Primitives.Windows\missing.exe");
        var observer = new CoreInteropCoverageTests.RecordingObserver<ProcessMessage>();
        using var run = command.Observe().Subscribe(observer);
        var failure = await Assert.That(() => command.RunAsync(CancellationToken.None)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(((NativeWin32Exception)observer.Error).NativeErrorCode).IsBetween(FileNotFound, FileNotFound + 1);
        await Assert.That(failure!.NativeErrorCode).IsBetween(FileNotFound, FileNotFound + 1);
        await Assert.That(observer.Values).IsEmpty();
    }

    /// <summary>Verifies a cancelled token starts nothing, and that a later cancellation ends the program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_Cancellation_EndsProgramAsync()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var input = new ManualObservable<string>();
        var running = Script(WaitingScript).WithInput(input).RunAsync(token);
        await Assert.That(input.HasObservers).IsTrue();
        cancellation.CancelAfter(TimeSpan.Zero);

        await Assert.That(() => running).Throws<OperationCanceledException>();
        await Assert.That(running.IsCanceled).IsTrue();
        await Assert.That(input.HasObservers).IsFalse();
        await Assert.That(() => ProcessCommand.ForExecutable("missing").RunAsync(token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies the program and the processes that it started end with the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_DuringRun_EndsProcessTreeAsync()
    {
        ProcessJob? job = null;
        StreamRecorder<ProcessMessage> recorder = new();
        var settings = ProcessCommandSettings.Default with { CreateJob = limits => job = ProcessJob.Create(limits) };
        var input = new ManualObservable<string>();

        // The second process starts after the first one joined the job.
        var run = Script("set /p line=& cmd /d /c echo one^& set /p line=").WithInput(input).Observe(settings).Subscribe(recorder);
        input.OnNext("start");
        _ = await recorder.WaitForAsync(static message => message.Line is not null);
        var processes = new List<int>(job!.GetProcessIds()).ConvertAll(Process.GetProcessById);
        run.Dispose();
        run.Dispose();

        await Assert.That(processes.Count).IsGreaterThanOrEqualTo(Two);
        await Assert.That(processes.TrueForAll(WaitForExit)).IsTrue();
        await Assert.That(recorder.HasEnded).IsFalse();
        processes.ForEach(static process => process.Dispose());
    }

    /// <summary>Verifies an observer that leaves with the first message ends the program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InFirstMessage_EndsProgramAsync()
    {
        Process? process = null;
        var input = new ManualObservable<string>();
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script(WaitingScript).WithInput(input).Observe().Select(message =>
        {
            process = Process.GetProcessById(message.ProcessId);
            return message;
        }).Take(One).Subscribe(recorder);

        await Assert.That(await recorder.WaitForEndAsync()).IsNull();
        await Assert.That(WaitForExit(process!)).IsTrue();
        await Assert.That(input.HasObservers).IsFalse();
        process!.Dispose();
    }

    /// <summary>Verifies a program ends with the subscription, although its limits let it go on after the end of its job.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_LimitsWithoutKill_EndsProgramAsync()
    {
        StreamRecorder<ProcessMessage> recorder = new();
        var run = WaitingProgram().WithLimits(new() { KillOnDispose = false }).Observe().Subscribe(recorder);
        var processId = recorder.Values[Zero].ProcessId;
        await Assert.That(IsRunning(processId)).IsTrue();
        run.Dispose();

        await Assert.That(SpinWait.SpinUntil(() => !IsRunning(processId), TimeSpan.FromSeconds(Ten))).IsTrue();
    }

    /// <summary>Verifies an observer that throws ends the program, and that its exception is logged.</summary>
    /// <param name="kind">The message that the observer does not accept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ProcessMessageKind.Started)]
    [Arguments(ProcessMessageKind.Output)]
    [Arguments(ProcessMessageKind.Exited)]
    public async Task Observe_ThrowingObserver_EndsRunAsync(ProcessMessageKind kind)
    {
        using var log = new RecordedLog();
        var failure = new InvalidOperationException("observer");
        var inputSubscriptions = 0;
        IObservable<string> input = kind == ProcessMessageKind.Exited
            ? new ListObservable()
            : new DelegateObservable(_ =>
            {
                inputSubscriptions++;
                return EmptyDisposable.Instance;
            });
        TaskCompletionSource<Exception> ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var completions = 0;
        Process? process = null;
        using var run = Script(WaitingScript).WithInput(input).Observe().Subscribe(
            message =>
            {
                process ??= Process.GetProcessById(message.ProcessId);
                if (message.Kind == kind)
                {
                    throw failure;
                }
            },
            ended.SetResult,
            () => completions++);

        await Assert.That(await TaskTimeout.WithinAsync(ended.Task, LongTime)).IsSameReferenceAs(failure);
        await Assert.That(WaitForExit(process!)).IsTrue();
        await Assert.That(completions).IsEqualTo(Zero);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
        await Assert.That(inputSubscriptions).IsEqualTo(kind == ProcessMessageKind.Output ? One : Zero);
        process!.Dispose();
    }

    /// <summary>Verifies bytes that the encoding does not know end the run with an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_WrongEncoding_EndsWithErrorAsync()
    {
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script($"echo {SpecialText}& set /p line=", "/u")
            .WithEncoding(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true))
            .WithInput(new ManualObservable<string>())
            .Observe()
            .Subscribe(recorder);
        using var process = Process.GetProcessById(recorder.Values[Zero].ProcessId);

        await Assert.That(await recorder.WaitForEndAsync()).IsTypeOf<DecoderFallbackException>();
        await Assert.That(WaitForExit(process)).IsTrue();
    }

    /// <summary>Verifies a program that was left running and keeps a pipe open does not hold the run, and that it goes on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ProgramLeftRunning_EndsAfterQuietTimeAsync()
    {
        ProcessJob? job = null;
        var clock = new ManualTimeProvider();
        StreamRecorder<ProcessMessage> recorder = new();
        ProcessCommandSettings settings = new(TimeSpan.FromSeconds(Five), limits => job = ProcessJob.Create(limits), clock);

        // The program that is left running writes one line and then only keeps the pipes open.
        var input = new ManualObservable<string>();
        List<Process> left = [];
        try
        {
            using var run = Script("set /p line=& start /b cmd /d /c ping -n 3 127.0.0.1 ^>nul^& echo one^& ping -n 60 127.0.0.1 ^>nul& exit 3")
                .WithInput(input)
                .Observe(settings)
                .Subscribe(recorder);
            input.OnNext("start");
            await Assert.That(SpinWait.SpinUntil(() => clock.ActiveTimers == One, LongTime)).IsTrue();
            _ = await recorder.WaitForAsync(static message => message.Line == FirstLine);
            await Assert.That(recorder.HasEnded).IsFalse();

            // Two processes are left: the second command interpreter and its last program.
            await Assert.That(SpinWait.SpinUntil(() => AddPrograms(job!, left), LongTime)).IsTrue();
            await Assert.That(SpinWait.SpinUntil(() => EndsAfterQuietTime(clock, recorder), LongTime)).IsTrue();
            await Assert.That(left.Exists(static process => process.HasExited)).IsFalse();
            await Assert.That(await recorder.WaitForEndAsync()).IsNull();
            await Assert.That(recorder.Values[Two].ExitCode).IsEqualTo(ExitCode);
            await Assert.That(clock.ActiveTimers).IsEqualTo(Zero);
        }
        finally
        {
            left.ForEach(Kill);
            left.ForEach(static process => process.Dispose());
        }
    }

    /// <summary>Verifies the quiet time does not run while the observer handles a line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_SlowObserver_GetsAllLinesAsync()
    {
        var clock = new SignalingClock();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script("echo one& echo two").Observe(ProcessCommandSettings.Default with { Clock = clock }).Subscribe(
            message =>
            {
                if (message.Line == FirstLine)
                {
                    entered.Set();
                    _ = release.Wait(LongTime);
                }

                recorder.OnNext(message);
            },
            recorder.OnError,
            recorder.OnCompleted);
        await Assert.That(entered.Wait(LongTime)).IsTrue();
        await TaskTimeout.WithinAsync(clock.TimerCreated, LongTime);
        clock.Inner.Advance(LongTime);
        await Assert.That(recorder.HasEnded).IsFalse();
        release.Set();

        await Assert.That(await recorder.WaitForEndAsync()).IsNull();
        await Assert.That(recorder.Values.ConvertAll(static message => message.Line)).IsEquivalentTo([null, FirstLine, "two", null]);
    }

    /// <summary>Verifies an observer that leaves with a line gets no line that the program wrote before its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InLine_IgnoresOtherLinesAsync()
    {
        var clock = new SignalingClock();
        TaskCompletionSource<bool> left = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? run = null;
        List<string?> lines = [];
        run = ProcessCommandRun.Start(
            CreateOptions("echo one& echo two& echo three"),
            ProcessCommandSettings.Default with { Clock = clock },
            new CallbackObserver(
                message =>
                {
                    lines.Add(message.Line);
                    if (message.Line == FirstLine)
                    {
                        // The process ended, so the other lines are in the pipe already.
                        _ = SpinWait.SpinUntil(() => clock.TimerCreated.IsCompleted && run is not null, LongTime);
                        run!.Dispose();
                        left.SetResult(true);
                    }
                },
                static () => { }));
        _ = await TaskTimeout.WithinAsync(left.Task, LongTime);
        await Task.Delay(Hundred);

        await Assert.That(lines).IsEquivalentTo([null, FirstLine]);
        await Assert.That(clock.Inner.ActiveTimers).IsEqualTo(Zero);
    }

    /// <summary>Verifies a process that cannot join a job runs without one, and that it still ends with the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_JobRefusesProcess_EndsOnlyProcessAsync()
    {
        using var api = new FakeProcessJobApi { Failing = { nameof(IProcessJobApi.Assign) } };
        StreamRecorder<ProcessMessage> recorder = new();
        var run = Script(WaitingScript).WithInput(new ManualObservable<string>()).Observe(CreateSettings(api)).Subscribe(recorder);
        using var process = Process.GetProcessById(recorder.Values[Zero].ProcessId);
        run.Dispose();

        await Assert.That(WaitForExit(process)).IsTrue();
        await Assert.That(api.Job.IsClosed).IsTrue();
    }

    /// <summary>Verifies a process that must have limits does not run without them, unless it ended already.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithLimits_JobRefusesProcess_EndsWithErrorAsync()
    {
        using var api = new FakeProcessJobApi { Failing = { nameof(IProcessJobApi.Assign) } };
        var settings = CreateSettings(api);
        StreamRecorder<ProcessMessage> running = new();
        StreamRecorder<ProcessMessage> finished = new();
        using var runningRun = WaitingProgram().WithLimits(new()).Observe(settings with { QuietTime = TimeSpan.Zero }).Subscribe(running);
        using var finishedRun = Script("exit 3").WithLimits(new()).Observe(settings with { QuietTime = LongTime }).Subscribe(finished);

        await Assert.That(await running.WaitForEndAsync()).IsTypeOf<NativeWin32Exception>();
        await Assert.That(running.Values).IsEmpty();
        await Assert.That(SpinWait.SpinUntil(() => !IsRunning(api.OpenedProcesses[Zero]), TimeSpan.FromSeconds(Ten))).IsTrue();
        await Assert.That(await finished.WaitForEndAsync()).IsNull();
        await Assert.That(finished.Values[One].ExitCode).IsEqualTo(ExitCode);
    }

    /// <summary>Verifies the limits reach the job, that they stay after the end, and that a rejected limit starts nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithLimits_Limits_ReachJobAsync()
    {
        const int KillFlag = 0x2000;
        const int ActiveProcessFlag = 0x8;
        const int FlagsOffset = 16;
        using var api = new FakeProcessJobApi();
        var command = Script("exit 3").WithLimits(new() { ActiveProcessCount = Two });
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = command.Observe(CreateSettings(api)).Subscribe(recorder);
        _ = await recorder.WaitForEndAsync();
        _ = api.Failing.Add(nameof(IProcessJobApi.CreateJob));
        StreamRecorder<ProcessMessage> refused = new();
        using var refusedRun = command.Observe(CreateSettings(api)).Subscribe(refused);

        await Assert.That(api.Changes.ConvertAll(static change => BitConverter.ToInt32(change.Value, FlagsOffset))).IsEquivalentTo([KillFlag | ActiveProcessFlag, ActiveProcessFlag]);
        await Assert.That(await refused.WaitForEndAsync()).IsTypeOf<NativeWin32Exception>();
        await Assert.That(refused.Values).IsEmpty();
    }

    /// <summary>Verifies an observer that leaves at the end gets nothing more.</summary>
    /// <param name="leavesBefore">Whether the observer leaves before the last message, and not in it.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Dispose_AtEnd_StopsMessagesAsync(bool leavesBefore)
    {
        using var api = new FakeProcessJobApi();
        TaskCompletionSource<bool> ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<ProcessMessageKind> kinds = [];
        var completions = 0;
        IDisposable? run = null;
        run = ProcessCommandRun.Start(
            CreateOptions("exit"),
            CreateSettings(api),
            new CallbackObserver(
                message =>
                {
                    kinds.Add(message.Kind);
                    if (message.Kind == ProcessMessageKind.Exited)
                    {
                        run!.Dispose();
                        ended.SetResult(true);
                    }
                    else if (leavesBefore)
                    {
                        // The first change of the job after its creation comes at the end of the run.
                        api.Changing = () =>
                        {
                            _ = SpinWait.SpinUntil(() => run is not null, LongTime);
                            run!.Dispose();
                            ended.SetResult(true);
                        };
                    }
                },
                () => completions++));
        _ = await TaskTimeout.WithinAsync(ended.Task, LongTime);
        await Assert.That(SpinWait.SpinUntil(() => api.Job.IsClosed, LongTime)).IsTrue();

        await Assert.That(kinds.Count).IsEqualTo(leavesBefore ? One : Two);
        await Assert.That(completions).IsEqualTo(Zero);
    }

    /// <summary>Verifies each method returns a changed copy and leaves the old command as it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task With_EachMethod_ReturnsChangedCopyAsync()
    {
        string[] arguments = ["a b", "c"];
        var command = ProcessCommand.ForExecutable("tool");
        var changed = command.WithArguments(arguments);
        arguments[Zero] = "changed";
        ProcessCommand[] copies =
        [
            changed,
            changed.WithWorkingDirectory("folder"),
            changed.WithEnvironmentVariable("name", null),
            changed.WithEncoding(Encoding.UTF8),
            changed.WithInput(new ListObservable()),
            changed.WithLimits(new()),
        ];

        await Assert.That(command.FileName).IsEqualTo("tool");
        await Assert.That(command.Arguments).IsEmpty();
        await Assert.That(new HashSet<ProcessCommand>(copies).Count).IsEqualTo(copies.Length);
        await Assert.That(Array.TrueForAll(copies, static copy => copy.FileName == "tool" && string.Join("|", copy.Arguments) == "a b|c")).IsTrue();
    }

    /// <summary>Verifies wrong values are refused at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task With_WrongValue_ThrowsAsync()
    {
        const string Cut = "a\0b";
        var command = ProcessCommand.ForExecutable("tool");

        await Assert.That(static () => ProcessCommand.ForExecutable(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ProcessCommand.ForExecutable(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ProcessCommand.ForExecutable(Cut)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithArguments(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => command.WithArguments("a", null!)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithArguments(Cut)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithWorkingDirectory(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithWorkingDirectory(Cut)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithEnvironmentVariable(string.Empty, "a")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithEnvironmentVariable("a=b", "a")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithEnvironmentVariable(Cut, "a")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithEnvironmentVariable("a", Cut)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => command.WithEncoding(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => command.WithInput(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => command.WithLimits(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => command.WithLimits(new() { CpuPercent = 0 })).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Describes a script of the command interpreter.</summary>
    /// <param name="script">The script, which has no quotation marks.</param>
    /// <param name="options">More options.</param>
    /// <returns>The command.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ProcessCommand Script(string script, params string[] options) =>
        ProcessCommand.ForExecutable(ProcessTestChild.CommandInterpreter).WithArguments([.. options, "/d", "/c", script]);

    /// <summary>Describes a program that runs for a minute, also when its input is closed. It starts no other program.</summary>
    /// <returns>The command.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ProcessCommand WaitingProgram() =>
        ProcessCommand.ForExecutable(Path.Combine(Environment.SystemDirectory, "ping.exe")).WithArguments("-n", "60", "127.0.0.1");

    /// <summary>Creates the values of a script. A run that starts with them calls the observer of the test itself.</summary>
    /// <param name="script">The script, which has no quotation marks.</param>
    /// <returns>The values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ProcessCommandOptions CreateOptions(string script) =>
        new(ProcessTestChild.CommandInterpreter) { CommandLine = $"/d /c \"{script}\"" };

    /// <summary>Creates settings with the native functions of a test.</summary>
    /// <param name="api">The native functions.</param>
    /// <returns>The settings.</returns>
    private static ProcessCommandSettings CreateSettings(FakeProcessJobApi api) =>
        ProcessCommandSettings.Default with { CreateJob = limits => ProcessJob.Create(limits, api) };

    /// <summary>Lets the quiet time pass.</summary>
    /// <param name="clock">The clock.</param>
    /// <param name="recorder">The recorder.</param>
    /// <returns>Whether the run ended.</returns>
    private static bool EndsAfterQuietTime(ManualTimeProvider clock, StreamRecorder<ProcessMessage> recorder)
    {
        clock.Advance(TimeSpan.FromSeconds(Five));
        return recorder.HasEnded;
    }

    /// <summary>Checks whether a process runs.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>Whether the process runs.</returns>
    private static bool IsRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Opens the command interpreter and the program that it waits for, when both run.</summary>
    /// <param name="job">The job of the processes.</param>
    /// <param name="programs">Receives the processes, which the caller disposes.</param>
    /// <returns>Whether both processes run.</returns>
    private static bool AddPrograms(ProcessJob job, List<Process> programs)
    {
        HashSet<string> names = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var processId in job.GetProcessIds())
        {
            try
            {
                var process = Process.GetProcessById(processId);
                programs.Add(process);
                _ = names.Add(process.ProcessName);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                // The process ended after the job listed it.
            }
        }

        if (names.IsSupersetOf(["cmd", "ping"]))
        {
            return true;
        }

        programs.ForEach(static process => process.Dispose());
        programs.Clear();
        return false;
    }

    /// <summary>Ends a process that can end by itself at the same moment.</summary>
    /// <param name="process">The process.</param>
    private static void Kill(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (Exception exception) when (exception is NativeWin32Exception or InvalidOperationException)
        {
            _ = WaitForExit(process);
        }
    }

    /// <summary>Waits for a process to end.</summary>
    /// <param name="process">The process.</param>
    /// <returns>Whether it ended in time.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool WaitForExit(Process process) => process.WaitForExit((int)LongTime.TotalMilliseconds);

    /// <summary>A manual clock that tells when its first timer exists, which is after the end of the process.</summary>
    private sealed class SignalingClock : TimeProvider
    {
        /// <summary>The first timer.</summary>
        private readonly TaskCompletionSource<bool> _timerCreated = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the clock.</summary>
        internal ManualTimeProvider Inner { get; } = new();

        /// <summary>Gets the first timer.</summary>
        internal Task TimerCreated => _timerCreated.Task;

        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = Inner.CreateTimer(callback, state, dueTime, period);
            _ = _timerCreated.TrySetResult(true);
            return timer;
        }
    }

    /// <summary>Publishes lines to each observer and completes.</summary>
    /// <param name="lines">The lines.</param>
    private sealed class ListObservable(params string[] lines) : IObservable<string>
    {
        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<string> observer)
        {
            Array.ForEach(lines, observer.OnNext);
            observer.OnCompleted();
            return EmptyDisposable.Instance;
        }
    }

    /// <summary>Calls a method for each subscription.</summary>
    /// <param name="subscribe">The method.</param>
    private sealed class DelegateObservable(Func<IObserver<string>, IDisposable> subscribe) : IObservable<string>
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable Subscribe(IObserver<string> observer) => subscribe(observer);
    }

    /// <summary>Calls methods for the messages and the completion.</summary>
    /// <param name="onNext">The method for messages.</param>
    /// <param name="onCompleted">The method for the completion.</param>
    private sealed class CallbackObserver(Action<ProcessMessage> onNext, Action onCompleted) : IObserver<ProcessMessage>
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => onCompleted();

        /// <inheritdoc />
        public void OnError(Exception error)
        {
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(ProcessMessage value) => onNext(value);
    }
}
