// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for audio devices, volumes, networks and wireless networks. A computer without the hardware reports a Windows error.</summary>
internal static class AudioNetworkAotChecks
{
    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Audio devices", static () => Read(static () => $"{AudioDevices.GetDevices(AudioDeviceKind.Output, AudioDeviceStates.All).Count} devices")),
        new("Audio device changes", static () => Observe(AudioDevices.ObserveChanges())),
        new("Audio device callback", ReceiveDeviceNotification),
        new("Audio volume", static () => Read(static () => $"{AudioTarget.DefaultOutput.GetVolume()?.Percent} %, unknown device: {AudioTarget.ForDevice("unknown").TryStepUp()}")),
        new("Audio volume changes", static () => Observe(AudioTarget.DefaultOutput.ObserveVolume())),
        new("Audio volume callback", ReceiveVolumeNotification),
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

    /// <summary>Registers for native notifications and ends the registration.</summary>
    /// <typeparam name="T">The event type.</typeparam>
    /// <param name="stream">The notifications.</param>
    /// <returns>The first value, or the Windows error of a computer without the hardware.</returns>
    /// <exception cref="InvalidOperationException">The stream failed with another exception.</exception>
    private static string Observe<T>(IObservable<T> stream)
    {
        var result = "registered";
        Exception failure = null;
        stream.Subscribe(value => result = $"{value}", error => failure = error).Dispose();
        return failure switch
        {
            null => result,
            System.ComponentModel.Win32Exception error => $"Windows error {error.NativeErrorCode}",
            _ => throw new InvalidOperationException("The registration failed.", failure),
        };
    }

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
