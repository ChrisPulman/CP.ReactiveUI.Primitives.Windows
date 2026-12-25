// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif
using Windows.Win32.NetworkManagement.WiFi;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the Wi-Fi notifications.</summary>
public sealed class WirelessChangesTests
{
    /// <summary>The name of a saved profile.</summary>
    private const string Profile = "Office";

    /// <summary>The name that the changes of a connection have, which has the greatest length.</summary>
    private const string LongName = "12345678901234567890123456789012";

    /// <summary>The Windows error for a denied access.</summary>
    private const uint AccessDenied = 5;

    /// <summary>The reason of a failed connection.</summary>
    private const int Reason = 0x2_8001;

    /// <summary>The identifier of the adapter.</summary>
    private static readonly Guid AdapterId = new("11111111-2222-3333-4444-555555555555");

    /// <summary>The changes of a connection.</summary>
    private static readonly WirelessChangeKind[] ConnectionChanges =
    [
        WirelessChangeKind.Connecting,
        WirelessChangeKind.ConnectionCompleted,
        WirelessChangeKind.ConnectionAttemptFailed,
        WirelessChangeKind.Disconnecting,
        WirelessChangeKind.Disconnected,
    ];

    /// <summary>The changes that have no data.</summary>
    private static readonly WirelessChangeKind[] OtherChanges =
    [
        WirelessChangeKind.ScanCompleted,
        WirelessChangeKind.InterfaceArrived,
        WirelessChangeKind.InterfaceRemoved,
        WirelessChangeKind.ProfilesChanged,
        WirelessChangeKind.NetworksRefreshed,
    ];

    /// <summary>Verifies the profile, the network and the reason of the changes of a connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_Connection_ReadsDataAsync()
    {
        var api = new FakeWirelessApi();
        var observer = new WaitingObserver<WirelessChange>();
        using (new WirelessClient(api).Changes.Subscribe(observer))
        {
            Array.ForEach(ConnectionChanges, kind => NotifyConnection(api, kind));
            _ = observer.WaitForValues(ConnectionChanges.Length);
        }

        await Assert.That(observer.Values).IsEquivalentTo(
            Array.ConvertAll(ConnectionChanges, static kind => new WirelessChange(kind, AdapterId, Profile, LongName, Reason)),
            CollectionOrdering.Matching);
        await Assert.That(observer.Values[0].IsSuccess).IsFalse();
        await Assert.That(api.WaitForRelease()).IsTrue();
    }

    /// <summary>Verifies the changes that are a failure, also without a reason, which Windows often leaves out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsSuccess_DependsOnKindAndReasonAsync()
    {
        WirelessChangeKind[] kinds = [.. ConnectionChanges, .. OtherChanges, WirelessChangeKind.ScanFailed];

        var successful = Array.FindAll(kinds, static kind => new WirelessChange(kind, AdapterId, string.Empty, string.Empty, 0).IsSuccess);

        await Assert.That(successful).IsEquivalentTo(
            Array.FindAll(kinds, static kind => kind is not (WirelessChangeKind.ConnectionAttemptFailed or WirelessChangeKind.ScanFailed)),
            CollectionOrdering.Matching);
        await Assert.That(Array.Exists(kinds, static kind => new WirelessChange(kind, AdapterId, string.Empty, string.Empty, Reason).IsSuccess)).IsFalse();
    }

    /// <summary>Verifies a change without the text of the profile is reported, and one that ends before the last value is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_ConnectionWithoutProfileText_AreReadAsync()
    {
        var api = new FakeWirelessApi();
        var observer = new WaitingObserver<WirelessChange>();
        using (new WirelessClient(api).Changes.Subscribe(observer))
        {
            NotifyConnection(api, WirelessChangeKind.Connecting, GetOffsetOfProfileText() - 1);
            NotifyConnection(api, WirelessChangeKind.Disconnected, GetOffsetOfProfileText());
            _ = observer.WaitForValues(1);
        }

        await Assert.That(observer.Values).IsEquivalentTo([new WirelessChange(WirelessChangeKind.Disconnected, AdapterId, Profile, LongName, Reason)]);
    }

