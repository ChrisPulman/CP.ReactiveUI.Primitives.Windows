// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies process commands on a child process that each test starts and ends.</summary>
public sealed class ProcessTargetTests
{
    /// <summary>The Windows error for a process that cannot be opened.</summary>
    private const int InvalidParameter = 87;

    /// <summary>Verifies priority and affinity apply to the selected process and return its target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WithPriorityAndAffinity_ChildProcess_ChangesSchedulingAsync()
    {
        using var child = new ChildProcess();
        var allowed = child.Process.ProcessorAffinity.ToInt64();
        var firstProcessor = new IntPtr(allowed & unchecked(-allowed));
        var target = ProcessTarget.ForId(child.Process.Id);
        var result = target.WithPriority(ProcessPriorityClass.BelowNormal).WithAffinity(firstProcessor);
        child.Process.Refresh();

        await Assert.That(result).IsSameReferenceAs(target);
        await Assert.That(child.Process.PriorityClass).IsEqualTo(ProcessPriorityClass.BelowNormal);
        await Assert.That(child.Process.ProcessorAffinity).IsEqualTo(firstProcessor);
        await Assert.That(() => target.WithAffinity(IntPtr.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies a process without a window receives no close request, and termination ends it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Terminate_ChildProcess_EndsProcessAsync()
    {
        using var child = new ChildProcess();
        var target = ProcessTarget.ForId(child.Process.Id);

        await Assert.That(target.CloseMainWindow()).IsFalse();
        await Assert.That(child.Process.HasExited).IsFalse();
        target.Terminate();
        await Assert.That(child.WaitForExit()).IsTrue();
    }

    /// <summary>Verifies no command reaches a process that reuses the identifier of the selected one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Commands_ReusedIdentifier_LeaveProcessAloneAsync()
    {
        using var child = new ChildProcess();
        var target = new ProcessTarget(child.Process.Id, child.Process.StartTime.ToUniversalTime().AddSeconds(-1));

        await Assert.That(target.Terminate).Throws<InvalidOperationException>();
        await Assert.That(() => target.CloseMainWindow()).Throws<InvalidOperationException>();
        await Assert.That(() => target.WithPriority(ProcessPriorityClass.Idle)).Throws<InvalidOperationException>();
        await Assert.That(child.Process.HasExited).IsFalse();
        await Assert.That(child.Process.PriorityClass).IsNotEqualTo(ProcessPriorityClass.Idle);
    }

    /// <summary>Verifies the Windows error is reported for the idle process, which no program can open.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Commands_IdleProcess_ReportsWindowsErrorAsync()
    {
        var target = new ProcessTarget(0, default);
        var command = await Assert.That(target.Terminate).Throws<NativeWin32Exception>();
        var handle = await Assert.That(static () => ProcessQueryHandle.Open(0)).Throws<NativeWin32Exception>();

        await Assert.That(command.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(handle.NativeErrorCode).IsEqualTo(InvalidParameter);
    }

    /// <summary>Runs a command interpreter that waits for input without a window.</summary>
    private sealed class ChildProcess : IDisposable
    {
        /// <summary>The longest wait for the process to exit, in milliseconds.</summary>
        private const int ExitTimeoutMilliseconds = 30_000;

        /// <summary>Initializes a new instance of the <see cref="ChildProcess"/> class.</summary>
        internal ChildProcess() => Process = Process.Start(new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        });

        /// <summary>Gets the process.</summary>
        internal Process Process { get; }

        /// <summary>Ends the process when a test did not.</summary>
        public void Dispose()
        {
            if (!Process.HasExited)
            {
                Process.Kill();
                _ = WaitForExit();
            }

            Process.Dispose();
        }

        /// <summary>Waits for the process to exit.</summary>
        /// <returns>Whether it exited in time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool WaitForExit() => Process.WaitForExit(ExitTimeoutMilliseconds);
    }
}
