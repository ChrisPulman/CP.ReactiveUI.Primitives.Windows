// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>
/// Reactive access to RawInput device information and changes.
/// This class provides an observable stream of device change events, and snapshots of the current devices.
/// </summary>
public static class RawInputDeviceMonitor
{
    /// <summary>The shared raw-input device change streams.</summary>
    private static readonly RawInputStreamCache<RawInputDeviceChangeEventArgs> Streams = new();

    /// <summary>Gets a snapshot of the raw-input devices currently in the system.</summary>
    /// <returns>A point-in-time raw-input device snapshot keyed by device handle.</returns>
    /// <exception cref="Win32Exception">The list of devices cannot be read.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyDictionary<IntPtr, RawInputDeviceInformation> GetDevicesSnapshot() =>
        new ReadOnlyDictionary<IntPtr, RawInputDeviceInformation>(ReadDevices());

    /// <summary>
    /// Observes Raw Input device arrival and removal notifications.
    /// Subscribers that ask for the same devices share one stream. The devices are registered when the first subscriber
    /// arrives and are released when the last subscriber leaves.
    /// </summary>
    /// <param name="devices">The raw input device types to observe, in any order.</param>
    /// <returns>
    /// A shared stream of raw input device change events. An event for a device that Windows can no longer describe holds
    /// only the device handle and is reported whatever the supplied devices are.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="devices"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="devices"/> is empty.</exception>
    /// <exception cref="NotSupportedException"><paramref name="devices"/> contains an unknown device.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RawInputDeviceChangeEventArgs> ObserveDeviceChanges(params RawInputDevices[] devices) => Streams.GetOrAdd(new(devices), Subscribe);

    /// <summary>Resets cached raw-input device monitor state for deterministic tests.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ResetForTesting() => Streams.Clear();

    /// <summary>Subscribes an observer to the changes of a device set.</summary>
    /// <param name="devices">The observed devices.</param>
    /// <param name="observer">The device change observer.</param>
    /// <param name="onStopped">Releases the shared stream.</param>
    /// <returns>The owned subscription.</returns>
    private static IDisposable Subscribe(RawInputDeviceSet devices, IObserver<RawInputDeviceChangeEventArgs> observer, Action onStopped)
    {
        var registration = new RawInputRegistration(RawInputDeviceFlags.DeviceNotify, devices);
        var knownDevices = new KnownDevices(devices);
        return RawInputMonitor.CreateObservation(
            RawInputMonitor.Infrastructure.MessageSource,
            WindowsMessages.WM_INPUT_DEVICE_CHANGE,
            handle =>
            {
                knownDevices.Refresh();
                registration.Register(handle);
            },
            knownDevices.ReadChange,
            () =>
            {
                onStopped();
                registration.Release();
            }).Subscribe(observer);
    }

    /// <summary>Reads the devices from the operating system.</summary>
    /// <returns>The devices by handle.</returns>
    /// <exception cref="Win32Exception">The list of devices cannot be read.</exception>
    private static Dictionary<IntPtr, RawInputDeviceInformation> ReadDevices()
    {
        Dictionary<IntPtr, RawInputDeviceInformation> devices = [];
        foreach (var deviceInformation in RawInputApi.GetAllDevices())
        {
            devices[deviceInformation.Handle] = deviceInformation;
        }

        return devices;
    }

    /// <summary>Remembers the devices of one stream, because Windows cannot describe a device after its removal.</summary>
    /// <param name="selectedDevices">The observed devices.</param>
    private sealed class KnownDevices(RawInputDeviceSet selectedDevices)
    {
        /// <summary>The code in the word parameter of a device arrival message.</summary>
        private const int ArrivalCode = 1;

        /// <summary>The known devices by handle.</summary>
        private Dictionary<IntPtr, RawInputDeviceInformation> _devices = [];

        /// <summary>Reads the current devices.</summary>
        internal void Refresh() => _devices = ReadDevices();

        /// <summary>Reads a device change and updates the known devices.</summary>
        /// <param name="message">The native device notification.</param>
        /// <returns>The device change, or null when the device is not observed.</returns>
        internal RawInputDeviceChangeEventArgs ReadChange(WindowMessage message)
        {
            message.Handled = true;
            var added = message.WParam == ArrivalCode;
            var isKnown = added
                ? AddDevice((nint)message.LParam, out var deviceInformation)
                : RemoveDevice((nint)message.LParam, out deviceInformation);
            return !isKnown || selectedDevices.Selects(deviceInformation.DeviceInfo)
                ? new RawInputDeviceChangeEventArgs { Added = added, DeviceInformation = deviceInformation }
                : null;
        }

        /// <summary>Reads and remembers an added device.</summary>
        /// <param name="handle">The device handle.</param>
        /// <param name="deviceInformation">The device information, which holds only the handle when it cannot be read.</param>
        /// <returns><see langword="true" /> when the information is read.</returns>
        private bool AddDevice(IntPtr handle, out RawInputDeviceInformation deviceInformation)
        {
            if (!RawInputApi.TryGetDeviceInformation(handle, out deviceInformation))
            {
                return false;
            }

            _devices[handle] = deviceInformation;
            return true;
        }

        /// <summary>Forgets a removed device.</summary>
        /// <param name="handle">The device handle.</param>
        /// <param name="deviceInformation">The device information, which holds only the handle when the device is not known.</param>
        /// <returns><see langword="true" /> when the device is known.</returns>
        private bool RemoveDevice(IntPtr handle, out RawInputDeviceInformation deviceInformation)
        {
            if (!_devices.TryGetValue(handle, out deviceInformation))
            {
                deviceInformation = new RawInputDeviceInformation { Handle = handle };
                return false;
            }

            return _devices.Remove(handle);
        }
    }
}
