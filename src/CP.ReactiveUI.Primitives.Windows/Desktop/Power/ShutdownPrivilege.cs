// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Enables the privilege that Windows requires for a shutdown or a restart.</summary>
#if NETFRAMEWORK
internal static class ShutdownPrivilege
#else
internal static partial class ShutdownPrivilege
#endif
{
    /// <summary>The documented value of SE_SHUTDOWN_NAME.</summary>
    private const string PrivilegeName = "SeShutdownPrivilege";

    /// <summary>The SE_PRIVILEGE_ENABLED attribute.</summary>
    private const uint Enabled = 2;

    /// <summary>Enables the privilege in the current process.</summary>
    /// <returns><see langword="true"/> when the privilege is enabled.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Enable() => Enable(WindowsPrivilegeTokenApi.Instance);

    /// <summary>Enables the privilege through the supplied native calls.</summary>
    /// <param name="api">The native calls.</param>
    /// <returns><see langword="true"/> when the privilege is enabled.</returns>
    internal static bool Enable(IPrivilegeTokenApi api)
    {
        if (!api.TryOpenToken(out var token))
        {
            return false;
        }

        try
        {
            return api.TryFindPrivilege(PrivilegeName, out var identifier)
                && api.Adjust(token, new(1, identifier, Enabled)) == 0;
        }
        finally
        {
            api.Close(token);
        }
    }

    /// <summary>Contains the native privilege declarations.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>The Advapi32 library name.</summary>
        private const string Advapi32Dll = "advapi32.dll";

        /// <summary>Finds the local identifier of a privilege.</summary>
        /// <param name="systemName">The remote system, or null for this one.</param>
        /// <param name="name">The privilege name.</param>
        /// <param name="identifier">Receives the local identifier.</param>
        /// <returns>The native success result.</returns>
#if NETFRAMEWORK
        [DllImport(Advapi32Dll, CharSet = CharSet.Unicode, EntryPoint = "LookupPrivilegeValueW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int LookupPrivilegeValue(string systemName, string name, out long identifier);
#else
        [LibraryImport(Advapi32Dll, EntryPoint = "LookupPrivilegeValueW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int LookupPrivilegeValue(string systemName, string name, out long identifier);
#endif

        /// <summary>Changes the privileges of a token.</summary>
        /// <param name="token">The token handle.</param>
        /// <param name="disableAll">Whether to disable every privilege.</param>
        /// <param name="privilege">The requested privilege state.</param>
        /// <param name="bufferLength">The size of the previous-state buffer.</param>
        /// <param name="previousState">The optional previous-state buffer.</param>
        /// <param name="returnLength">The optional required size of the previous-state buffer.</param>
        /// <returns>The native success result, which is also nonzero when the account does not hold the privilege.</returns>
#if NETFRAMEWORK
        [DllImport(Advapi32Dll, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int AdjustTokenPrivileges(IntPtr token, int disableAll, in TokenPrivilege privilege, uint bufferLength, IntPtr previousState, IntPtr returnLength);
#else
        [LibraryImport(Advapi32Dll, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int AdjustTokenPrivileges(IntPtr token, int disableAll, in TokenPrivilege privilege, uint bufferLength, IntPtr previousState, IntPtr returnLength);
#endif
    }

    /// <summary>Calls Windows.</summary>
    private sealed class WindowsPrivilegeTokenApi : IPrivilegeTokenApi
    {
        /// <summary>The shared instance.</summary>
        internal static readonly WindowsPrivilegeTokenApi Instance = new();

        /// <summary>The TOKEN_ADJUST_PRIVILEGES and TOKEN_QUERY access rights.</summary>
        private const uint TokenAccess = 0x0020 | 0x0008;

        /// <inheritdoc />
        public bool TryOpenToken(out IntPtr token)
        {
            using var process = Process.GetCurrentProcess();
            return ProcessNative.NativeMethods.OpenProcessToken(process.SafeHandle, TokenAccess, out token) != 0;
        }

        /// <inheritdoc />
        public bool TryFindPrivilege(string name, out long identifier) =>
            NativeMethods.LookupPrivilegeValue(null, name, out identifier) != 0;

        /// <inheritdoc />
        public int Adjust(IntPtr token, in TokenPrivilege privilege)
        {
            // The call succeeds without changing anything when the account does not hold the privilege. Only the error code tells.
            _ = NativeMethods.AdjustTokenPrivileges(token, 0, in privilege, 0, IntPtr.Zero, IntPtr.Zero);
            return Marshal.GetLastWin32Error();
        }

        /// <inheritdoc />
        public void Close(IntPtr token) => _ = ProcessNative.NativeMethods.CloseHandle(token);
    }
}
