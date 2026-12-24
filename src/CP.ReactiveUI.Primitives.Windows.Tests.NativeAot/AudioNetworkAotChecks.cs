// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using ReactiveUI.Primitives;
using Windows.Win32.NetworkManagement.WiFi;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for audio devices, volumes, networks and wireless networks. A computer without the hardware reports a Windows error.</summary>
internal static class AudioNetworkAotChecks
{
    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Audio devices", static () => Read(static () => $"{AudioDevices.GetDevices(AudioDeviceKind.Output, AudioDeviceStates.All).Count} devices")),
        new("Audio device changes", RegisterForDeviceChanges),
        new("Audio device callback", ReceiveDeviceNotification),
        new("Audio volume", static () => Read(static () => $"{AudioTarget.DefaultOutput.GetVolume()?.Percent} %, unknown device: {AudioTarget.ForDevice("unknown").TryStepUp()}")),
        new("Audio volume changes", static () => Observe(AudioTarget.DefaultOutput.ObserveVolume())),
        new("Audio volume callback", ReceiveVolumeNotification),
        new("Audio level", static () => Observe(AudioTarget.DefaultInput.ObservePeak(TimeSpan.FromMilliseconds(1)))),
        new("Audio sessions", static () => Read(static () => $"{AudioTarget.DefaultOutput.GetSessions().Count} sessions")),
        new("Wi-Fi adapters", static () => Read(static () => $"{WirelessMonitoring.Capture().Count} adapters")),
        new("Wi-Fi callback", ReceiveWirelessNotification),
        new("Network connectivity", static () => Read(static () => $"{NetworkMonitoring.CaptureConnectivity()}")),
        new("Network connectivity changes", static () => Observe(NetworkMonitoring.ObserveConnectivity())),
        new("Network list callbacks", ReceiveNetworkNotifications),
        new("Connected networks", static () => Read(static () => $"{NetworkMonitoring.CaptureNetworks().Count} networks")),
    ];

    /// <summary>Reads a value of the hardware.</summary>
    /// <param name="read">Reads and describes the value.</param>
    /// <returns>The description, or the Windows error of a computer without the hardware.</returns>
    private static string Read(Func<string> read)
    {
        try
        {
            return read();
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            return $"Windows error {error.NativeErrorCode}";
        }
    }

    /// <summary>Observes a stream that starts with the current value.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="stream">The stream.</param>
    /// <returns>The first value, or the Windows error of a computer without the hardware.</returns>
    private static string Observe<T>(IObservable<T> stream)
    {
        using var received = new ManualResetEventSlim();
        string result = null;
        Exception failure = null;
        using var subscription = stream.Subscribe(
            value =>
            {
                result ??= $"value: {value}";
                received.Set();
            },
            error =>
            {
                failure = error;
                received.Set();
            });
        Wait(received, "first value");
        return result ?? Describe(failure);
    }

    /// <summary>Registers for the changes of the audio devices and ends the registration.</summary>
    /// <returns>The result, or the Windows error of a computer without the hardware.</returns>
    private static string RegisterForDeviceChanges()
    {
        Exception failure = null;
        AudioDevices.ObserveChanges().Subscribe(static _ => { }, error => failure = error).Dispose();
        return failure is null ? "registered" : Describe(failure);
    }

    /// <summary>Describes the failure of a stream.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The Windows error of a computer without the hardware.</returns>
    /// <exception cref="InvalidOperationException">The stream failed with another exception.</exception>
    private static string Describe(Exception failure) => failure is System.ComponentModel.Win32Exception error
        ? $"Windows error {error.NativeErrorCode}"
        : throw new InvalidOperationException("The stream failed.", failure);

    /// <summary>Calls the callback for audio devices through its native method table, as Windows does.</summary>
    /// <returns>The received change.</returns>
    private static unsafe string ReceiveDeviceNotification()
    {
        const int OnDefaultDeviceChanged = 6;
        AudioDeviceChange change = default;
        using var sink = new ComSink(new AudioDeviceNotifications(value => change = value), new(IAudioDeviceNotifications.InterfaceId));
        fixed (char* id = "device".AsSpan())
        {
            var method = (delegate* unmanaged[Stdcall]<IntPtr, int, int, char*, int>)(*(IntPtr**)sink.Pointer)[OnDefaultDeviceChanged];
            Marshal.ThrowExceptionForHR(method(sink.Pointer, (int)AudioDeviceKind.Input, (int)AudioRole.Communications, id));
        }

        return Expect("device Input Communications", $"{change.DeviceId} {change.DefaultKind} {change.DefaultRole}");
    }

    /// <summary>Calls the callback for the volume through its native method table.</summary>
    /// <returns>The number of notifications.</returns>
    private static unsafe string ReceiveVolumeNotification()
    {
        const int OnNotify = 3;
        var count = 0;
        using var sink = new ComSink(new AudioVolumeNotifications(_ => count++), new(IAudioVolumeNotifications.InterfaceId));
        var method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)(*(IntPtr**)sink.Pointer)[OnNotify];
        Marshal.ThrowExceptionForHR(method(sink.Pointer, 0));
        return Expect("1", $"{count}");
    }

    /// <summary>Calls the callback for Wi-Fi adapters with a notification of a part of Windows that the library does not observe.</summary>
    /// <returns>The result.</returns>
    private static unsafe string ReceiveWirelessNotification()
    {
        L2_NOTIFICATION_DATA data = new() { NotificationSource = WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_MSM };
        WindowsWirelessApi.NotificationCallbackPointer(&data, null);
        return "ignored";
    }

    /// <summary>Calls one method of each callback interface for the network list through its native method table.</summary>
    /// <returns>The received changes.</returns>
    private static unsafe string ReceiveNetworkNotifications()
    {
        const int ConnectivityChanged = 3;
        const int NetworkPropertyChanged = 6;
        const int CostChanged = 3;
        List<NetworkListChange> changes = [];
        var notifications = new NetworkListNotifications(changes.Add);
        using var manager = new ComSink(notifications, new(INetworkListNotifications.InterfaceId));
        using var networks = new ComSink(notifications, new(INetworkNotifications.InterfaceId));
        using var costs = new ComSink(notifications, new(INetworkCostNotifications.InterfaceId));
        var changeConnectivity = (delegate* unmanaged[Stdcall]<IntPtr, int, int>)(*(IntPtr**)manager.Pointer)[ConnectivityChanged];
        var changeProperty = (delegate* unmanaged[Stdcall]<IntPtr, Guid, int, int>)(*(IntPtr**)networks.Pointer)[NetworkPropertyChanged];
        var changeCost = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, int>)(*(IntPtr**)costs.Pointer)[CostChanged];
        Marshal.ThrowExceptionForHR(changeConnectivity(manager.Pointer, 0));
        Marshal.ThrowExceptionForHR(changeProperty(networks.Pointer, Guid.NewGuid(), 1));
        Marshal.ThrowExceptionForHR(changeCost(costs.Pointer, 1, 0));
        return Expect("Connectivity Networks Cost", string.Join(" ", changes));
    }
}
