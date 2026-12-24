// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>An unordered set of raw input devices.</summary>
[System.Diagnostics.DebuggerDisplay("RawInputDeviceSet: {_mask}")]
internal readonly record struct RawInputDeviceSet
{
    /// <summary>The number of known raw input devices.</summary>
    internal const int DeviceCount = (int)RawInputDevices.ConsumerAudioControl + 1;

    /// <summary>One bit for each device in the set.</summary>
    private readonly int _mask;

    /// <summary>Initializes a new instance of the <see cref="RawInputDeviceSet"/> struct.</summary>
    /// <param name="devices">The devices in the set.</param>
    /// <exception cref="ArgumentException">No device is supplied.</exception>
    /// <exception cref="NotSupportedException">A device is unknown.</exception>
    internal RawInputDeviceSet(RawInputDevices[] devices)
    {
        Throw.IfNull(devices, nameof(devices));
        if (devices.Length == 0)
        {
            throw new ArgumentException("At least one raw input device is required.", nameof(devices));
        }

        var mask = 0;
        foreach (var device in devices)
        {
            if (device is < 0 or > RawInputDevices.ConsumerAudioControl)
            {
                throw new NotSupportedException($"Unknown RawInputDevices: {device}");
            }

            mask |= 1 << (int)device;
        }

        _mask = mask;
    }

    /// <summary>Checks whether a device is in the set.</summary>
    /// <param name="device">The device to look up.</param>
    /// <returns><see langword="true" /> when the device is in the set.</returns>
    internal bool Contains(RawInputDevices device) => (_mask & (1 << (int)device)) != 0;

    /// <summary>Checks whether the set selects the device that generated an input record.</summary>
    /// <param name="header">The header of the input record.</param>
    /// <returns><see langword="true" /> when the device is selected.</returns>
    internal bool Selects(RawInputHeader header) => header.Type == RawInputDeviceTypes.HID
        ? RawInputApi.TryGetDeviceInfo(header.DeviceHandle, out var deviceInfo) && Selects(in deviceInfo)
        : SelectsType(header.Type);

    /// <summary>Checks whether the set selects a device.</summary>
    /// <param name="deviceInfo">The native device information.</param>
    /// <returns><see langword="true" /> when the device is selected.</returns>
    internal bool Selects(in RawInputDeviceInfo deviceInfo) => deviceInfo.Type == RawInputDeviceTypes.HID
        ? SelectsUsage(deviceInfo.HID)
        : SelectsType(deviceInfo.Type);

    /// <summary>Checks whether the set selects a mouse or keyboard.</summary>
    /// <param name="type">The native device type.</param>
    /// <returns><see langword="true" /> when the type is selected.</returns>
    private bool SelectsType(RawInputDeviceTypes type) => type == RawInputDeviceTypes.Mouse
        ? Contains(RawInputDevices.Mouse) || Contains(RawInputDevices.Pointer)
        : Contains(RawInputDevices.Keyboard) || Contains(RawInputDevices.Keypad);

    /// <summary>Checks whether the set selects the top-level collection of a HID device.</summary>
    /// <param name="deviceInfo">The HID device information.</param>
    /// <returns><see langword="true" /> when the collection is selected.</returns>
    private bool SelectsUsage(RawInputDeviceInfoHID deviceInfo)
    {
        for (var index = 0; index < DeviceCount; index++)
        {
            var device = (RawInputDevices)index;
            if (!Contains(device))
            {
                continue;
            }

            var collection = RawInputApi.CreateRawInputDevice(IntPtr.Zero, device);
            if ((ushort)collection.UsagePage == deviceInfo.UsagePage && collection.Usage == deviceInfo.Usage)
            {
                return true;
            }
        }

        return false;
    }
}
