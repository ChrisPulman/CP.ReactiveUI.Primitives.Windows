// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// One running process of a <see cref="ProcessCommand"/>. Two background threads read its output and its errors. The run ends when the process
/// ended and both pipes ended. A program that the process left running can keep the pipes open, so a quiet time after the exit also ends the run.
/// </summary>
internal sealed class ProcessCommandRun : IDisposable
{
    /// <summary>Protects the state. No observer runs while a thread holds it.</summary>
    private readonly Lock _gate = new();

    /// <summary>Lets one message after the other reach the observer. <see cref="Dispose"/> never waits for it.</summary>
    private readonly Lock _delivery = new();

    /// <summary>The surroundings.</summary>
    private readonly ProcessCommandSettings _settings;

    /// <summary>The observer.</summary>
    private readonly IObserver<ProcessMessage> _observer;

    /// <summary>The limits of the job.</summary>
    private readonly ProcessJobLimits _limits;

    /// <summary>The process. The last user disposes it.</summary>
    private readonly Process _process;

    /// <summary>The process identifier.</summary>
    private readonly int _processId;

    /// <summary>The job, which is empty when the process could not join it.</summary>
    private readonly ProcessJob _job;

    /// <summary>Whether the process is in the job.</summary>
    private readonly bool _isInJob;

    /// <summary>The standard input.</summary>
    private readonly ProcessCommandInput _input;

    /// <summary>The standard output.</summary>
    private readonly StreamReader _output;

    /// <summary>The standard error.</summary>
    private readonly StreamReader _errors;

    /// <summary>The users of the process: the two readers and the handler of the exit.</summary>
    private int _users = 3;

    /// <summary>The number of pipes that can still have lines.</summary>
    private int _openPipes = 2;

    /// <summary>A value indicating whether the observer handles a line.</summary>
    private bool _isDelivering;

    /// <summary>The exit code, or <see langword="null"/> while the process runs.</summary>
    private int? _exitCode;

    /// <summary>The timer that ends the run after the exit of the process.</summary>
    private ITimer? _quietTimer;

    /// <summary>A value indicating whether the run reached its end, for any reason.</summary>
    private bool _isEnding;

    /// <summary>A value indicating whether the observer left. It gets no more messages.</summary>
    private volatile bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="ProcessCommandRun"/> class.</summary>
    /// <param name="options">The command.</param>
    /// <param name="settings">The surroundings.</param>
    /// <param name="observer">The observer.</param>
    /// <param name="start">The process, which runs, and its pipes.</param>
    /// <param name="job">The job.</param>
    /// <param name="isInJob">Whether the process is in the job.</param>
    private ProcessCommandRun(
        ProcessCommandOptions options,
        ProcessCommandSettings settings,
        IObserver<ProcessMessage> observer,
        ProcessCommandStart start,
        ProcessJob job,
        bool isInJob)
    {
        _settings = settings;
        _observer = observer;
        _limits = options.Limits ?? new();
        _process = start.Process;
        _processId = start.Process.Id;
        _job = job;
        _isInJob = isInJob;
        _input = new(start.Input, start.InputEncoding, Fail);
        _output = start.Output;
        _errors = start.Errors;
    }

    /// <summary>Gets the time until the run ends when nothing happens. The caller holds the gate.</summary>
    private TimeSpan RemainingTime => _isDelivering ? Timeout.InfiniteTimeSpan : _settings.QuietTime;

    /// <summary>Ends the process and the processes that it started, unless the run ended already.</summary>
    public void Dispose()
    {
        _isDisposed = true;
        if (TryEnd())
        {
            EndProcesses();
        }
    }

    /// <summary>Starts the process of a command.</summary>
    /// <param name="options">The command.</param>
    /// <param name="settings">The surroundings.</param>
    /// <param name="observer">The observer, which gets an error when the process cannot start.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable Start(ProcessCommandOptions options, ProcessCommandSettings settings, IObserver<ProcessMessage> observer)
    {
        ProcessJob? job = null;
        ProcessCommandStart? start = null;
        bool isInJob;
        try
        {
            job = settings.CreateJob(options.Limits ?? new());
            start = ProcessCommandStart.Create(options);
            isInJob = TryJoin(job, start.Process, options.Limits is null ? null : settings.QuietTime);
        }
        catch (Exception exception)
        {
            start?.Dispose();
            job?.Dispose();
            observer.OnError(exception);
            return EmptyDisposable.Instance;
        }

        ProcessCommandRun run = new(options, settings, observer, start, job, isInJob);
        run.Begin(options.Input);
        return run;
    }

    /// <summary>Adds the process to its job.</summary>
    /// <param name="job">The job.</param>
    /// <param name="process">The process.</param>
    /// <param name="endingTime">
    /// The longest wait for the end of a process that is not in the job, or <see langword="null"/> when the process can run without a job, because
    /// the caller set no limits.
    /// </param>
    /// <returns><see langword="false"/> when the process ended already, or when it is in another job on Windows 7.</returns>
    private static bool TryJoin(ProcessJob job, Process process, TimeSpan? endingTime)
    {
        try
        {
            job.Add(process);
            return true;
        }
        catch (Win32Exception)
        {
            if (endingTime is not { } time || process.WaitForExit((int)time.TotalMilliseconds))
            {
                return false;
            }

            ProcessTermination.End(process.SafeHandle);
            throw;
        }
    }