    /// <summary>Verifies the other changes, and that unknown and incomplete notifications are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_Other_AreFilteredAsync()
    {
        const int Unknown = 27;
        var api = new FakeWirelessApi();
        var observer = new WaitingObserver<WirelessChange>();
        using (new WirelessClient(api).Changes.Subscribe(observer))
        {
            api.Notify(Unknown, AdapterId);
            api.Notify((int)WirelessChangeKind.ScanFailed, AdapterId);
            Array.ForEach(ConnectionChanges, kind => api.Notify((int)kind, AdapterId));
            NotifyFromOtherSource(api);
            Array.ForEach(OtherChanges, kind => api.Notify((int)kind, AdapterId));
            NotifyFailedScan(api);
            _ = observer.WaitForValues(OtherChanges.Length + 1);
        }

        await Assert.That(observer.Values).IsEquivalentTo(
            [
                .. Array.ConvertAll(OtherChanges, static kind => new WirelessChange(kind, AdapterId, string.Empty, string.Empty, 0)),
                new(WirelessChangeKind.ScanFailed, AdapterId, string.Empty, string.Empty, Reason),
            ],
            CollectionOrdering.Matching);
        await Assert.That(observer.Values[0].IsSuccess).IsTrue();
    }

    /// <summary>Verifies a change that Windows reports while the connection closes is ignored. The callback still needs its context then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_ReportWhileClosing_IsIgnoredAsync()
    {
        var api = new FakeWirelessApi { LastChange = WirelessChangeKind.ScanCompleted };
        var observer = new WaitingObserver<WirelessChange>();

        new WirelessClient(api).Changes.Subscribe(observer).Dispose();

        await Assert.That(api.WaitForRelease()).IsTrue();
        await Assert.That(observer.Values.Length).IsEqualTo(0);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies a failed registration ends the stream and closes the connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_RegistrationFails_ReportsErrorAsync()
    {
        var api = new FakeWirelessApi();
        api.Errors[nameof(IWirelessApi.Register)] = AccessDenied;
        var observer = new WaitingObserver<WirelessChange>();

        using var subscription = new WirelessClient(api).Changes.Subscribe(observer);

        await Assert.That(((NativeWin32Exception)observer.WaitForError()!).NativeErrorCode).IsEqualTo((int)AccessDenied);
        await Assert.That(api.Unreleased).IsEqualTo(0);
    }

    /// <summary>Verifies the public numbers are those of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Kinds_HaveNativeValuesAsync()
    {
        WLAN_NOTIFICATION_ACM[] connection =
        [
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_connection_start,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_connection_complete,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_connection_attempt_fail,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_disconnecting,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_disconnected,
        ];
        WLAN_NOTIFICATION_ACM[] other =
        [
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_scan_complete,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_interface_arrival,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_interface_removal,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_profile_change,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_scan_list_refresh,
            WLAN_NOTIFICATION_ACM.wlan_notification_acm_scan_fail,
        ];

        await Assert.That(Array.ConvertAll(connection, static kind => (WirelessChangeKind)kind)).IsEquivalentTo(ConnectionChanges, CollectionOrdering.Matching);
        await Assert.That(Array.ConvertAll(other, static kind => (WirelessChangeKind)kind))
            .IsEquivalentTo([.. OtherChanges, WirelessChangeKind.ScanFailed], CollectionOrdering.Matching);
    }

    /// <summary>Gets the size of the data before the text of the profile.</summary>
    /// <returns>The size in bytes.</returns>
    private static unsafe int GetOffsetOfProfileText()
    {
        WLAN_CONNECTION_NOTIFICATION_DATA data = default;
        return checked((int)((byte*)&data.strProfileXml - (byte*)&data));
    }

    /// <summary>Reports a change of a connection with the whole native structure.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <param name="kind">The change.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void NotifyConnection(FakeWirelessApi api, WirelessChangeKind kind) =>
        NotifyConnection(api, kind, sizeof(WLAN_CONNECTION_NOTIFICATION_DATA));

    /// <summary>Reports a change of a connection. The length of the network name is wrong, as a broken driver could report it.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <param name="kind">The change.</param>
    /// <param name="size">The reported size of the data.</param>
    private static unsafe void NotifyConnection(FakeWirelessApi api, WirelessChangeKind kind, int size)
    {
        WLAN_CONNECTION_NOTIFICATION_DATA data = new() { wlanReasonCode = Reason };
        FakeWirelessApi.Write(&data.strProfileName, Profile);
        FakeWirelessApi.Write(&data.dot11Ssid, "12345678901234567890123456789012"u8);
        data.dot11Ssid.uSSIDLength++;
        api.Notify((int)kind, AdapterId, &data, size, WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_ACM);
    }

    /// <summary>Reports the end of a scan from the media module, which the library does not observe.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void NotifyFromOtherSource(FakeWirelessApi api) =>
        api.Notify((int)WirelessChangeKind.ScanCompleted, AdapterId, WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_MSM);

    /// <summary>Reports a failed scan.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    private static unsafe void NotifyFailedScan(FakeWirelessApi api)
    {
        uint reason = Reason;
        api.Notify((int)WirelessChangeKind.ScanFailed, AdapterId, &reason, sizeof(uint), WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_ACM);
    }
}
