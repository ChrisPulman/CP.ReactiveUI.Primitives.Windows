// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that the input-desktop handle assigns its thread to the previous desktop before it closes the input desktop.</summary>
[NotInParallel]
public sealed class SafeCurrentInputDesktopHandleTests
{
    /// <summary>Defines the synthetic input desktop.</summary>
    private const int InputDesktop = 11;

    /// <summary>Defines the synthetic previous desktop.</summary>
    private const int PreviousDesktop = 22;

    /// <summary>Restores the logger factory of the test process.</summary>
    [After(Test)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RestoreLogging() => TestLogging.UseConsoleLogger();

    /// <summary>Verifies the order of the native calls on the creating thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_OnTheCreatingThread_RestoresThePreviousDesktopFirstAsync()
    {
        var calls = new List<string>();
        using (OverrideOperations(calls, PreviousDesktop, static _ => true))
        {
            var handle = new SafeCurrentInputDesktopHandle();
            handle.Dispose();
            handle.Dispose();
        }

        await Assert.That(string.Join("; ", calls)).IsEqualTo("Set 11; Set 22; Close 11");
    }

    /// <summary>Verifies that another thread closes the handle without changing its own desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_OnAnotherThread_OnlyClosesTheDesktopAsync()
    {
        var calls = new List<string>();
        using (OverrideOperations(calls, PreviousDesktop, static _ => true))
        {
            var handle = new SafeCurrentInputDesktopHandle();
            var thread = new Thread(handle.Dispose);
            thread.Start();
            thread.Join();
        }

        await Assert.That(string.Join("; ", calls)).IsEqualTo("Set 11; Close 11");
    }

    /// <summary>Verifies that nothing is restored when the previous desktop is unknown or the switch failed.</summary>
    /// <param name="previousDesktop">The previous desktop.</param>
    /// <param name="switchResult">The result of the desktop switch.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, true)]
    [Arguments(22, false)]
    public async Task Dispose_WithNothingToRestore_OnlyClosesTheDesktopAsync(int previousDesktop, bool switchResult)
    {
        var calls = new List<string>();
        using (OverrideOperations(calls, previousDesktop, _ => switchResult))
        {
            using var handle = new SafeCurrentInputDesktopHandle();
        }

        await Assert.That(string.Join("; ", calls)).IsEqualTo("Set 11; Close 11");
    }

    /// <summary>Verifies that a failed restore is logged and the desktop is still closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhenTheRestoreFails_LogsAndClosesTheDesktopAsync()
    {
        var calls = new List<string>();
        var entries = new List<LoggedEntry>();
        using var factory = new RecordingLoggerFactory(entries.Add);
        WindowsLogging.LoggerFactory = factory;
        using (OverrideOperations(calls, PreviousDesktop, static desktop => desktop == new IntPtr(InputDesktop)))
        {
            using var handle = new SafeCurrentInputDesktopHandle();
        }

        await Assert.That(string.Join("; ", calls)).IsEqualTo("Set 11; Set 22; Close 11");
        var failure = entries.Find(static entry => entry.Exception is not null);
        await Assert.That(failure.Message).IsEqualTo("SetThreadDesktop couldn't switch to desktop 22");
        await Assert.That(failure.Exception).IsTypeOf<Win32Exception>();
    }

#if NET
    /// <summary>Verifies that the logged error is the one of the failed call, also when the logger changes the last error.</summary>
    /// <param name="inputDesktop">The input desktop, or zero when it cannot be opened.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(11)]
    public async Task Constructor_WhenACallFails_LogsTheErrorOfThatCallAsync(int inputDesktop)
    {
        const int AccessDenied = 5;
        var entries = new List<LoggedEntry>();
        using var factory = new RecordingLoggerFactory(entry =>
        {
            Marshal.SetLastPInvokeError(Zero);
            entries.Add(entry);
        });
        WindowsLogging.LoggerFactory = factory;
        using (SafeCurrentInputDesktopHandle.OverrideDefaultOperationsForTesting(
            () =>
            {
                Marshal.SetLastPInvokeError(AccessDenied);
                return new(inputDesktop);
            },
            static _ =>
            {
                Marshal.SetLastPInvokeError(AccessDenied);
                return false;
            },
            static _ => true))
        {
            using var handle = new SafeCurrentInputDesktopHandle();
        }

        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(((Win32Exception)entries[0].Exception).NativeErrorCode).IsEqualTo(AccessDenied);
    }
#endif

    /// <summary>Replaces the desktop operations with operations which record their calls.</summary>
    /// <param name="calls">Receives the calls.</param>
    /// <param name="previousDesktop">The desktop of the thread before the switch.</param>
    /// <param name="setThreadDesktop">Gives the result of a desktop switch.</param>
    /// <returns>A scope that restores the operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable OverrideOperations(List<string> calls, int previousDesktop, Func<IntPtr, bool> setThreadDesktop) =>
        SafeCurrentInputDesktopHandle.OverrideDefaultOperationsForTesting(
            static () => new(InputDesktop),
            () => new(previousDesktop),
            desktop =>
            {
                calls.Add($"Set {desktop}");
                return setThreadDesktop(desktop);
            },
            desktop =>
            {
                calls.Add($"Close {desktop}");
                return true;
            });
}
