// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using System.Net.NetworkInformation;
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif
using Windows.Win32;
using Windows.Win32.NetworkManagement.WiFi;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the reading and the commands of Wi-Fi adapters.</summary>
public sealed class WirelessClientTests
{
    /// <summary>The description of an adapter.</summary>
    private const string Adapter = "Wireless adapter";

    /// <summary>The name of a saved profile.</summary>
    private const string Profile = "Office";

    /// <summary>The Windows error for a denied access.</summary>
    private const uint AccessDenied = 5;

    /// <summary>The Windows error for an object that was not found.</summary>
    private const uint NotFound = 1168;

    /// <summary>The Windows error for a service that does not run.</summary>
    private const uint ServiceNotActive = 1062;

    /// <summary>The error for a radio that is off.</summary>
    private const uint RadioOff = 0x80342002;

    /// <summary>The first receiving rate.</summary>
    private const int ReceiveRate = 866_700;

    /// <summary>The first sending rate.</summary>
    private const int TransmitRate = 780_000;

    /// <summary>The identifier of the first adapter.</summary>
    private static readonly Guid FirstId = new("11111111-2222-3333-4444-555555555555");

    /// <summary>The identifier of the second adapter.</summary>
    private static readonly Guid SecondId = new("11111111-2222-3333-4444-666666666666");

