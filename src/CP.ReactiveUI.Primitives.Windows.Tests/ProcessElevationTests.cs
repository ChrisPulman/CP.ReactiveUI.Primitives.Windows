// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Security.Principal;
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using Microsoft.Win32.SafeHandles;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the rights of processes are read from their tokens, and that a restart asks for the rights of an administrator.</summary>
public sealed class ProcessElevationTests
{
    /// <summary>The error of a denied access.</summary>
    private const int AccessDenied = 5;

    /// <summary>Verifies the rights of this process are those of its account.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_ThisProcess_MatchesPrincipalAsync()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var isAdministrator = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        var state = ProcessElevation.Capture();

        await Assert.That(state.IsElevated).IsEqualTo(isAdministrator);
        await Assert.That(ProcessElevation.IsElevated).IsEqualTo(isAdministrator);
        await Assert.That(state.IntegrityLevel >= ProcessIntegrityLevel.High).IsEqualTo(isAdministrator);
        await Assert.That(state.Kind).IsNotEqualTo(ProcessElevationKind.None);
    }

    /// <summary>Verifies a started process has the rights of this process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_ChildProcess_HasSameRightsAsync()
    {
        using var child = ProcessTestChild.Start();

        await Assert.That(ProcessElevation.Capture(child.Id)).IsEqualTo(ProcessElevation.Capture());
    }

    /// <summary>Verifies an identifier without a process is an error.</summary>
    /// <param name="processId">The identifier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task Capture_NoProcess_ThrowsAsync(int processId)
    {
        const int InvalidParameter = 87;
        var failure = await Assert.That(() => ProcessElevation.Capture(processId)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidParameter);
    }

    /// <summary>Verifies a handle that is no process is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_InvalidHandle_ThrowsAsync()
    {
        const int InvalidHandle = 6;
        using SafeProcessHandle process = new(new(0x7FFF_FFF0), ownsHandle: false);
        var failure = await Assert.That(() => ProcessElevation.Read(process)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidHandle);
    }

    /// <summary>Verifies the system process, whose token is closed to other accounts, gives its rights or an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_SystemProcess_ReadsOrThrowsAsync()
    {
        const int SystemProcessId = 4;
        const int InvalidParameter = 87;
        var (state, error) = CaptureOrError(SystemProcessId);

        await Assert.That(error is null ? state.IntegrityLevel == ProcessIntegrityLevel.System : error is AccessDenied or InvalidParameter).IsTrue();
    }

    /// <summary>Verifies each kind and each level, also levels between two names.</summary>
    /// <param name="elevation">The native elevation.</param>
    /// <param name="kind">The native kind.</param>
    /// <param name="level">The native level.</param>
    /// <param name="expected">The expected level.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, 0, ProcessIntegrityLevel.Untrusted)]
    [Arguments(0, 1, 0x0FFF, ProcessIntegrityLevel.Untrusted)]
    [Arguments(0, 1, 0x1000, ProcessIntegrityLevel.Low)]
    [Arguments(0, 1, 0x2000, ProcessIntegrityLevel.Medium)]
    [Arguments(0, 3, 0x2010, ProcessIntegrityLevel.Medium)]
    [Arguments(0, 3, 0x2100, ProcessIntegrityLevel.MediumPlus)]
    [Arguments(1, 2, 0x3000, ProcessIntegrityLevel.High)]
    [Arguments(1, 1, 0x4000, ProcessIntegrityLevel.System)]
    [Arguments(1, 1, 0x5000, ProcessIntegrityLevel.Protected)]
    [Arguments(1, 1, 0x7000, ProcessIntegrityLevel.Protected)]
    public async Task Capture_NativeValues_AreConvertedAsync(int elevation, int kind, int level, ProcessIntegrityLevel expected)
    {
        FakeTokenInformation token = new(elevation, kind, level);
        using var operations = token.Override();

        await Assert.That(ProcessElevation.Capture()).IsEqualTo(new(elevation == 1, (ProcessElevationKind)kind, expected));
        await Assert.That(token.Reads).IsEquivalentTo(
            [TokenInformationClasses.TokenElevation, TokenInformationClasses.TokenElevationType, TokenInformationClasses.TokenIntegrityLevel]);
    }

    /// <summary>Verifies the failure of each native call is an error.</summary>
    /// <param name="failing">The value that Windows does not give.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(18)]
    [Arguments(20)]
    [Arguments(25)]
    public async Task Capture_NativeFailure_ThrowsAsync(int failing)
    {
        FakeTokenInformation token = new(One, One, One) { Failing = (TokenInformationClasses)failing };
        using var operations = token.Override();

        await Assert.That(static () => ProcessElevation.Capture()).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(token.Reads[token.Reads.Count - 1]).IsEqualTo(token.Failing!.Value);
    }

    /// <summary>Verifies the handles of the process and of its token are closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_ManyTimes_ClosesHandlesAsync()
    {
        const int Captures = 4000;
        using var process = Process.GetCurrentProcess();
        var before = process.HandleCount;
        for (var capture = 0; capture < Captures; capture++)
        {
            _ = ProcessElevation.Capture();
        }

        process.Refresh();

        // Other tests can open some handles at the same time.
        await Assert.That(process.HandleCount - before).IsLessThan(Captures / Two);
    }

    /// <summary>Verifies a restart starts the file of this process with the verb and the quoted arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryRestart_Accepted_StartsThisProgramAsync()
    {
        FakeShellLaunchApi api = new();
        using var functions = ShellLauncher.OverrideApiForTesting(api);
        using var process = Process.GetCurrentProcess();
        var isStarted = ProcessElevation.TryRestart("--install", "a b");

        await Assert.That(isStarted).IsTrue();
        await Assert.That(api.Requests.Count).IsEqualTo(One);
        await Assert.That(api.Requests[Zero].Verb).IsEqualTo("runas");
        await Assert.That(api.Requests[Zero].Target).IsEqualTo(process.MainModule!.FileName);
        await Assert.That(api.Requests[Zero].Arguments).IsEqualTo("--install \"a b\"");
    }

    /// <summary>Verifies a refused start gives false, and that another failure is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryRestart_NotStarted_ReturnsFalseOrThrowsAsync()
    {
        const int Cancelled = 1223;
        FakeShellLaunchApi api = new() { Outcome = new(IsStarted: false, Cancelled, ProcessId: 0) };
        using var functions = ShellLauncher.OverrideApiForTesting(api);
        await Assert.That(ProcessElevation.TryRestart()).IsFalse();

        api.Outcome = new(IsStarted: false, AccessDenied, ProcessId: 0);
        var failure = await Assert.That(static () => ProcessElevation.TryRestart()).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
        await Assert.That(static () => ProcessElevation.TryRestart(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Reads the rights of a process.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The rights, or the error.</returns>
    private static (ProcessElevationState State, int? Error) CaptureOrError(int processId)
    {
        try
        {
            return (ProcessElevation.Capture(processId), null);
        }
        catch (NativeWin32Exception exception)
        {
            return (default, exception.NativeErrorCode);
        }
    }

    /// <summary>Answers questions about a token.</summary>
    /// <param name="elevation">The elevation.</param>
    /// <param name="kind">The kind of the elevation.</param>
    /// <param name="level">The integrity level.</param>
    private sealed class FakeTokenInformation(int elevation, int kind, int level)
    {
        /// <summary>Gets the value that fails.</summary>
        internal TokenInformationClasses? Failing { get; init; }

        /// <summary>Gets the values that were read.</summary>
        internal List<TokenInformationClasses> Reads { get; } = [];

        /// <summary>Replaces the native function.</summary>
        /// <returns>A scope that restores the native function.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IDisposable Override() => Advapi32Api.OverrideOperationsForTesting(
            static (IntPtr _, out IntPtr text) =>
            {
                text = IntPtr.Zero;
                return false;
            },
            static (_, _, _, _, _) => 0,
            static (IntPtr _, string _, RegistryOpenOptions _, RegistryKeySecurityAccessRights _, out SafeRegistryHandle key) =>
            {
                key = new(IntPtr.Zero, ownsHandle: false);
                return 0;
            },
            Read);

        /// <summary>Writes one value.</summary>
        /// <param name="token">The token.</param>
        /// <param name="informationClass">The kind of the value.</param>
        /// <param name="information">The memory for the value.</param>
        /// <param name="length">The size of the memory.</param>
        /// <param name="returnLength">The size of the value.</param>
        /// <returns>Whether the value was written.</returns>
        private bool Read(IntPtr token, TokenInformationClasses informationClass, IntPtr information, int length, out int returnLength)
        {
            Reads.Add(informationClass);
            returnLength = length;
            if (informationClass == Failing)
            {
                return false;
            }

            if (informationClass != TokenInformationClasses.TokenIntegrityLevel)
            {
                Marshal.WriteInt32(information, informationClass == TokenInformationClasses.TokenElevation ? elevation : kind);
                return true;
            }

            SecurityIdentifier label = new($"S-1-16-{level}");
            var bytes = new byte[label.BinaryLength];
            label.GetBinaryForm(bytes, 0);
            var identifier = IntPtr.Add(information, IntPtr.Size * Two);
            Marshal.WriteIntPtr(information, identifier);
            Marshal.Copy(bytes, 0, identifier, bytes.Length);
            return true;
        }
    }
}
