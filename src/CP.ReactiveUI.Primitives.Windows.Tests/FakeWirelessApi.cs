// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif
using Windows.Win32;
using Windows.Win32.NetworkManagement.WiFi;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Answers like the Wi-Fi service of a computer with adapters, and counts what the caller must release.</summary>
internal sealed unsafe class FakeWirelessApi : IWirelessApi
{
    /// <summary>The only handle.</summary>
    private const int Client = 42;

    /// <summary>The context that the watcher registered.</summary>
    private IntPtr _context;

    /// <summary>The number of open connections and of memory blocks that are not free.</summary>
    private int _unreleased;

    /// <summary>Gets or sets the exception of <see cref="Open"/>, or null.</summary>
    internal Exception? OpenException { get; set; }

    /// <summary>Gets the error codes by the name of the method.</summary>
    internal Dictionary<string, uint> Errors { get; } = [];

    /// <summary>Gets the adapters.</summary>
    internal List<(Guid Id, string Name, WLAN_INTERFACE_STATE State)> Interfaces { get; } = [];

    /// <summary>Gets or sets the method that fills the current connection.</summary>
    internal WirelessFill<WLAN_CONNECTION_ATTRIBUTES> Connection { get; set; } = static _ => { };

    /// <summary>Gets the methods that fill the networks.</summary>
    internal List<WirelessFill<WLAN_AVAILABLE_NETWORK>> Networks { get; } = [];

    /// <summary>Gets the profile names.</summary>
    internal List<string> Profiles { get; } = [];

    /// <summary>Gets or sets the change that Windows still reports while the connection closes, or null.</summary>
    internal WirelessChangeKind? LastChange { get; set; }

    /// <summary>Gets the commands.</summary>
    internal List<string> Commands { get; } = [];

    /// <summary>Gets the number of open connections and of memory blocks that are not free.</summary>
    internal int Unreleased => Volatile.Read(ref _unreleased);

    /// <inheritdoc />
    /// <exception cref="Exception">The test wants a failure.</exception>
    public uint Open(IntPtr* client)
    {
        if (OpenException is not null)
        {
            throw OpenException;
        }

        var error = GetError(nameof(Open));
        *client = error == 0 ? new(Client) : IntPtr.Zero;
        _ = Interlocked.Add(ref _unreleased, error == 0 ? 1 : 0);
        return error;
    }

    /// <inheritdoc />
    public uint Close(IntPtr client)
    {
        if (LastChange is { } kind)
        {
            Notify((int)kind, Guid.Empty);
        }

        _ = Interlocked.Decrement(ref _unreleased);
        return GetError(nameof(Close));
    }

    /// <inheritdoc />
    public void Free(void* memory)
    {
        _ = Interlocked.Decrement(ref _unreleased);
        Marshal.FreeHGlobal((IntPtr)memory);
    }

    /// <inheritdoc />
    public uint EnumerateInterfaces(IntPtr client, WLAN_INTERFACE_INFO_LIST** interfaces)
    {
        var error = GetError(nameof(EnumerateInterfaces));
        if (error != 0)
        {
            return error;
        }

        var list = (WLAN_INTERFACE_INFO_LIST*)Allocate(WLAN_INTERFACE_INFO_LIST.SizeOf(Interfaces.Count));
        list->dwNumberOfItems = (uint)Interfaces.Count;
        for (var index = 0; index < Interfaces.Count; index++)
        {
            var item = (WLAN_INTERFACE_INFO*)&list->InterfaceInfo + index;
            item->InterfaceGuid = Interfaces[index].Id;
            item->isState = Interfaces[index].State;
            Write(&item->strInterfaceDescription, Interfaces[index].Name);
        }

        *interfaces = list;
        return 0;
    }

    /// <inheritdoc />
    public uint QueryConnection(IntPtr client, Guid interfaceId, WLAN_CONNECTION_ATTRIBUTES** connection)
    {
        var error = GetError(nameof(QueryConnection));
        if (error == 0)
        {
            *connection = (WLAN_CONNECTION_ATTRIBUTES*)Allocate(sizeof(WLAN_CONNECTION_ATTRIBUTES));
            Connection(*connection);
        }

        return error;
    }

    /// <inheritdoc />
    public uint GetNetworks(IntPtr client, Guid interfaceId, WLAN_AVAILABLE_NETWORK_LIST** networks)
    {
        var error = GetError(nameof(GetNetworks));
        if (error != 0)
        {
            return error;
        }

        *networks = (WLAN_AVAILABLE_NETWORK_LIST*)Allocate(WLAN_AVAILABLE_NETWORK_LIST.SizeOf(Networks.Count));
        (*networks)->dwNumberOfItems = (uint)Networks.Count;
        for (var index = 0; index < Networks.Count; index++)
        {
            Networks[index]((WLAN_AVAILABLE_NETWORK*)&(*networks)->Network + index);
        }

        return 0;
    }