    /// <summary>Reports the start and then reads the streams. The exit is handled last, so that it is never reported before the start.</summary>
    /// <param name="input">The lines for the standard input.</param>
    private void Begin(IObservable<string>? input)
    {
        Publish(new(ProcessMessageKind.Started, _processId, null, null));
        StartReader(_output, ProcessMessageKind.Output);
        StartReader(_errors, ProcessMessageKind.Error);
        _input.Start(_isDisposed ? null : input);
        _process.Exited += OnExited;
        _process.EnableRaisingEvents = true;
    }

    /// <summary>Starts the thread that reads one stream.</summary>
    /// <param name="reader">The stream.</param>
    /// <param name="kind">The kind of its messages.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void StartReader(StreamReader reader, ProcessMessageKind kind) => new Thread(() => Read(reader, kind)) { IsBackground = true, Name = "Process output" }.Start();

    /// <summary>Reads one stream until all programs that can write to it closed it.</summary>
    /// <param name="reader">The stream, which this method closes.</param>
    /// <param name="kind">The kind of its messages.</param>
    private void Read(StreamReader reader, ProcessMessageKind kind)
    {
        try
        {
            using (reader)
            {
                for (var line = reader.ReadLine(); line is not null; line = reader.ReadLine())
                {
                    PublishLine(new(kind, _processId, line, null));
                }
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
        }

        lock (_gate)
        {
            _openPipes--;
        }

        FinishAfterExit();
        Release();
    }

    /// <summary>Handles the end of the process.</summary>
    /// <param name="sender">The process.</param>
    /// <param name="arguments">The event data.</param>
    private void OnExited(object? sender, EventArgs arguments)
    {
        lock (_gate)
        {
            _exitCode = _process.ExitCode;
            if (!_isEnding)
            {
                _quietTimer = _settings.Clock.CreateTimer(static state => ((ProcessCommandRun)state!).Finish(), this, RemainingTime, Timeout.InfiniteTimeSpan);
            }
        }

        FinishAfterExit();
        Release();
    }

    /// <summary>Delivers a line. The quiet time starts again when the observer is ready.</summary>
    /// <param name="message">The line.</param>
    private void PublishLine(ProcessMessage message)
    {
        lock (_delivery)
        {
            SetDelivering(true);
            Publish(message);
            SetDelivering(false);
        }
    }

    /// <summary>Stops the timer while the observer handles a line, and starts it again after that.</summary>
    /// <param name="isDelivering">Whether the observer handles a line.</param>
    private void SetDelivering(bool isDelivering)
    {
        lock (_gate)
        {
            _isDelivering = isDelivering;
            _ = _quietTimer?.Change(RemainingTime, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Delivers a message, unless the run ended. An observer that throws ends the run.</summary>
    /// <param name="message">The message.</param>
    private void Publish(ProcessMessage message)
    {
        bool isAccepted;
        lock (_delivery)
        {
            isAccepted = Volatile.Read(ref _isEnding) || GuardedDelivery.TryNext(_observer, message);
        }

        if (!isAccepted)
        {
            Dispose();
        }
    }

    /// <summary>Ends the run when the process ended and no more lines can come.</summary>
    private void FinishAfterExit()
    {
        lock (_gate)
        {
            if (_exitCode is null || _openPipes != 0)
            {
                return;
            }
        }

        Finish();
    }

    /// <summary>Reports the exit of the process. The programs that it left running go on.</summary>
    private void Finish()
    {
        if (!TryEnd())
        {
            return;
        }

        _input.Dispose();
        _job.Leave(_limits);
        lock (_delivery)
        {
            if (!_isDisposed && GuardedDelivery.TryNext(_observer, new(ProcessMessageKind.Exited, _processId, null, _exitCode)) && !_isDisposed)
            {
                GuardedDelivery.Completed(_observer);
            }
        }

        Release();
    }

    /// <summary>Ends the processes and reports an error.</summary>
    /// <param name="error">The error.</param>
    private void Fail(Exception error)
    {
        if (!TryEnd())
        {
            return;
        }

        EndProcesses();
        lock (_delivery)
        {
            if (!_isDisposed)
            {
                GuardedDelivery.Error(_observer, error);
            }
        }
    }

    /// <summary>Claims the end of the run. The caller becomes a user of the process.</summary>
    /// <returns><see langword="true"/> for the first caller.</returns>
    private bool TryEnd()
    {
        lock (_gate)
        {
            if (_isEnding)
            {
                return false;
            }

            _isEnding = true;
            _quietTimer?.Dispose();
            _quietTimer = null;
            _ = Interlocked.Increment(ref _users);
            return true;
        }
    }

    /// <summary>Ends the process and, when it is in the job, all processes that it started.</summary>
    private void EndProcesses()
    {
        _input.Dispose();
        if (_isInJob)
        {
            _job.End();
        }
        else
        {
            ProcessTermination.End(_process.SafeHandle);
            _job.Dispose();
        }

        Release();
    }

    /// <summary>Disposes the process after its last use.</summary>
    private void Release()
    {
        if (Interlocked.Decrement(ref _users) == 0)
        {
            _process.Dispose();
        }
    }
}
