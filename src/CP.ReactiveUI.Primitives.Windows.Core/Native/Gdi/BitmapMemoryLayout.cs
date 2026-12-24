// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi;

/// <summary>Computes the byte sizes and offsets of a device-independent bitmap.</summary>
internal static class BitmapMemoryLayout
{
    /// <summary>Number of bits in a byte.</summary>
    private const long BitsPerByte = 8L;

    /// <summary>Number of padding bits that round a row up to a whole DWORD.</summary>
    private const long RowPaddingBits = 31L;

    /// <summary>Number of bytes in a color table entry or a color mask.</summary>
    private const uint DoubleWordSize = 4U;

    /// <summary>Number of color masks that follow a BITMAPINFOHEADER with bitfield compression.</summary>
    private const uint ColorMaskCount = 3U;

    /// <summary>Largest color depth that uses a color table.</summary>
    private const ushort MaximumIndexedBitsPerPixel = 8;

    /// <summary>Computes the size of the uncompressed pixels, with each row aligned to a DWORD.</summary>
    /// <param name="width">The width of the bitmap, in pixels.</param>
    /// <param name="height">The height of the bitmap, in pixels; a negative value is a top-down bitmap.</param>
    /// <param name="bitsPerPixel">The number of bits per pixel.</param>
    /// <returns>The size of the pixels, in bytes.</returns>
    internal static uint GetImageSize(int width, int height, ushort bitsPerPixel) =>
        checked((uint)((((width * (long)bitsPerPixel) + RowPaddingBits) & ~RowPaddingBits) / BitsPerByte * Math.Abs((long)height)));

    /// <summary>Computes the offset from the start of a bitmap file to the pixels.</summary>
    /// <param name="fileHeaderSize">The size of the BITMAPFILEHEADER, in bytes.</param>
    /// <param name="headerSize">The size of the DIB header, in bytes.</param>
    /// <param name="bitsPerPixel">The number of bits per pixel.</param>
    /// <param name="colorsUsed">The number of color table entries, or zero for the maximum of the color depth.</param>
    /// <param name="compression">The bitmap compression mode.</param>
    /// <returns>The offset of the pixels, in bytes.</returns>
    internal static uint GetFilePixelOffset(
        uint fileHeaderSize,
        uint headerSize,
        ushort bitsPerPixel,
        uint colorsUsed,
        BitmapCompressionMethods compression)
    {
        checked
        {
            var colorTableSize = GetColorTableLength(bitsPerPixel, colorsUsed) * DoubleWordSize;
            var hasSeparateMasks =
                compression == BitmapCompressionMethods.BI_BITFIELDS
                && headerSize == (uint)Marshal.SizeOf<BitmapInfoHeader>();
            var colorMaskSize = hasSeparateMasks ? ColorMaskCount * DoubleWordSize : 0U;
            return fileHeaderSize + headerSize + colorMaskSize + colorTableSize;
        }
    }

    /// <summary>Gets the number of entries in the color table.</summary>
    /// <param name="bitsPerPixel">The number of bits per pixel.</param>
    /// <param name="colorsUsed">The number of color table entries, or zero for the maximum of the color depth.</param>
    /// <returns>The number of color table entries.</returns>
    private static uint GetColorTableLength(ushort bitsPerPixel, uint colorsUsed) =>
        colorsUsed == 0U && bitsPerPixel is > 0 and <= MaximumIndexedBitsPerPixel
            ? 1U << bitsPerPixel
            : colorsUsed;
}
