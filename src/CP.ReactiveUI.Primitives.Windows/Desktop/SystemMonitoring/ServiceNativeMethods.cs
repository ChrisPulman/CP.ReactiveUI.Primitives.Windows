// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Calls the service control manager. Reading a status needs no administrator.</summary>
#if NETFRAMEWORK
internal static class ServiceNativeMethods
#else
internal static partial class ServiceNativeMethods
#endif
{
    /// <summary>The access right SC_MANAGER_CONNECT.</summary>
    internal const uint ManagerConnect = 0x0001;

    /// <summary>The access right SERVICE_QUERY_STATUS.</summary>
    internal const uint ServiceQueryStatus = 0x0004;

    /// <summary>The information level SC_STATUS_PROCESS_INFO.</summary>
    internal const int StatusProcessInfo = 0;

    /// <summary>The event type SC_EVENT_STATUS_CHANGE.</summary>
    internal const int StatusChangeEvent = 2;

    /// <summary>Reports a failed native call with its Windows error.</summary>
    /// <param name="succeeded">Whether the native call succeeded.</param>
    /// <exception cref="NativeWin32Exception">The native call failed.</exception>
    internal static void Check(bool succeeded)
    {
        if (!succeeded)
        {
            throw new NativeWin32Exception(Marshal.GetLastWin32Error());
        }
    }

    /// <summary>Native Windows API declarations.</summary>
#if NETFRAMEWORK
    internal static class NativeMethods
#else
    internal static partial class NativeMethods
#endif
    {
        /// <summary>The library of the service functions.</summary>
        private const string ServiceLibrary = "advapi32.dll";

        /// <summary>The library of the change notifications.</summary>
        private const string NotificationLibrary = "sechost.dll";

        /// <summary>Connects to the service control manager.</summary>
        /// <param name="machineName">The computer, or null for this computer.</param>
        /// <param name="databaseName">The database, or null for the active services.</param>
        /// <param name="desiredAccess">The access rights.</param>
        /// <returns>The handle, which is invalid after a failure.</returns>
#if NETFRAMEWORK
        [DllImport(ServiceLibrary, EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern ServiceControlHandle OpenSCManager(string? machineName, string? databaseName, uint desiredAccess);
#else
        [LibraryImport(ServiceLibrary, EntryPoint = "OpenSCManagerW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial ServiceControlHandle OpenSCManager(string? machineName, string? databaseName, uint desiredAccess);
#endif

        /// <summary>Opens a service.</summary>
        /// <param name="manager">The service control manager.</param>
        /// <param name="serviceName">The service key name.</param>
        /// <param name="desiredAccess">The access rights.</param>
        /// <returns>The handle, which is invalid after a failure.</returns>
#if NETFRAMEWORK
        [DllImport(ServiceLibrary, EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern ServiceControlHandle OpenService(ServiceControlHandle manager, string serviceName, uint desiredAccess);
#else
        [LibraryImport(ServiceLibrary, EntryPoint = "OpenServiceW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial ServiceControlHandle OpenService(ServiceControlHandle manager, string serviceName, uint desiredAccess);
#endif

        /// <summary>Reads the status of a service.</summary>
        /// <param name="service">The open service.</param>
        /// <param name="infoLevel">The information level.</param>
        /// <param name="buffer">Receives the status.</param>
        /// <param name="size">The size of the buffer in bytes.</param>
        /// <param name="needed">Receives the needed size.</param>
        /// <returns><see langword="true"/> when the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(ServiceLibrary, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern unsafe bool QueryServiceStatusEx(ServiceControlHandle service, int infoLevel, ServiceStatusProcess* buffer, uint size, out uint needed);
#else
        [LibraryImport(ServiceLibrary, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static unsafe partial bool QueryServiceStatusEx(ServiceControlHandle service, int infoLevel, ServiceStatusProcess* buffer, uint size, out uint needed);
#endif

        /// <summary>Closes a handle of the service control manager or of a service.</summary>
        /// <param name="handle">The handle.</param>
        /// <returns><see langword="true"/> when the call succeeded.</returns>
#if NETFRAMEWORK
        [DllImport(ServiceLibrary, ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseServiceHandle(nint handle);
#else
        [LibraryImport(ServiceLibrary, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool CloseServiceHandle(nint handle);
#endif

        /// <summary>Subscribes to the changes of a service. Windows 8 and Windows Server 2012 are the first versions with this function.</summary>
        /// <param name="service">The open service.</param>
        /// <param name="eventType">The SC_EVENT_TYPE value.</param>
        /// <param name="callback">The native callback.</param>
        /// <param name="context">The value that the callback receives.</param>
        /// <param name="subscription">Receives the subscription.</param>
        /// <returns>The Windows error, or zero.</returns>
#if NETFRAMEWORK
        [DllImport(NotificationLibrary, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int SubscribeServiceChangeNotifications(
            ServiceControlHandle service,
            int eventType,
            nint callback,
            nint context,
            out ServiceNotificationHandle subscription);
#else
        [LibraryImport(NotificationLibrary)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SubscribeServiceChangeNotifications(
            ServiceControlHandle service,
            int eventType,
            nint callback,
            nint context,
            out ServiceNotificationHandle subscription);
#endif

        /// <summary>Ends a subscription, and waits for a running callback.</summary>
        /// <param name="subscription">The subscription.</param>
#if NETFRAMEWORK
        [DllImport(NotificationLibrary, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern void UnsubscribeServiceChangeNotifications(nint subscription);
#else
        [LibraryImport(NotificationLibrary)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial void UnsubscribeServiceChangeNotifications(nint subscription);
#endif
    }
}
