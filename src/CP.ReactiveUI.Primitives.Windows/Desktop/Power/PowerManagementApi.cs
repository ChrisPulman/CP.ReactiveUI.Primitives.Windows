// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif
/// <summary>Provides access to Windows power management API functions.</summary>
#if NETFRAMEWORK
public static class PowerManagementApi
#else
public static partial class PowerManagementApi
#endif
{
    /// <summary>Power-management operations used by this process.</summary>
    private static PowerManagementOperations _operations = new(NativeMethods.SetSuspendState, NativeMethods.ExitWindowsEx, ShutdownPrivilege.Enable);

    /// <summary>
    /// Suspends the system by transitioning it to sleep mode or hibernation.
    /// See <a href="https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-setsuspendstate">SetSuspendState function</a>
    /// </summary>
    /// <param name="hibernate">
    /// If <c>true</c>, the system hibernates. If <c>false</c>, the system is suspended.
    /// </param>
    /// <param name="forceCritical">
    /// If <c>true</c>, the system is suspended or hibernated immediately without sending the WM_POWERBROADCAST message.
    /// If <c>false</c>, the function broadcasts a WM_POWERBROADCAST message with the PBT_APMSUSPEND parameter value.
    /// Applications that have registered for power notification will have the opportunity to prevent the suspend.
    /// </param>
    /// <param name="disableWakeEvent">
    /// If <c>true</c>, the system disables all wake events. If <c>false</c>, enabled wake events remain enabled.
    /// </param>
    /// <returns><c>true</c> if the function succeeds, otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetSuspendState(
        [MarshalAs(UnmanagedType.Bool)] bool hibernate,
        [MarshalAs(UnmanagedType.Bool)] bool forceCritical,
        [MarshalAs(UnmanagedType.Bool)] bool disableWakeEvent) =>
        _operations.SetSuspendState(hibernate, forceCritical, disableWakeEvent);

    /// <summary>
    /// Logs off the interactive user, shuts down the system, or shuts down and restarts the system.
    /// See <a href="https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-exitwindowsex">ExitWindowsEx function</a>
    /// </summary>
    /// <param name="flags">The shutdown type. One or more <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums.ExitWindowsFlags" /> values.</param>
    /// <param name="reason">
    /// The reason for initiating the shutdown. This parameter must be one of the system shutdown reason codes.
    /// If this parameter is zero, the SHTDN_REASON_FLAG_PLANNED reason code will not be set, and therefore the default
    /// action is to create an "unplanned" shutdown.
    /// </param>
    /// <returns><c>true</c> if the function succeeds, otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ExitWindowsEx(ExitWindowsFlags flags, uint reason) => _operations.ExitWindows(flags, reason);

    /// <summary>
    /// Logs off the interactive user, shuts down the system, or shuts down and restarts the system.
    /// See <a href="https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-exitwindowsex">ExitWindowsEx function</a>
    /// </summary>
    /// <param name="flags">The shutdown type. One or more <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums.ExitWindowsFlags" /> values.</param>
    /// <returns><c>true</c> if the function succeeds, otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ExitWindowsEx(ExitWindowsFlags flags) => ExitWindowsEx(flags, 0U);

    /// <summary>Suspends the system (puts it to sleep) after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <returns><c>true</c> if the system was suspended successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Sleep() => Sleep(disableWakeEvent: false);

    /// <summary>Suspends the system (puts it to sleep) after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <param name="disableWakeEvent">If <c>true</c>, disables all wake events.</param>
    /// <returns><c>true</c> if the system was suspended successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Sleep(bool disableWakeEvent) => SuspendWithPrivilege(hibernate: false, disableWakeEvent);

    /// <summary>Hibernates the system after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <returns><c>true</c> if the system was hibernated successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Hibernate() => Hibernate(disableWakeEvent: false);

    /// <summary>Hibernates the system after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <param name="disableWakeEvent">If <c>true</c>, disables all wake events.</param>
    /// <returns><c>true</c> if the system was hibernated successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Hibernate(bool disableWakeEvent) => SuspendWithPrivilege(hibernate: true, disableWakeEvent);

    /// <summary>
    /// Enables the SE_SHUTDOWN_NAME privilege in the token of the current process, where it is disabled by default.
    /// <see cref="ExitWindowsEx(ExitWindowsFlags, uint)"/> and <see cref="SetSuspendState(bool, bool, bool)"/> need it.
    /// It stays enabled until the process ends.
    /// </summary>
    /// <returns><c>true</c> if the privilege is enabled; <c>false</c> if the account does not hold it or the token cannot be changed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool EnableShutdownPrivilege() => _operations.EnableShutdownPrivilege();

    /// <summary>Shuts down the system after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Shutdown() => Shutdown(force: false);

    /// <summary>Shuts down the system after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <param name="force">If <c>true</c>, forces running applications to close.</param>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    public static bool Shutdown(bool force)
    {
        var flags = ExitWindowsFlags.EWX_SHUTDOWN;
        if (force)
        {
            flags |= ExitWindowsFlags.EWX_FORCE;
        }

        return ExitWithPrivilege(flags);
    }

    /// <summary>Restarts the system after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Restart() => Restart(force: false);

    /// <summary>Restarts the system after enabling the SE_SHUTDOWN_NAME privilege, which the account must hold.</summary>
    /// <param name="force">If <c>true</c>, forces running applications to close.</param>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    public static bool Restart(bool force)
    {
        var flags = ExitWindowsFlags.EWX_REBOOT;
        if (force)
        {
            flags |= ExitWindowsFlags.EWX_FORCE;
        }

        return ExitWithPrivilege(flags);
    }

    /// <summary>Logs off the current user.</summary>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool LogOff() => LogOff(force: false);

    /// <summary>Logs off the current user.</summary>
    /// <param name="force">If <c>true</c>, forces running applications to close.</param>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    public static bool LogOff(bool force)
    {
        var flags = ExitWindowsFlags.None;
        if (force)
        {
            flags |= ExitWindowsFlags.EWX_FORCE;
        }

        return ExitWindowsEx(flags);
    }

    /// <summary>Overrides native power-management operations for deterministic tests. The shutdown privilege is reported as enabled.</summary>
    /// <param name="setSuspendState">The replacement suspend-state operation.</param>
    /// <param name="exitWindows">The replacement exit-Windows operation.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideOperationsForTesting(Func<bool, bool, bool, bool> setSuspendState, Func<ExitWindowsFlags, uint, bool> exitWindows) =>
        OverrideOperationsForTesting(setSuspendState, exitWindows, static () => true);

    /// <summary>Overrides native power-management operations for deterministic tests.</summary>
    /// <param name="setSuspendState">The replacement suspend-state operation.</param>
    /// <param name="exitWindows">The replacement exit-Windows operation.</param>
    /// <param name="enableShutdownPrivilege">The replacement privilege operation.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(
        Func<bool, bool, bool, bool> setSuspendState,
        Func<ExitWindowsFlags, uint, bool> exitWindows,
        Func<bool> enableShutdownPrivilege)
    {
        Throw.IfNull(setSuspendState);
        Throw.IfNull(exitWindows);
        Throw.IfNull(enableShutdownPrivilege);
        var operations = _operations;
        _operations = new(setSuspendState, exitWindows, enableShutdownPrivilege);
        return Scope.Create(operations, static previous =>
        {
            _operations = previous;
        });
    }

    /// <summary>Ends the session with the shutdown privilege. Without the privilege Windows still reports why the call fails.</summary>
    /// <param name="flags">The shutdown type.</param>
    /// <returns><c>true</c> if the operation was initiated successfully.</returns>
    private static bool ExitWithPrivilege(ExitWindowsFlags flags)
    {
        _ = EnableShutdownPrivilege();
        return ExitWindowsEx(flags);
    }

    /// <summary>Suspends the system with the shutdown privilege. Without the privilege Windows still reports why the call fails.</summary>
    /// <param name="hibernate">Whether to hibernate instead of sleep.</param>
    /// <param name="disableWakeEvent">Whether to disable all wake events.</param>
    /// <returns><c>true</c> if the system was suspended successfully.</returns>
    private static bool SuspendWithPrivilege(bool hibernate, bool disableWakeEvent)
    {
        _ = EnableShutdownPrivilege();
        return SetSuspendState(hibernate, forceCritical: false, disableWakeEvent);
    }

    /// <summary>Contains native methods used by power-management APIs.</summary>
