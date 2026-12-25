// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.NetworkManagement.WiFi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Calls wlanapi.dll. Windows Server without the Wireless LAN Service does not have this library.</summary>
internal sealed unsafe class WindowsWirelessApi : IWirelessApi
{
#if NETFRAMEWORK
    /// <summary>Keeps the callback alive for the whole process.</summary>
    private static readonly NotificationCallback Callback = OnNotification;

#endif
    /// <summary>Initializes a new instance of the <see cref="WindowsWirelessApi"/> class.</summary>
    private WindowsWirelessApi()
    {
    }

#if NETFRAMEWORK
    /// <summary>Receives a notification.</summary>
    /// <param name="data">The notification.</param>
    /// <param name="context">The registered context.</param>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate void NotificationCallback(L2_NOTIFICATION_DATA* data, void* context);

#endif
    /// <summary>Gets the Wi-Fi functions of this computer.</summary>
    internal static WindowsWirelessApi Instance { get; } = new();

    /// <summary>Gets the function that Windows calls for a notification.</summary>
#if NETFRAMEWORK
    internal static delegate* unmanaged[Stdcall]<L2_NOTIFICATION_DATA*, void*, void> NotificationCallbackPointer =>
        (delegate* unmanaged[Stdcall]<L2_NOTIFICATION_DATA*, void*, void>)Marshal.GetFunctionPointerForDelegate(Callback);
#else
    internal static delegate* unmanaged[Stdcall]<L2_NOTIFICATION_DATA*, void*, void> NotificationCallbackPointer => &OnNotification;
#endif

    /// <inheritdoc />
    public uint Open(IntPtr* client)
    {
        uint version;
        return PInvoke.WlanOpenHandle(PInvoke.WLAN_API_VERSION_2_0, null, &version, (HANDLE*)client);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Close(IntPtr client) => PInvoke.WlanCloseHandle(new(client), null);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Free(void* memory) => PInvoke.WlanFreeMemory(memory);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint EnumerateInterfaces(IntPtr client, WLAN_INTERFACE_INFO_LIST** interfaces) => PInvoke.WlanEnumInterfaces(new(client), null, interfaces);

    /// <inheritdoc />
    public uint QueryConnection(IntPtr client, Guid interfaceId, WLAN_CONNECTION_ATTRIBUTES** connection)
    {
        uint size;
        return PInvoke.WlanQueryInterface(
            new(client),
            &interfaceId,
            WLAN_INTF_OPCODE.wlan_intf_opcode_current_connection,
            null,
            &size,
            (void**)connection,
            null);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetNetworks(IntPtr client, Guid interfaceId, WLAN_AVAILABLE_NETWORK_LIST** networks) =>
        PInvoke.WlanGetAvailableNetworkList(new(client), &interfaceId, 0, null, networks);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetProfiles(IntPtr client, Guid interfaceId, WLAN_PROFILE_INFO_LIST** profiles) =>
        PInvoke.WlanGetProfileList(new(client), &interfaceId, null, profiles);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Scan(IntPtr client, Guid interfaceId) => PInvoke.WlanScan(new(client), &interfaceId, null, null, null);

    /// <inheritdoc />
    public uint Connect(IntPtr client, Guid interfaceId, string profileName)
    {
        // The memory of a string ends with a zero character, also when it is read as a span.
        fixed (char* profile = profileName.AsSpan())
        {
            // The profile contains the type of its network. Windows only refuses "any" for a connection without a profile.
            WLAN_CONNECTION_PARAMETERS parameters = new()
            {
                wlanConnectionMode = WLAN_CONNECTION_MODE.wlan_connection_mode_profile,
                strProfile = profile,
                dot11BssType = DOT11_BSS_TYPE.dot11_BSS_type_any,
            };
            return PInvoke.WlanConnect(new(client), &interfaceId, &parameters, null);
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Disconnect(IntPtr client, Guid interfaceId) => PInvoke.WlanDisconnect(new(client), &interfaceId, null);

    /// <inheritdoc />
    /// <remarks>Windows must not leave out equal notifications, because two scans in a row report the same end.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Register(IntPtr client, IntPtr context) =>
        PInvoke.WlanRegisterNotification(
            new(client),
            WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_ACM,
            false,
            NotificationCallbackPointer,
            (void*)context,
            null,
            null);

    /// <summary>Passes a notification to the watcher that registered.</summary>
    /// <param name="data">The notification.</param>
    /// <param name="context">The handle of the watcher.</param>
#if NETFRAMEWORK
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
#else
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
#endif
    private static void OnNotification(L2_NOTIFICATION_DATA* data, void* context) => WirelessWatcher.Report((IntPtr)context, data);
}
