// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.JobObjects;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The native functions of <see cref="ProcessJob"/>. Each one returns the Windows error, which is zero after a success.</summary>
internal interface IProcessJobApi
{
    /// <summary>Creates a job without a name that no other process inherits.</summary>
    /// <param name="error">The Windows error.</param>
    /// <returns>The owned handle, which is invalid after a failure.</returns>
    SafeHandle CreateJob(out int error);

    /// <summary>Creates a completion port.</summary>
    /// <param name="error">The Windows error.</param>
    /// <returns>The owned handle, which is invalid after a failure.</returns>
    ProcessJobPort CreatePort(out int error);

    /// <summary>Opens a process with the rights that a job needs.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <param name="error">The Windows error.</param>
    /// <returns>The owned handle, which is invalid after a failure.</returns>
    SafeHandle OpenProcess(int processId, out int error);

    /// <summary>Adds a process to a job.</summary>
    /// <param name="job">The job.</param>
    /// <param name="process">The process.</param>
    /// <returns>The Windows error.</returns>
    int Assign(SafeHandle job, SafeHandle process);

    /// <summary>Ends all processes of a job.</summary>
    /// <param name="job">The job.</param>
    /// <param name="exitCode">The exit code of the processes.</param>
    /// <returns>The Windows error.</returns>
    int Terminate(SafeHandle job, uint exitCode);

    /// <summary>Changes a job.</summary>
    /// <param name="job">The job.</param>
    /// <param name="informationClass">The kind of the information.</param>
    /// <param name="value">The native structure.</param>
    /// <returns>The Windows error.</returns>
    int Set(SafeHandle job, JOBOBJECTINFOCLASS informationClass, ReadOnlySpan<byte> value);

    /// <summary>Reads from a job.</summary>
    /// <param name="job">The job.</param>
    /// <param name="informationClass">The kind of the information.</param>
    /// <param name="value">Receives the native structure.</param>
    /// <returns>The Windows error.</returns>
    int Query(SafeHandle job, JOBOBJECTINFOCLASS informationClass, Span<byte> value);

    /// <summary>Connects a job with a completion port.</summary>
    /// <param name="job">The job.</param>
    /// <param name="key">The key of the messages.</param>
    /// <param name="port">The port.</param>
    /// <returns>The Windows error.</returns>
    int Connect(SafeHandle job, ulong key, ProcessJobPort port);

    /// <summary>Disconnects a job from its completion port, which needs Windows 8.</summary>
    /// <param name="job">The job.</param>
    /// <returns>The Windows error.</returns>
    int Disconnect(SafeHandle job);

    /// <summary>Waits without a time limit for the next message of a completion port.</summary>
    /// <param name="port">The port.</param>
    /// <param name="message">Receives the message.</param>
    /// <returns>The Windows error.</returns>
    int Wait(SafeHandle port, out ProcessJobMessage message);

    /// <summary>Sends a message without a number to a completion port.</summary>
    /// <param name="port">The port.</param>
    /// <param name="key">The key of the message.</param>
    /// <returns>The Windows error.</returns>
    int Post(SafeHandle port, ulong key);
}
