// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
#endif
/// <summary>
/// Information on device changes. The structure that accompanies the message is copied when the event is created,
/// so the event can be used after the window message has been processed.
/// </summary>
[System.Diagnostics.DebuggerDisplay("DeviceNotificationEvent: {EventType}")]
public class DeviceNotificationEvent
{
    /// <summary>The copied device broadcast structure, or <see langword="null"/> when the event has none.</summary>
    private readonly byte[] _payload;

    /// <summary>The device broadcast header.</summary>
    private readonly DevBroadcastHeader _devBroadcastHeader;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Devices.DeviceNotificationEvent" /> class from a WM_DEVICECHANGE message.</summary>
    /// <param name="wordParam">The word parameter.</param>
    /// <param name="longParam">The long parameter, or zero for an event without a device broadcast structure.</param>
    public DeviceNotificationEvent(IntPtr wordParam, IntPtr longParam)
    {
        EventType = (DeviceChangeEvent)checked((uint)wordParam.ToInt32());
        if (longParam == IntPtr.Zero)
        {
            return;
        }

        _payload = DeviceBroadcastPayload.Copy(longParam);
        _devBroadcastHeader = DeviceBroadcastPayload.Read<DevBroadcastHeader>(_payload, DeviceBroadcastPayload.SizeOffset);
    }

    /// <summary>Gets the type of the event.</summary>
    public DeviceChangeEvent EventType { get; }

    /// <summary>Test if the message is a certain DeviceBroadcastDeviceType.</summary>
    /// <param name="deviceBroadcastDeviceType">The device broadcast device type.</param>
    /// <returns><c>true</c> if the message has a structure of the requested type; otherwise <c>false</c>.</returns>
    public bool Is(DeviceBroadcastDeviceType deviceBroadcastDeviceType) =>
        _payload is not null && _devBroadcastHeader.DeviceType == deviceBroadcastDeviceType;

    /// <summary>Tries to get the DevBroadcastVolume.</summary>
    /// <param name="devBroadcastVolume">The DevBroadcastVolume value.</param>
    /// <returns><c>true</c> if the value could be converted; otherwise <c>false</c>.</returns>
    public bool TryGetDevBroadcastVolume(out DevBroadcastVolume devBroadcastVolume)
    {
        if (!Is(DeviceBroadcastDeviceType.Volume))
        {
            devBroadcastVolume = default;
            return false;
        }

        devBroadcastVolume = DeviceBroadcastPayload.Read<DevBroadcastVolume>(_payload, DeviceBroadcastPayload.SizeOffset);
        return true;
    }

    /// <summary>Tries to get the DevBroadcastDeviceInterface.</summary>
    /// <param name="devBroadcastDeviceInterface">The DevBroadcastDeviceInterface value.</param>
    /// <returns><c>true</c> if the value could be converted; otherwise <c>false</c>.</returns>
    public bool TryGetDevBroadcastDeviceInterface(out DevBroadcastDeviceInterface devBroadcastDeviceInterface)
    {
        if (!Is(DeviceBroadcastDeviceType.DeviceInterface))
        {
            devBroadcastDeviceInterface = default;
            return false;
        }

        devBroadcastDeviceInterface = DevBroadcastDeviceInterface.FromPayload(_payload);
        return true;
    }

    /// <summary>Tries to get the DevBroadcastPort.</summary>
    /// <param name="devBroadcastPort">The DevBroadcastPort value.</param>
    /// <returns><c>true</c> if the value could be converted; otherwise <c>false</c>.</returns>
    public bool TryGetDevBroadcastPort(out DevBroadcastPort devBroadcastPort)
    {
        if (!Is(DeviceBroadcastDeviceType.Port))
        {
            devBroadcastPort = default;
            return false;
        }

        devBroadcastPort = DevBroadcastPort.FromPayload(_payload);
        return true;
    }

    /// <summary>Tries to get the DevBroadcastHandle.</summary>
    /// <param name="devBroadcastHandle">The DevBroadcastHandle value.</param>
    /// <returns><c>true</c> if the value could be converted; otherwise <c>false</c>.</returns>
    public bool TryGetDevBroadcastHandle(out DevBroadcastHandle devBroadcastHandle)
    {
        if (!Is(DeviceBroadcastDeviceType.Handle))
        {
            devBroadcastHandle = default;
            return false;
        }

        devBroadcastHandle = DevBroadcastHandle.FromPayload(_payload);
        return true;
    }
}