    /// <inheritdoc />
    public uint GetProfiles(IntPtr client, Guid interfaceId, WLAN_PROFILE_INFO_LIST** profiles)
    {
        var error = GetError(nameof(GetProfiles));
        if (error != 0)
        {
            return error;
        }

        *profiles = (WLAN_PROFILE_INFO_LIST*)Allocate(WLAN_PROFILE_INFO_LIST.SizeOf(Profiles.Count));
        (*profiles)->dwNumberOfItems = (uint)Profiles.Count;
        for (var index = 0; index < Profiles.Count; index++)
        {
            Write(&((WLAN_PROFILE_INFO*)&(*profiles)->ProfileInfo + index)->strProfileName, Profiles[index]);
        }

        return 0;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Scan(IntPtr client, Guid interfaceId) => Run(nameof(Scan), client, $"{interfaceId}");

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Connect(IntPtr client, Guid interfaceId, string profileName) => Run(nameof(Connect), client, $"{interfaceId} {profileName}");

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Disconnect(IntPtr client, Guid interfaceId) => Run(nameof(Disconnect), client, $"{interfaceId}");

    /// <inheritdoc />
    public uint Register(IntPtr client, IntPtr context)
    {
        _context = context;
        return GetError(nameof(Register));
    }

    /// <summary>Copies a text and its end into a field of a native structure.</summary>
    /// <param name="target">The field.</param>
    /// <param name="text">The text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Write(__char_256* target, string text) => text.AsSpan().CopyTo(new(target, text.Length));

    /// <summary>Copies a network name into a native structure.</summary>
    /// <param name="target">The structure.</param>
    /// <param name="ssid">The bytes of the name.</param>
    internal static void Write(DOT11_SSID* target, ReadOnlySpan<byte> ssid)
    {
        target->uSSIDLength = (uint)ssid.Length;
        ssid.CopyTo(new(&target->ucSSID, ssid.Length));
    }

    /// <summary>Waits until a stream, which releases its connection on its own thread, has released everything.</summary>
    /// <returns><see langword="true"/> when nothing is left.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool WaitForRelease() => SpinWait.SpinUntil(() => Unreleased == 0, TimeSpan.FromSeconds(Thirty));

    /// <summary>Reports a change without data.</summary>
    /// <param name="code">The notification.</param>
    /// <param name="interfaceId">The adapter.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Notify(int code, Guid interfaceId) => Notify(code, interfaceId, WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_ACM);

    /// <summary>Reports a change without data from any part of Windows.</summary>
    /// <param name="code">The notification.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="source">The part of Windows that reports it.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Notify(int code, Guid interfaceId, WLAN_NOTIFICATION_SOURCES source) => Notify(code, interfaceId, null, 0, source);

    /// <summary>Calls the native callback as the Wi-Fi service does.</summary>
    /// <param name="code">The notification.</param>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="data">The data of the notification.</param>
    /// <param name="size">The size of the data.</param>
    /// <param name="source">The part of Windows that reports it.</param>
    internal void Notify(int code, Guid interfaceId, void* data, int size, WLAN_NOTIFICATION_SOURCES source)
    {
        L2_NOTIFICATION_DATA notification = new() { NotificationSource = source, NotificationCode = (uint)code, InterfaceGuid = interfaceId, dwDataSize = (uint)size, pData = data };
        WindowsWirelessApi.NotificationCallbackPointer(&notification, (void*)_context);
    }

    /// <summary>Allocates empty memory that the caller frees.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The memory.</returns>
    private void* Allocate(int size)
    {
        _ = Interlocked.Increment(ref _unreleased);
        var memory = Marshal.AllocHGlobal(size);
        Marshal.Copy(new byte[size], 0, memory, size);
        return (void*)memory;
    }

    /// <summary>Stores a command.</summary>
    /// <param name="method">The name of the method.</param>
    /// <param name="client">The handle.</param>
    /// <param name="arguments">The other arguments.</param>
    /// <returns>The error code.</returns>
    private uint Run(string method, IntPtr client, string arguments)
    {
        Commands.Add($"{method} {client} {arguments}");
        return GetError(method);
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The error code.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint GetError(string method) => Errors.TryGetValue(method, out var error) ? error : 0;
}