#if NETFRAMEWORK
    internal static class NativeMethods
#else
    internal static partial class NativeMethods
#endif
    {
        /// <summary>The Powrprof library name.</summary>
        private const string PowrprofDll = "powrprof.dll";

        /// <summary>The User32 library name.</summary>
        private const string User32Dll = "user32.dll";

        /// <summary>Suspends the system by transitioning it to sleep mode or hibernation. The native BOOLEAN type is one byte.</summary>
        /// <param name="hibernate">A value indicating whether the system should hibernate.</param>
        /// <param name="forceCritical">A value indicating whether the system should suspend immediately.</param>
        /// <param name="disableWakeEvent">A value indicating whether wake events should be disabled.</param>
        /// <returns><c>true</c> if the function succeeds, otherwise <c>false</c>.</returns>
#if NETFRAMEWORK
        [DllImport(PowrprofDll, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.U1)]
        internal static extern bool SetSuspendState(
            [MarshalAs(UnmanagedType.U1)] bool hibernate,
            [MarshalAs(UnmanagedType.U1)] bool forceCritical,
            [MarshalAs(UnmanagedType.U1)] bool disableWakeEvent);
#else
        [LibraryImport(PowrprofDll, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.U1)]
        internal static partial bool SetSuspendState(
            [MarshalAs(UnmanagedType.U1)] bool hibernate,
            [MarshalAs(UnmanagedType.U1)] bool forceCritical,
            [MarshalAs(UnmanagedType.U1)] bool disableWakeEvent);
#endif

        /// <summary>Logs off the interactive user, shuts down the system, or shuts down and restarts the system.</summary>
        /// <param name="flags">The shutdown type.</param>
        /// <param name="reason">The reason for initiating the shutdown.</param>
        /// <returns><c>true</c> if the function succeeds, otherwise <c>false</c>.</returns>
#if NETFRAMEWORK
        [DllImport(User32Dll, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ExitWindowsEx(ExitWindowsFlags flags, uint reason);
#else
        [LibraryImport(User32Dll, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ExitWindowsEx(ExitWindowsFlags flags, uint reason);
#endif
    }

    /// <summary>Composes power-management operations without invoking them during construction.</summary>
    /// <param name="setSuspendState">The suspend-state operation.</param>
    /// <param name="exitWindows">The exit-Windows operation.</param>
    /// <param name="enableShutdownPrivilege">The operation that enables the shutdown privilege.</param>
    private sealed class PowerManagementOperations(
        Func<bool, bool, bool, bool> setSuspendState,
        Func<ExitWindowsFlags, uint, bool> exitWindows,
        Func<bool> enableShutdownPrivilege)
    {
        /// <summary>Invokes the configured privilege operation.</summary>
        /// <returns>The configured operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool EnableShutdownPrivilege() => enableShutdownPrivilege();

        /// <summary>Invokes the configured exit-Windows operation.</summary>
        /// <param name="flags">The exit flags.</param>
        /// <param name="reason">The exit reason.</param>
        /// <returns>The configured operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ExitWindows(ExitWindowsFlags flags, uint reason) => exitWindows(flags, reason);

        /// <summary>Invokes the configured suspend-state operation.</summary>
        /// <param name="hibernate">A value indicating whether hibernation is requested.</param>
        /// <param name="forceCritical">A value indicating whether the transition is forced.</param>
        /// <param name="disableWakeEvent">A value indicating whether wake events are disabled.</param>
        /// <returns>The configured operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent) =>
            setSuspendState(hibernate, forceCritical, disableWakeEvent);
    }
}