    /// <summary>Verifies the adapters and the connection of the connected one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_TwoAdapters_ReadsConnectionOfConnectedOneAsync()
    {
        var api = CreateApi();

        var interfaces = new WirelessClient(api).Capture();

        var connection = new WirelessConnection("Caf\u00e9", Profile, new([1, Two, Three, Four, Five, Six]), Thirty, ReceiveRate, TransmitRate, WirelessSecurity.Wpa3Personal);
        await Assert.That(interfaces).IsEquivalentTo(
            [
                new WirelessInterface(FirstId, Adapter, WirelessInterfaceState.Connected, connection, MonitoringStatus.Available),
                new WirelessInterface(SecondId, string.Empty, WirelessInterfaceState.NotReady, null, MonitoringStatus.Unavailable),
            ],
            CollectionOrdering.Matching);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies the connection is only read in the connected state, because Windows refuses it in every other one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_EveryState_ReadsConnectionOnlyWhenConnectedAsync()
    {
        const int StateCount = 8;
        var api = CreateApi();
        api.Interfaces.Clear();
        for (var state = 0; state < StateCount; state++)
        {
            api.Interfaces.Add((Guid.NewGuid(), Adapter, (WLAN_INTERFACE_STATE)state));
        }

        WirelessInterface[] interfaces = [.. new WirelessClient(api).Capture()];

        await Assert.That(interfaces.Length).IsEqualTo(StateCount);
        await Assert.That(Array.FindAll(interfaces, static item => item.Connection is not null || item.ConnectionStatus != MonitoringStatus.Unavailable))
            .IsEquivalentTo(Array.FindAll(interfaces, static item => item.State == WirelessInterfaceState.Connected));
        await Assert.That(Array.FindAll(interfaces, static item => item.Connection is not null).Length).IsEqualTo(1);
    }

    /// <summary>Verifies the adapter is in the list when its connection cannot be read.</summary>
    /// <param name="error">The Windows error.</param>
    /// <param name="status">The expected status.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessDenied, MonitoringStatus.AccessDenied)]
    [Arguments(NotFound, MonitoringStatus.Failed)]
    public async Task Capture_ConnectionFails_ReportsStatusAsync(uint error, MonitoringStatus status)
    {
        var api = CreateApi();
        api.Errors[nameof(IWirelessApi.QueryConnection)] = error;

        var adapter = new WirelessClient(api).Capture()[0];

        await Assert.That(adapter.Connection).IsNull();
        await Assert.That(adapter.ConnectionStatus).IsEqualTo(status);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies there are no adapters without the Wi-Fi service, and other failures are reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_NoService_IsEmptyAsync()
    {
        var api = CreateApi();
        var client = new WirelessClient(api);
        api.Errors[nameof(IWirelessApi.Open)] = ServiceNotActive;
        await Assert.That(client.Capture().Count).IsEqualTo(0);
        var error = await Assert.That(() => client.GetProfiles(FirstId)).ThrowsExactly<NotSupportedException>();
        await Assert.That(((NativeWin32Exception)error!.InnerException!).NativeErrorCode).IsEqualTo((int)ServiceNotActive);

        api.OpenException = new DllNotFoundException(Adapter);
        await Assert.That(client.Capture().Count).IsEqualTo(0);
        var missing = await Assert.That(() => client.Scan(FirstId)).ThrowsExactly<NotSupportedException>();
        await Assert.That(missing!.Message).IsEqualTo(Adapter);

        api.OpenException = null;
        api.Errors.Clear();
        api.Errors[nameof(IWirelessApi.EnumerateInterfaces)] = AccessDenied;
        var denied = await Assert.That(client.Capture).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(denied!.NativeErrorCode).IsEqualTo((int)AccessDenied);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies the networks in range, also one without a name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetNetworks_ReadsPropertiesAsync()
    {
        var api = CreateApi();

        var networks = new WirelessClient(api).GetNetworks(FirstId);

        await Assert.That(networks).IsEquivalentTo(
            [
                new WirelessNetwork("Net", Profile, Thirty, true, WirelessSecurity.Wpa2Personal, true, true, Two),
                new WirelessNetwork(string.Empty, string.Empty, 0, false, WirelessSecurity.None, false, false, 0),
            ],
            CollectionOrdering.Matching);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies the failure of a radio that is off is the native error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetNetworks_RadioOff_ThrowsAsync()
    {
        var api = CreateApi();
        api.Errors[nameof(IWirelessApi.GetNetworks)] = RadioOff;

        var error = await Assert.That(() => new WirelessClient(api).GetNetworks(FirstId)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(unchecked((int)RadioOff));
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies the profile names keep their order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProfiles_ReadsNamesAsync()
    {
        var api = CreateApi();
        api.Profiles.AddRange([Profile, "Home"]);

        await Assert.That(new WirelessClient(api).GetProfiles(FirstId)).IsEquivalentTo([Profile, "Home"], CollectionOrdering.Matching);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies the commands get the open connection and their arguments, and report failures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Commands_PassArgumentsAsync()
    {
        var api = CreateApi();
        var client = new WirelessClient(api);

        client.Scan(FirstId);
        client.Connect(SecondId, Profile);
        client.Disconnect(FirstId);

        await Assert.That(api.Commands).IsEquivalentTo(
            [$"Scan 42 {FirstId}", $"Connect 42 {SecondId} {Profile}", $"Disconnect 42 {FirstId}"],
            CollectionOrdering.Matching);
        await Assert.That(() => client.Connect(FirstId, string.Empty)).ThrowsExactly<ArgumentException>();
        api.Errors[nameof(IWirelessApi.Connect)] = AccessDenied;
        var error = await Assert.That(() => client.Connect(FirstId, Profile)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(error!.NativeErrorCode).IsEqualTo((int)AccessDenied);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies a closed connection cannot be used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Use_ClosedHandle_ThrowsAsync()
    {
        var handle = WirelessClientHandle.Open(CreateApi());
        handle.Dispose();

        await Assert.That(() => handle.Use(static client => client)).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Verifies the public numbers are those of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enumerations_HaveNativeValuesAsync()
    {
        WLAN_INTERFACE_STATE[] states =
        [
            WLAN_INTERFACE_STATE.wlan_interface_state_not_ready,
            WLAN_INTERFACE_STATE.wlan_interface_state_connected,
            WLAN_INTERFACE_STATE.wlan_interface_state_ad_hoc_network_formed,
            WLAN_INTERFACE_STATE.wlan_interface_state_disconnecting,
            WLAN_INTERFACE_STATE.wlan_interface_state_disconnected,
            WLAN_INTERFACE_STATE.wlan_interface_state_associating,
            WLAN_INTERFACE_STATE.wlan_interface_state_discovering,
            WLAN_INTERFACE_STATE.wlan_interface_state_authenticating,
        ];
        DOT11_AUTH_ALGORITHM[] algorithms =
        [
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_80211_OPEN,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_80211_SHARED_KEY,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA_PSK,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA_NONE,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_RSNA,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_RSNA_PSK,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA3_ENT_192,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA3_SAE,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_OWE,
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA3_ENT,
        ];

        await Assert.That(Array.ConvertAll(states, static state => (WirelessInterfaceState)state)).IsEquivalentTo(
            [
                WirelessInterfaceState.NotReady,
                WirelessInterfaceState.Connected,
                WirelessInterfaceState.AdHocNetworkFormed,
                WirelessInterfaceState.Disconnecting,
                WirelessInterfaceState.Disconnected,
                WirelessInterfaceState.Associating,
                WirelessInterfaceState.Discovering,
                WirelessInterfaceState.Authenticating,
            ],
            CollectionOrdering.Matching);
        await Assert.That(Array.ConvertAll(algorithms, static algorithm => (WirelessSecurity)algorithm)).IsEquivalentTo(
            [
                WirelessSecurity.Open,
                WirelessSecurity.SharedKey,
                WirelessSecurity.WpaEnterprise,
                WirelessSecurity.WpaPersonal,
                WirelessSecurity.WpaAdHoc,
                WirelessSecurity.Wpa2Enterprise,
                WirelessSecurity.Wpa2Personal,
                WirelessSecurity.Wpa3Enterprise192,
                WirelessSecurity.Wpa3Personal,
                WirelessSecurity.EnhancedOpen,
                WirelessSecurity.Wpa3Enterprise,
            ],
            CollectionOrdering.Matching);
    }

    /// <summary>Creates a computer with a connected adapter, an adapter that is not ready, and two networks.</summary>
    /// <returns>The functions.</returns>
    private static unsafe FakeWirelessApi CreateApi() => new()
    {
        Interfaces = { (FirstId, Adapter, WLAN_INTERFACE_STATE.wlan_interface_state_connected), (SecondId, string.Empty, WLAN_INTERFACE_STATE.wlan_interface_state_not_ready) },
        Connection = static connection =>
        {
            var association = &connection->wlanAssociationAttributes;
            FakeWirelessApi.Write(&connection->strProfileName, Profile);
            FakeWirelessApi.Write(&association->dot11Ssid, "Caf\u00e9"u8);
            Marshal.Copy(new PhysicalAddress([1, Two, Three, Four, Five, Six]).GetAddressBytes(), 0, (IntPtr)(&association->dot11Bssid), Six);
            association->wlanSignalQuality = Thirty;
            association->ulRxRate = ReceiveRate;
            association->ulTxRate = TransmitRate;
            connection->wlanSecurityAttributes.dot11AuthAlgorithm = DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA3_SAE;
        },
        Networks =
        {
            static network =>
            {
                FakeWirelessApi.Write(&network->strProfileName, Profile);
                FakeWirelessApi.Write(&network->dot11Ssid, "Net"u8);
                network->uNumberOfBssids = Two;
                network->bNetworkConnectable = true;
                network->bSecurityEnabled = true;
                network->wlanSignalQuality = Thirty;
                network->dot11DefaultAuthAlgorithm = DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_RSNA_PSK;
                network->dwFlags = PInvoke.WLAN_AVAILABLE_NETWORK_CONNECTED | PInvoke.WLAN_AVAILABLE_NETWORK_HAS_PROFILE;
            },
            static network => network->dwFlags = PInvoke.WLAN_AVAILABLE_NETWORK_HAS_PROFILE,
        },
    };
}
