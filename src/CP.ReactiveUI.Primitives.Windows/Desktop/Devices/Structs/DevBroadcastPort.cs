// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs;
#endif
/// <summary>
/// Contains information about a modem, serial, or parallel port.
/// See <a href="https://docs.microsoft.com/en-us/windows/win32/api/dbt/ns-dbt-dev_broadcast_port_w">DEV_BROADCAST_PORT_W structure</a>.
/// </summary>
[System.Diagnostics.DebuggerDisplay("DevBroadcastPort: {Name}")]
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public readonly struct DevBroadcastPort : IEquatable<DevBroadcastPort>
{
    /// <summary>The byte offset of the port name.</summary>
    private const int NameOffset = DeviceBroadcastPayload.HeaderSize;

    /// <summary>The number of characters in the marshalled port name, including the terminating null character.</summary>
    private const int NameCapacity = 255;

    /// <summary>The size of the marshalled structure in bytes, rounded up to the alignment of its members.</summary>
    private const int MarshalledSize = (NameOffset + (NameCapacity * sizeof(char)) + sizeof(int) - 1) / sizeof(int) * sizeof(int);

    /// <summary>The structure size.</summary>
    private readonly int _size;

    /// <summary>The device type.</summary>
    private readonly DeviceBroadcastDeviceType _deviceType;

    /// <summary>The reserved value.</summary>
    private readonly int _reserved;

    /// <summary>The port name.</summary>
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = NameCapacity)]
    private readonly string _name;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastPort" /> struct.</summary>
    /// <param name="deviceType">The device type.</param>
    /// <param name="size">The structure size.</param>
    private DevBroadcastPort(DeviceBroadcastDeviceType deviceType, int size)
    {
        _size = size;
        _deviceType = deviceType;
        _reserved = 0;
        _name = null;
    }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastPort" /> struct.</summary>
    /// <param name="payload">The copied DEV_BROADCAST_PORT_W structure.</param>
    private DevBroadcastPort(ReadOnlySpan<byte> payload)
    {
        _size = DeviceBroadcastPayload.Read<int>(payload, DeviceBroadcastPayload.SizeOffset);
        _deviceType = DeviceBroadcastPayload.Read<DeviceBroadcastDeviceType>(payload, DeviceBroadcastPayload.DeviceTypeOffset);
        _reserved = DeviceBroadcastPayload.Read<int>(payload, DeviceBroadcastPayload.ReservedOffset);
        _name = DeviceBroadcastPayload.ReadText(payload, NameOffset);
    }

    /// <summary>Gets the name of the device.</summary>
    public string Name => _name;

    /// <summary>Compares two values for equality.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns><c>true</c> if the values are equal; otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(DevBroadcastPort left, DevBroadcastPort right) => left.Equals(right);

    /// <summary>Compares two values for inequality.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns><c>true</c> if the values are not equal; otherwise <c>false</c>.</returns>
    public static bool operator !=(DevBroadcastPort left, DevBroadcastPort right) => !left.Equals(right);

    /// <summary>Factory for an empty DevBroadcastPort.</summary>
    /// <returns>A DevBroadcastPort value.</returns>
    public static DevBroadcastPort Create() => new(DeviceBroadcastDeviceType.Port, MarshalledSize);

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is DevBroadcastPort other && Equals(other);

    /// <inheritdoc />
    public bool Equals(DevBroadcastPort other) =>
        _size == other._size
        && _deviceType == other._deviceType
        && _reserved == other._reserved
        && _name == other._name;

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(_size, _deviceType, _reserved, _name);

    /// <summary>Creates a value from a copied DEV_BROADCAST_PORT_W structure.</summary>
    /// <param name="payload">The copied structure.</param>
    /// <returns>The port with its complete name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static DevBroadcastPort FromPayload(ReadOnlySpan<byte> payload) => new(payload);
}
