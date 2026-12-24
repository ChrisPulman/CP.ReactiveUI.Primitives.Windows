// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies Restart Manager callbacks, buffer limits, retries, session joining, and cancellation.</summary>
public sealed class RestartManagerSessionTests
{
    /// <summary>Defines the Win32 result for a successful call.</summary>
    private const int Success = 0;

    /// <summary>Defines the Win32 result for a denied call.</summary>
    private const int AccessDenied = 5;

    /// <summary>Defines the Win32 result for a buffer that is too small.</summary>
    private const int ErrorMoreData = 234;

    /// <summary>Defines a synthetic session handle.</summary>
    private const int SessionHandle = 61;

    /// <summary>Defines a synthetic session key.</summary>
    private const string SessionKey = "0123456789abcdef0123456789abcdef";

    /// <summary>Defines the reserved flags passed to a restart.</summary>
    private const int RestartFlags = 3;

    /// <summary>Verifies the callback thunk stays valid while the native call runs.</summary>
    /// <param name="restart">Whether to test the restart call instead of the shutdown call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StatusCallback_CollectionDuringNativeCall_KeepsCallbackAliveAsync(bool restart)
    {
        List<uint> values = [];
        var result = RunWithOperations(
            restart,
            static status =>
            {
                var nativeCallback = TrackNativeCallback(status);
                AllocationPressure.CollectUnreachableObjects();
                if (!nativeCallback.IsAlive)
                {
                    return AccessDenied;
                }

                InvokeStatus(status, Ten);
                return Success;
            },
            values.Add);

        await Assert.That(result).IsEqualTo(Success);
        await Assert.That(values.Count).IsEqualTo(1);
        await Assert.That(values[0]).IsEqualTo((uint)Ten);
    }

