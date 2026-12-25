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

/// <summary>Records the calls of a job and sends messages that a test chooses.</summary>
internal sealed class FakeProcessJobApi : IProcessJobApi, IDisposable
{
    /// <summary>The Windows error of all failures.</summary>
    internal const int Failure = 5;

    /// <summary>The messages of all completion ports with the Windows error of the wait. The queue synchronizes the threads.</summary>
    private readonly Queue<(int Error, ProcessJobMessage Message)> _messages = new();

    /// <summary>Gets the calls that fail, by their name.</summary>
    internal HashSet<string> Failing { get; } = [];

    /// <summary>Gets the calls that connect and disconnect the job.</summary>
    internal List<string> Connections { get; } = [];

    /// <summary>Gets the completion ports.</summary>
    internal List<ProcessJobPort> Ports { get; } = [];

    /// <summary>Gets the processes that the job opened.</summary>
    internal List<int> OpenedProcesses { get; } = [];

    /// <summary>Gets the changes of the job.</summary>
    internal List<(JOBOBJECTINFOCLASS InformationClass, byte[] Value)> Changes { get; } = [];

    /// <summary>Gets the job.</summary>
    internal CallbackHandle Job { get; } = new();

    /// <summary>Gets or sets the answer to a query. It writes the value and returns the Windows error.</summary>
    internal Func<byte[], int> Answer { get; set; } = static _ => 0;

    /// <summary>Gets or sets a callback for each change of the job.</summary>
    internal Action Changing { get; set; } = static () => { };

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Job.Dispose();

    /// <inheritdoc />
    public SafeHandle CreateJob(out int error)
    {
        error = GetError(nameof(CreateJob));
        return Job;
    }

    /// <inheritdoc />
    public ProcessJobPort CreatePort(out int error)
    {
        error = GetError(nameof(CreatePort));
        Ports.Add(new(new(Ports.Count + 1), ownsHandle: false));
        return Ports[Ports.Count - 1];
    }

    /// <inheritdoc />
    public SafeHandle OpenProcess(int processId, out int error)
    {
        error = GetError(nameof(OpenProcess));
        OpenedProcesses.Add(processId);
        return new SafeProcessHandle(new(processId), ownsHandle: false);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Assign(SafeHandle job, SafeHandle process) => GetError(nameof(Assign));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Terminate(SafeHandle job, uint exitCode) => GetError(nameof(Terminate));

    /// <inheritdoc />
    public int Set(SafeHandle job, JOBOBJECTINFOCLASS informationClass, ReadOnlySpan<byte> value)
    {
        Changing();
        Changes.Add((informationClass, value.ToArray()));
        return GetError(informationClass.ToString());
    }

    /// <inheritdoc />
    public int Query(SafeHandle job, JOBOBJECTINFOCLASS informationClass, Span<byte> value)
    {
        var bytes = new byte[value.Length];
        var error = Answer(bytes);
        bytes.CopyTo(value);
        return error == 0 ? GetError(informationClass.ToString()) : error;
    }

    /// <inheritdoc />
    public int Connect(SafeHandle job, ulong key, ProcessJobPort port)
    {
        Connections.Add($"{nameof(Connect)} {Ports.IndexOf(port)} {key}");
        return GetError(nameof(Connect));
    }

    /// <inheritdoc />
    public int Disconnect(SafeHandle job)
    {
        Connections.Add(nameof(Disconnect));
        return GetError(nameof(Disconnect));
    }

    /// <inheritdoc />
    public int Wait(SafeHandle port, out ProcessJobMessage message)
    {
        lock (_messages)
        {
            while (_messages.Count == 0)
            {
                _ = Monitor.Wait(_messages);
            }

            (var error, message) = _messages.Dequeue();
            return error;
        }
    }

    /// <inheritdoc />
    public int Post(SafeHandle port, ulong key)
    {
        Enqueue(0, new(key, 0, 0));
        return 0;
    }

    /// <summary>Sends a message of the job.</summary>
    /// <param name="number">The number of the message.</param>
    /// <param name="processId">The process identifier.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Send(uint number, int processId) => Enqueue(0, new(ProcessJobEventPump.JobKey, number, processId));

    /// <summary>Lets the next wait fail.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void FailWait() => Enqueue(Failure, default);

    /// <summary>Lets a wait return.</summary>
    /// <param name="error">The Windows error.</param>
    /// <param name="message">The message.</param>
    private void Enqueue(int error, ProcessJobMessage message)
    {
        lock (_messages)
        {
            _messages.Enqueue((error, message));
            Monitor.PulseAll(_messages);
        }
    }

    /// <summary>Gets the Windows error of a call.</summary>
    /// <param name="name">The name of the call.</param>
    /// <returns>The error, or zero.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetError(string name) => Failing.Contains(name) ? Failure : 0;

    /// <summary>A handle that calls a test while it is closed.</summary>
    internal sealed class CallbackHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="CallbackHandle"/> class.</summary>
        internal CallbackHandle()
            : base(ownsHandle: true) => SetHandle(new(1));

        /// <summary>Gets or sets the callback.</summary>
        internal Action Closing { get; set; } = static () => { };

        /// <inheritdoc />
        protected override bool ReleaseHandle()
        {
            Closing();
            return true;
        }
    }
}
