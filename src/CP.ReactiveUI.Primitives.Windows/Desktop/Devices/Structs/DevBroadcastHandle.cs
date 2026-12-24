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
/// Contains information about a file system handle.
/// See <a href="https://docs.microsoft.com/en-us/windows/win32/api/dbt/ns-dbt-_dev_broadcast_handle">DEV_BROADCAST_HANDLE structure</a>.
/// </summary>
[System.Diagnostics.DebuggerDisplay("DevBroadcastHandle: {_size}")]
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public readonly struct DevBroadcastHandle : IEquatable<DevBroadcastHandle>
{
    /// <summary>The size of a GUID in bytes.</summary>
    private const int GuidSize = 16;

    /// <summary>The byte offset of the file-system handle, which is aligned to the size of a pointer.</summary>
    private static readonly int HandleOffset = (DeviceBroadcastPayload.HeaderSize + IntPtr.Size - 1) / IntPtr.Size * IntPtr.Size;

    /// <summary>The byte offset of the device notification handle.</summary>
    private static readonly int NotificationHandleOffset = HandleOffset + IntPtr.Size;

    /// <summary>The byte offset of the event GUID.</summary>
    private static readonly int EventGuidOffset = NotificationHandleOffset + IntPtr.Size;

    /// <summary>The byte offset of the name offset.</summary>
    private static readonly int NameOffsetOffset = EventGuidOffset + GuidSize;

    /// <summary>The byte offset of the event data.</summary>
    private static readonly int DataOffset = NameOffsetOffset + sizeof(int);

    /// <summary>The structure size.</summary>
    private readonly int _size;

    /// <summary>The device type.</summary>
    private readonly DeviceBroadcastDeviceType _deviceType;

    /// <summary>The reserved value.</summary>
    private readonly int _reserved;

    /// <summary>The file-system handle.</summary>
    private readonly IntPtr _handle;

    /// <summary>The device notification handle returned by RegisterDeviceNotification.</summary>
    private readonly IntPtr _hdevnotify;

    /// <summary>The GUID for a custom event. Valid only for DBT_CUSTOMEVENT.</summary>
    private readonly Guid _eventguid;

    /// <summary>The offset of an optional string buffer in bytes. Valid only for DBT_CUSTOMEVENT.</summary>
    private readonly int _nameoffset;

    /// <summary>The variable-length data buffer.</summary>
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1, ArraySubType = UnmanagedType.I1)]
    private readonly byte[] _data;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastHandle" /> struct.</summary>
    /// <param name="deviceType">The device type.</param>
    /// <param name="size">The structure size.</param>
    private DevBroadcastHandle(DeviceBroadcastDeviceType deviceType, int size)
    {
        _size = size;
        _deviceType = deviceType;
        _reserved = 0;
        _handle = IntPtr.Zero;
        _hdevnotify = IntPtr.Zero;
        _eventguid = Guid.Empty;
        _nameoffset = 0;
        _data = new byte[1];
    }

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastHandle" /> struct.</summary>
    /// <param name="payload">The copied DEV_BROADCAST_HANDLE structure.</param>
    private DevBroadcastHandle(ReadOnlySpan<byte> payload)
    {
        _size = DeviceBroadcastPayload.Read<int>(payload, DeviceBroadcastPayload.SizeOffset);
        _deviceType = DeviceBroadcastPayload.Read<DeviceBroadcastDeviceType>(payload, DeviceBroadcastPayload.DeviceTypeOffset);
        _reserved = DeviceBroadcastPayload.Read<int>(payload, DeviceBroadcastPayload.ReservedOffset);
        _handle = DeviceBroadcastPayload.Read<IntPtr>(payload, HandleOffset);
        _hdevnotify = DeviceBroadcastPayload.Read<IntPtr>(payload, NotificationHandleOffset);
        _eventguid = DeviceBroadcastPayload.Read<Guid>(payload, EventGuidOffset);
        _nameoffset = DeviceBroadcastPayload.Read<int>(payload, NameOffsetOffset);
        _data = payload.Slice(DataOffset, Math.Max(_size - DataOffset, 0)).ToArray();
    }

    /// <summary>Gets the value of the file-system handle that the event is about.</summary>
    public long Handle => _handle.ToInt64();

    /// <summary>Gets the value of the device notification handle that was returned when the recipient was registered.</summary>
    public long DeviceNotificationHandle => _hdevnotify.ToInt64();

    /// <summary>Gets the GUID of a custom event. It is valid only for <see cref="DeviceChangeEvent.CustomEvent"/>.</summary>
    public Guid EventGuid => _eventguid;

    /// <summary>
    /// Gets the offset of an optional string buffer in bytes.
    /// It is valid only for <see cref="DeviceChangeEvent.CustomEvent"/>, and negative when the event has no string.
    /// </summary>
    public int NameOffset => _nameoffset;

    /// <summary>Compares two values for equality.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns><c>true</c> if the values are equal; otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(DevBroadcastHandle left, DevBroadcastHandle right) => left.Equals(right);

    /// <summary>Compares two values for inequality.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns><c>true</c> if the values are not equal; otherwise <c>false</c>.</returns>
    public static bool operator !=(DevBroadcastHandle left, DevBroadcastHandle right) => !left.Equals(right);

    /// <summary>Factory for an empty DevBroadcastHandle.</summary>
    /// <returns>A DevBroadcastHandle value.</returns>
    public static DevBroadcastHandle Create() => new(DeviceBroadcastDeviceType.Handle, Marshal.SizeOf<DevBroadcastHandle>());

    /// <summary>Gets a copy of the data that the driver sent with a <see cref="DeviceChangeEvent.CustomEvent"/>.</summary>
    /// <returns>The event data, which can end with alignment padding, or an empty array when there is none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte[] GetData() => _data.AsSpan().ToArray();

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is DevBroadcastHandle other && Equals(other);

    /// <inheritdoc />
    public bool Equals(DevBroadcastHandle other) =>
        _size == other._size
        && _deviceType == other._deviceType
        && _reserved == other._reserved
        && _handle == other._handle
        && _hdevnotify == other._hdevnotify
        && _eventguid == other._eventguid
        && _nameoffset == other._nameoffset
        && _data.AsSpan().SequenceEqual(other._data);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(_size, _deviceType, _reserved, _handle, _hdevnotify, _eventguid, _nameoffset, _data.AsSpan().Length);

    /// <summary>Creates a value from a copied DEV_BROADCAST_HANDLE structure.</summary>
    /// <param name="payload">The copied structure.</param>
    /// <returns>The handle event with all of its data.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static DevBroadcastHandle FromPayload(ReadOnlySpan<byte> payload) => new(payload);
}
