// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Acquires only query access and keeps a process identifier pinned to its kernel object.</summary>
internal static class ProcessQueryHandle
{
    /// <summary>Opens a process without requesting mutation or virtual-memory-write access.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>An owned process handle.</returns>
    /// <exception cref="NativeWin32Exception">Thrown when <c>handle == IntPtr.Zero</c>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SafeProcessHandle Open(int processId) => new(Open(processId, ProcessAccessRights.QueryLimitedInformation), ownsHandle: true);

    /// <summary>Opens a process to wait for its end and to read its exit code.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>An owned process handle, which is signaled after the end of the process.</returns>
    /// <exception cref="NativeWin32Exception">The process does not exist or does not allow the access.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SafeWaitHandle OpenForWait(int processId) =>
        new(Open(processId, ProcessAccessRights.QueryLimitedInformation | ProcessAccessRights.Synchronize), ownsHandle: true);

    /// <summary>Opens a process without an exception.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>An owned process handle, which is empty when the process does not exist or does not allow the access.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SafeProcessHandle TryOpen(int processId) =>
        new(Kernel32Api.OpenProcess(ProcessAccessRights.QueryLimitedInformation, false, processId), ownsHandle: true);

    /// <summary>Opens a process.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <param name="rights">The access rights.</param>
    /// <returns>The native handle.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot open the process.</exception>
    private static IntPtr Open(int processId, ProcessAccessRights rights)
    {
        var handle = Kernel32Api.OpenProcess(rights, false, processId);
        return handle != IntPtr.Zero ? handle : throw new NativeWin32Exception(Marshal.GetLastWin32Error());
    }
}
