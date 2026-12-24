// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using CP.ReactiveUI.Primitives.Windows.PolyFills;
using Microsoft.Win32.SafeHandles;
using ReactiveUI.Primitives;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the error codes and native filter of registry observations.</summary>
public sealed class RegistryMonitorTests
{
    /// <summary>Defines the Win32 result for a missing key.</summary>
    private const int ErrorFileNotFound = 2;

    /// <summary>Defines the Win32 result for a deleted key.</summary>
    private const int ErrorKeyDeleted = 1018;

    /// <summary>Defines a synthetic registry key handle.</summary>
    private const int KeyHandle = 0x4321;

    /// <summary>Defines an unused registry path.</summary>
    private const string SubKey = @"Software\CP.Reactive.Windows.Missing";

    /// <summary>Verifies a key that cannot be opened reports the returned error code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_MissingKey_ReportsReturnedCodeAsync()
    {
        RecordingObserver observer = new();
        using var scope = OverrideRegistry(
            ErrorFileNotFound,
            static (_, _, _, _, _) => 0);
        using var subscription = RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, SubKey).Subscribe(observer);

        await Assert.That(await observer.GetErrorCodeAsync()).IsEqualTo(ErrorFileNotFound);
        await Assert.That(observer.Changes).IsEqualTo(0);
    }

    /// <summary>Verifies every registration uses the native filter, and a deleted key reports the returned error code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_KeyDeletedAfterChange_RegistersTwiceAndReportsReturnedCodeAsync()
    {
        const int ExpectedRegistrations = 2;
        RecordingObserver observer = new();
        List<RegistryNotifyFilter> filters = [];
        using var scope = OverrideRegistry(
            0,
            (_, _, filter, eventHandle, _) =>
            {
                filters.Add(filter);
                if (filters.Count == ExpectedRegistrations)
                {
                    return ErrorKeyDeleted;
                }

                Signal(eventHandle);
                return 0;
            });
        using var subscription = RegistryMonitor
            .ObserveChanges(RegistryHive.CurrentUser, SubKey, RegistryNotifyFilter.ChangeName)
            .Subscribe(observer);
        var errorCode = await observer.GetErrorCodeAsync();
        var expectedFilter = RegistryMonitor.CreateNativeFilter(
            RegistryNotifyFilter.ChangeName,
            WindowsRuntimeVersion.IsAtLeast(Six, Two, 0, 0));

        await Assert.That(errorCode).IsEqualTo(ErrorKeyDeleted);
        await Assert.That(observer.Changes).IsEqualTo(1);
        await Assert.That(filters.Count).IsEqualTo(ExpectedRegistrations);
        await Assert.That(filters[0]).IsEqualTo(expectedFilter);
        await Assert.That(filters[1]).IsEqualTo(expectedFilter);
    }

    /// <summary>Verifies the registration is independent of its thread only where Windows supports it.</summary>
    /// <param name="supportsThreadAgnostic">Whether Windows supports the flag.</param>
    /// <param name="expected">The expected filter.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, RegistryNotifyFilter.ChangeLastSet | RegistryNotifyFilter.ThreadAgnostic)]
    [Arguments(false, RegistryNotifyFilter.ChangeLastSet)]
    public async Task CreateNativeFilter_AddsThreadAgnosticWhenSupportedAsync(bool supportsThreadAgnostic, RegistryNotifyFilter expected) =>
        await Assert.That(RegistryMonitor.CreateNativeFilter(RegistryNotifyFilter.ChangeLastSet, supportsThreadAgnostic)).IsEqualTo(expected);

    /// <summary>Overrides the registry functions.</summary>
    /// <param name="openResult">The result of opening a key.</param>
    /// <param name="notify">The replacement change registration.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable OverrideRegistry(int openResult, RegNotifyChangeKeyValueOperation notify) =>
        Advapi32Api.OverrideOperationsForTesting(
            static (IntPtr _, out IntPtr sidString) =>
            {
                sidString = IntPtr.Zero;
                return false;
            },
            notify,
            (IntPtr _, string _, RegistryOpenOptions _, RegistryKeySecurityAccessRights _, out SafeRegistryHandle openedKey) =>
            {
                openedKey = openResult == 0 ? new(new(KeyHandle), ownsHandle: false) : null;
                return openResult;
            },
            static (IntPtr _, TokenInformationClasses _, IntPtr _, int _, out int returnLength) =>
            {
                returnLength = 0;
                return false;
            });

    /// <summary>Signals the event that a registration received.</summary>
    /// <param name="eventHandle">The event handle.</param>
    private static void Signal(SafeWaitHandle eventHandle)
    {
        var signal = new AutoResetEvent(initialState: false);
        var original = signal.SafeWaitHandle;
        signal.SafeWaitHandle = eventHandle;
        _ = signal.Set();
        signal.SafeWaitHandle = original;
        signal.Dispose();
    }

    /// <summary>Records registry notifications.</summary>
    private sealed class RecordingObserver : IObserver<RxVoid>
    {
        /// <summary>Defines the longest time to wait for a notification.</summary>
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        /// <summary>Completes with the terminal error.</summary>
        private readonly TaskCompletionSource<Exception> _error = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Counts the changes.</summary>
        private int _changes;

        /// <summary>Gets the number of changes.</summary>
        public int Changes => Volatile.Read(ref _changes);

        /// <summary>Waits for the terminal error and gets its Win32 code.</summary>
        /// <returns>The Win32 code.</returns>
        /// <exception cref="TimeoutException">No error arrived in time.</exception>
        public async Task<int> GetErrorCodeAsync()
        {
            var completed = await Task.WhenAny(_error.Task, Task.Delay(Timeout, CancellationToken.None));
            return completed == _error.Task
                ? ((Win32Exception)await _error.Task).NativeErrorCode
                : throw new TimeoutException(nameof(GetErrorCodeAsync));
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => _error.TrySetResult(null);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => _error.TrySetResult(error);

        /// <inheritdoc/>
        public void OnNext(RxVoid value) => _ = Interlocked.Increment(ref _changes);
    }
}
