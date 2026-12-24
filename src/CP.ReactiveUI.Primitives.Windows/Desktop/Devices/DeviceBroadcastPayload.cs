// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
#endif
/// <summary>Copies and reads the DEV_BROADCAST structures that accompany WM_DEVICECHANGE messages.</summary>
internal static class DeviceBroadcastPayload
{
    /// <summary>The size of DEV_BROADCAST_HDR, which starts every device broadcast structure.</summary>
    internal const int HeaderSize = sizeof(int) * 3;

    /// <summary>The byte offset of the structure size.</summary>
    internal const int SizeOffset = 0;

    /// <summary>The byte offset of the device type.</summary>
    internal const int DeviceTypeOffset = sizeof(int);

    /// <summary>The byte offset of the reserved value.</summary>
    internal const int ReservedOffset = sizeof(int) * 2;

    /// <summary>The smallest copy, which holds the fixed part of every device broadcast structure.</summary>
    private const int MinimumLength = 64;

    /// <summary>Copies a device broadcast structure into managed memory.</summary>
    /// <param name="pointer">The address of the structure.</param>
    /// <returns>The bytes covered by the size in the header, followed by zeros up to the minimum length.</returns>
    internal static byte[] Copy(IntPtr pointer)
    {
        var size = Math.Max(Marshal.ReadInt32(pointer), HeaderSize);
        var payload = new byte[Math.Max(size, MinimumLength)];
        Marshal.Copy(pointer, payload, 0, size);
        return payload;
    }

    /// <summary>Reads a value from a payload.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="payload">The copied structure.</param>
    /// <param name="offset">The byte offset of the value.</param>
    /// <returns>The value at the offset.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static T Read<T>(ReadOnlySpan<byte> payload, int offset)
        where T : unmanaged =>
        MemoryMarshal.Read<T>(payload.Slice(offset));

    /// <summary>Writes a value to a payload.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="payload">The structure to change.</param>
    /// <param name="offset">The byte offset of the value.</param>
    /// <param name="value">The value to write.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Write<T>(Span<byte> payload, int offset, T value)
        where T : unmanaged =>
        MemoryMarshal.Cast<byte, T>(payload.Slice(offset))[0] = value;

    /// <summary>Reads the text that ends a payload.</summary>
    /// <param name="payload">The copied structure.</param>
    /// <param name="offset">The byte offset of the text.</param>
    /// <returns>The text before the first null character, or all of it when there is none.</returns>
    internal static string ReadText(ReadOnlySpan<byte> payload, int offset)
    {
        var text = MemoryMarshal.Cast<byte, char>(payload.Slice(offset));
        var length = text.IndexOf('\0');
        return SpanText.Create(length < 0 ? text : text.Slice(0, length));
    }
}