    /// <summary>Verifies a callback failure does not reach the native caller and is thrown when the call returns.</summary>
    /// <param name="restart">Whether to test the restart call instead of the shutdown call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StatusCallback_ThrowingThroughNativePointer_IsDeferredAsync(bool restart)
    {
        var calls = 0;
        var nativeCallReturned = false;
        InvalidOperationException failure = new(nameof(StatusCallback_ThrowingThroughNativePointer_IsDeferredAsync));
        RmStatusCallback callback = _ =>
        {
            calls++;
            throw failure;
        };

        var thrown = await Assert.That(() => RunWithOperations(
            restart,
            status =>
            {
                InvokeStatus(status, Ten);
                InvokeStatus(status, Twelve);
                nativeCallReturned = true;
                return AccessDenied;
            },
            callback)).Throws<InvalidOperationException>();

        await Assert.That(ReferenceEquals(thrown, failure)).IsTrue();
        await Assert.That(nativeCallReturned).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Verifies the native calls receive their arguments, and a null pointer without a callback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShutdownAndRestart_WithoutCallback_PassNullPointerAsync()
    {
        List<string> calls = [];
        RestartManagerNativeOperations operations = new()
        {
            Shutdown = (session, flags, status) =>
            {
                calls.Add($"{session}:{flags}:{status}");
                return Success;
            },
            Restart = (session, flags, status) =>
            {
                calls.Add($"{session}:{flags}:{status}");
                return AccessDenied;
            },
        };

        using var scope = RestartManagerApi.OverrideNativeOperationsForTesting(operations);
        var shutdownResult = RestartManagerApi.RmShutdown(SessionHandle, RmShutdownType.RmForceShutdown, null);
        var restartResult = RestartManagerApi.RmRestart(SessionHandle, RestartFlags, null);

        await Assert.That(shutdownResult).IsEqualTo(Success);
        await Assert.That(restartResult).IsEqualTo(AccessDenied);
        await Assert.That(string.Join(",", calls)).IsEqualTo($"{SessionHandle}:{RmShutdownType.RmForceShutdown}:0,{SessionHandle}:{RestartFlags}:0");
        await Assert.That(static () => RestartManagerApi.OverrideNativeOperationsForTesting(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the list call never offers more records than its array can hold.</summary>
    /// <param name="count">The requested record count.</param>
    /// <param name="length">The array length, or a negative value for no array.</param>
    /// <param name="expected">The record count that the native function receives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(5U, 2, 2U)]
    [Arguments(5U, -1, 0U)]
    [Arguments(1U, 2, 1U)]
    [Arguments(0U, 0, 0U)]
    public async Task RmGetList_LimitsCountToArrayLengthAsync(uint count, int length, uint expected)
    {
        var receivedCount = uint.MaxValue;
        var receivedArray = Array.Empty<RmProcessInfo>();
        RestartManagerNativeOperations operations = new()
        {
            GetList = (int _, out uint needed, ref uint available, RmProcessInfo[] applications, out RmRebootReason reasons) =>
            {
                receivedCount = available;
                receivedArray = applications;
                needed = Twelve;
                reasons = RmRebootReason.RmRebootReasonDetectedSelf;
                return ErrorMoreData;
            },
        };
        var affected = length < 0 ? null : new RmProcessInfo[length];

        using var scope = RestartManagerApi.OverrideNativeOperationsForTesting(operations);
        var result = RestartManagerApi.RmGetList(SessionHandle, out var neededCount, ref count, affected, out var rebootReasons);

        await Assert.That(result).IsEqualTo(ErrorMoreData);
        await Assert.That(receivedCount).IsEqualTo(expected);
        await Assert.That(ReferenceEquals(receivedArray, affected)).IsTrue();
        await Assert.That(neededCount).IsEqualTo((uint)Twelve);
        await Assert.That(rebootReasons).IsEqualTo(RmRebootReason.RmRebootReasonDetectedSelf);
    }

    /// <summary>Verifies a resource count above its array length is rejected before the native call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RmRegisterResources_CountAboveArrayLength_ThrowsAsync()
    {
        const uint Excessive = 2U;
        var calls = 0;
        RestartManagerNativeOperations operations = new() { RegisterResources = (_, _, _, _, _, _, _) => RecordCall(AccessDenied) };
        string[] names = ["name"];
        RmUniqueProcess[] processes = [new(Ten, default)];

        using var scope = RestartManagerApi.OverrideNativeOperationsForTesting(operations);
        await Assert.That(() => RestartManagerApi.RmRegisterResources(SessionHandle, Excessive, names, 0U, null, 0U, null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => RestartManagerApi.RmRegisterResources(SessionHandle, 0U, null, Excessive, processes, 0U, null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => RestartManagerApi.RmRegisterResources(SessionHandle, 0U, null, 0U, null, 1U, null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(calls).IsEqualTo(0);

        await Assert.That(RestartManagerApi.RmRegisterResources(SessionHandle, 1U, names, 1U, processes, 1U, names)).IsEqualTo(AccessDenied);
        await Assert.That(calls).IsEqualTo(1);

        int RecordCall(int result)
        {
            calls++;
            return result;
        }
    }

    /// <summary>Verifies the library is loaded from the Windows system directory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LibraryPath_IsInSystemDirectoryAsync()
    {
        await Assert.That(Path.GetFileName(RestartManagerApi.LibraryPath)).IsEqualTo("rstrtmgr.dll");
        await Assert.That(Path.GetDirectoryName(RestartManagerApi.LibraryPath)).IsEqualTo(Environment.SystemDirectory);
    }

    /// <summary>Verifies the raw join and cancel calls forward their arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RmJoinSessionAndRmCancelCurrentTask_ForwardArgumentsAsync()
    {
        string joinedKey = null;
        var cancelledSession = 0;
        RestartManagerNativeOperations operations = new()
        {
            JoinSession = (out int handle, string key) =>
            {
                joinedKey = key;
                handle = SessionHandle;
                return Success;
            },
            CancelCurrentTask = session =>
            {
                cancelledSession = session;
                return AccessDenied;
            },
        };

        using var scope = RestartManagerApi.OverrideNativeOperationsForTesting(operations);
        var joinResult = RestartManagerApi.RmJoinSession(out var sessionHandle, SessionKey);
        var cancelResult = RestartManagerApi.RmCancelCurrentTask(sessionHandle);
        var sessionJoinResult = NativeRestartManagerSessionApi.Instance.JoinSession(out var joinedSession, SessionKey);
        var sessionCancelResult = NativeRestartManagerSessionApi.Instance.CancelCurrentTask(joinedSession);

        await Assert.That(joinResult).IsEqualTo(Success);
        await Assert.That(sessionHandle).IsEqualTo(SessionHandle);
        await Assert.That(joinedKey).IsEqualTo(SessionKey);
        await Assert.That(cancelResult).IsEqualTo(AccessDenied);
        await Assert.That(cancelledSession).IsEqualTo(SessionHandle);
        await Assert.That(sessionJoinResult).IsEqualTo(Success);
        await Assert.That(joinedSession).IsEqualTo(SessionHandle);
        await Assert.That(sessionCancelResult).IsEqualTo(AccessDenied);
        await Assert.That(static () => RestartManagerApi.RmJoinSession(out _, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a list that grows between the calls is read again with a larger buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProcessesUsingResources_ListGrows_RetriesAsync()
    {
        const int ExpectedProcesses = 2;
        const int ExpectedCalls = 4;
        SessionApi api = new() { GrowUntilCall = ExpectedCalls - 1 };
        using var session = RestartManager.CreateSession(api);

        var processes = session.GetProcessesUsingResources();

        await Assert.That(processes.Count).IsEqualTo(api.LastCapacity);
        await Assert.That(processes.Count).IsGreaterThanOrEqualTo(ExpectedProcesses);
        await Assert.That(api.ListCalls).IsEqualTo(ExpectedCalls);
        await Assert.That(new RestartManager(SessionHandle, SessionKey, new SessionApi { GrowUntilCall = ExpectedCalls }).GetRebootReason()).IsEqualTo(RmRebootReason.RmRebootReasonDetectedSelf);
    }

    /// <summary>Verifies a list that never fits stops with the native error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProcessesUsingResources_ListKeepsGrowing_ThrowsAfterBoundedAttemptsAsync()
    {
        const int ExpectedCalls = 9;
        SessionApi api = new() { GrowUntilCall = int.MaxValue };
        using var session = RestartManager.CreateSession(api);

        var thrown = await Assert.That(session.GetProcessesUsingResources).Throws<Win32Exception>();

        await Assert.That(thrown.NativeErrorCode).IsEqualTo(ErrorMoreData);
        await Assert.That(api.ListCalls).IsEqualTo(ExpectedCalls);
    }

    /// <summary>Verifies a failing progress callback is thrown after the native call instead of inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShutdownAndRestart_ThrowingProgress_ThrowAfterNativeCallAsync()
    {
        SessionApi api = new();
        using var session = RestartManager.CreateSession(api);
        InvalidOperationException failure = new(nameof(ShutdownAndRestart_ThrowingProgress_ThrowAfterNativeCallAsync));
        Action<uint> progress = _ => throw failure;

        var shutdownFailure = await Assert.That(() => session.Shutdown(progress)).Throws<InvalidOperationException>();
        var restartFailure = await Assert.That(() => session.Restart(progress)).Throws<InvalidOperationException>();

        await Assert.That(ReferenceEquals(shutdownFailure, failure)).IsTrue();
        await Assert.That(ReferenceEquals(restartFailure, failure)).IsTrue();
        await Assert.That(api.CallbackFailures).IsEqualTo(0);
        await Assert.That(api.CallbackCalls).IsEqualTo(Two + Two);
    }

    /// <summary>Verifies an observer that throws receives its failure as an error notification.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveProgress_ThrowingObserver_ReceivesErrorAsync()
    {
        SessionApi api = new();
        using var session = RestartManager.CreateSession(api);
        ThrowingObserver shutdownObserver = new();
        ThrowingObserver restartObserver = new();

        using var shutdownSubscription = session.ObserveShutdownProgress().Subscribe(shutdownObserver);
        using var restartSubscription = session.ObserveRestartProgress().Subscribe(restartObserver);

        await Assert.That(api.CallbackFailures).IsEqualTo(0);
        await Assert.That(shutdownObserver.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(restartObserver.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(shutdownObserver.Completed).IsFalse();
        await Assert.That(restartObserver.Completed).IsFalse();
    }

    /// <summary>Verifies a session is joined by key and ended when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task JoinSession_UsesKeyAndEndsSessionAsync()
    {
        SessionApi api = new();
        var session = RestartManager.JoinSession(api, SessionKey);

        await Assert.That(session.SessionKey).IsEqualTo(SessionKey);
        await Assert.That(api.JoinedKey).IsEqualTo(SessionKey);
        session.Dispose();

        await Assert.That(api.EndedSession).IsEqualTo(SessionHandle);
        await Assert.That(static () => RestartManager.JoinSession(null)).Throws<ArgumentException>();
        await Assert.That(static () => RestartManager.JoinSession(string.Empty)).Throws<ArgumentException>();
        await Assert.That(static () => RestartManager.JoinSession(null, SessionKey)).Throws<ArgumentNullException>();
        var thrown = await Assert.That(static () => RestartManager.JoinSession(new SessionApi { Result = AccessDenied }, SessionKey)).Throws<Win32Exception>();
        await Assert.That(thrown.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies the running task of a session can be cancelled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancelCurrentTask_ForwardsSessionAndReportsFailureAsync()
    {
        SessionApi api = new();
        var session = RestartManager.CreateSession(api);
        using RestartManager failing = new(SessionHandle, SessionKey, new SessionApi { Result = AccessDenied });

        session.CancelCurrentTask();
        await Assert.That(api.CancelledSession).IsEqualTo(SessionHandle);
        var thrown = await Assert.That(failing.CancelCurrentTask).Throws<Win32Exception>();
        await Assert.That(thrown.NativeErrorCode).IsEqualTo(AccessDenied);
        session.Dispose();

        await Assert.That(session.CancelCurrentTask).Throws<ObjectDisposedException>();
    }

    /// <summary>Runs a shutdown or restart with one replaced native function.</summary>
    /// <param name="restart">Whether to run the restart call.</param>
    /// <param name="native">The replacement native function, which receives the status callback pointer.</param>
    /// <param name="callback">The status callback.</param>
    /// <returns>The native result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunWithOperations(bool restart, Func<IntPtr, int> native, RmStatusCallback callback)
    {
        RestartManagerNativeOperations operations = new() { Shutdown = (_, _, status) => native(status), Restart = (_, _, status) => native(status) };
        using var scope = RestartManagerApi.OverrideNativeOperationsForTesting(operations);
        return restart
            ? RestartManagerApi.RmRestart(SessionHandle, 0, callback)
            : RestartManagerApi.RmShutdown(SessionHandle, RmShutdownType.RmForceShutdown, callback);
    }

    /// <summary>Gets a weak reference to the delegate behind a native callback pointer.</summary>
    /// <param name="status">The callback pointer.</param>
    /// <returns>The weak reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference TrackNativeCallback(IntPtr status) =>
        new(Marshal.GetDelegateForFunctionPointer<RmStatusCallback>(status));

    /// <summary>Invokes a status callback through its native pointer.</summary>
    /// <param name="status">The callback pointer.</param>
    /// <param name="value">The reported value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void InvokeStatus(IntPtr status, uint value) =>
        ((delegate* unmanaged[Stdcall]<uint, void>)(void*)status)(value);

    /// <summary>Observes progress and fails on every value.</summary>
    private sealed class ThrowingObserver : IObserver<uint>
    {
        /// <summary>Gets the terminal error.</summary>
        public Exception Error { get; private set; }

        /// <summary>Gets a value indicating whether the sequence completed.</summary>
        public bool Completed { get; private set; }

        /// <inheritdoc/>
        public void OnCompleted() => Completed = true;

        /// <inheritdoc/>
        public void OnError(Exception error) => Error = error;

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">Always thrown.</exception>
        public void OnNext(uint value) => throw new InvalidOperationException(nameof(OnNext));
    }

    /// <summary>Provides a scripted Restart Manager session.</summary>
    private sealed class SessionApi : IRestartManagerSessionApi
    {
        /// <summary>Gets the result of the join and cancel calls.</summary>
        public int Result { get; init; }

        /// <summary>Gets the number of list calls that report one more process than they return.</summary>
        public int GrowUntilCall { get; init; }

        /// <summary>Gets the number of list calls.</summary>
        public int ListCalls { get; private set; }

        /// <summary>Gets the record capacity of the last list call.</summary>
        public int LastCapacity { get; private set; }

        /// <summary>Gets the number of status callback calls.</summary>
        public int CallbackCalls { get; private set; }

        /// <summary>Gets the number of status callbacks that threw into this caller.</summary>
        public int CallbackFailures { get; private set; }

        /// <summary>Gets the key of the joined session.</summary>
        public string JoinedKey { get; private set; }

        /// <summary>Gets the handle of the ended session.</summary>
        public int EndedSession { get; private set; }

        /// <summary>Gets the handle of the session whose task was cancelled.</summary>
        public int CancelledSession { get; private set; }

        /// <inheritdoc/>
        public int StartSession(out int sessionHandle, int sessionFlags, StringBuilder sessionKey)
        {
            sessionHandle = SessionHandle;
            _ = sessionKey.Append(SessionKey);
            return Success;
        }

        /// <inheritdoc/>
        public int JoinSession(out int sessionHandle, string sessionKey)
        {
            JoinedKey = sessionKey;
            sessionHandle = SessionHandle;
            return Result;
        }

        /// <inheritdoc/>
        public int EndSession(int sessionHandle)
        {
            EndedSession = sessionHandle;
            return Success;
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int RegisterResources(int sessionHandle, uint fileCount, string[] filenames, uint applicationCount, RmUniqueProcess[] applications, uint serviceCount, string[] serviceNames) => Success;

        /// <inheritdoc/>
        public int GetList(int sessionHandle, out uint processInfoNeeded, ref uint processInfoCount, RmProcessInfo[] affectedApplications, out RmRebootReason rebootReasons)
        {
            ListCalls++;
            LastCapacity = affectedApplications?.Length ?? 0;
            rebootReasons = RmRebootReason.RmRebootReasonDetectedSelf;
            if (ListCalls <= GrowUntilCall)
            {
                processInfoNeeded = (uint)LastCapacity + 1U;
                return ErrorMoreData;
            }

            processInfoNeeded = (uint)LastCapacity;
            return Success;
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Shutdown(int sessionHandle, RmShutdownType shutdownType, RmStatusCallback statusCallback) => Report(statusCallback);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Restart(int sessionHandle, int restartFlags, RmStatusCallback statusCallback) => Report(statusCallback);

        /// <inheritdoc/>
        public int CancelCurrentTask(int sessionHandle)
        {
            CancelledSession = sessionHandle;
            return Result;
        }

        /// <summary>Reports two progress values and records the failures that reach this caller.</summary>
        /// <param name="statusCallback">The status callback.</param>
        /// <returns>The successful result.</returns>
        private int Report(RmStatusCallback statusCallback)
        {
            for (var value = 0U; value < Two; value++)
            {
                try
                {
                    CallbackCalls++;
                    statusCallback(value);
                }
                catch (InvalidOperationException)
                {
                    CallbackFailures++;
                }
            }

            return Success;
        }
    }
}
