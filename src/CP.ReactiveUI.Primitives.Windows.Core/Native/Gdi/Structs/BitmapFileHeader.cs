// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs;

/// <summary>Contains information about the type, size, and layout of a DIB file.</summary>
[System.Diagnostics.DebuggerDisplay("BitmapFileHeader: {FileType}")]
[StructLayout(LayoutKind.Explicit, Pack = 2)]
public struct BitmapFileHeader : IEquatable<BitmapFileHeader>
{
    /// <summary>Bitmap file signature.</summary>
    private const short BitmapSignature = 19_778;

    /// <summary>Gets the file type; it must be BM.</summary>
    [field: FieldOffset(0)]
    public short FileType { get; private set; }

    /// <summary>Gets the size, in bytes, of the bitmap file.</summary>
    [field: FieldOffset(2)]
    public int Size { get; private set; }

    /// <summary>Gets the offset, in bytes, from the beginning of the BITMAPFILEHEADER structure to the bitmap bits.</summary>
    [field: FieldOffset(10)]
    public int OffsetToBitmapBits { get; private set; }

    /// <summary>Gets or sets the first reserved field.</summary>
    [field: FieldOffset(6)]
    private short Reserved1 { get; set; }

    /// <summary>Gets or sets the second reserved field.</summary>
    [field: FieldOffset(8)]
    private short Reserved2 { get; set; }

    /// <summary>Create a BitmapFileHeader which needs a BitmapV5Header to calculate the values.</summary>
    /// <param name="bitmapV5Header">The bitmap V5 header.</param>
    /// <returns>The calculated bitmap file header.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static BitmapFileHeader Create(BitmapV5Header bitmapV5Header) =>
        Create(
            bitmapV5Header.Size,
            bitmapV5Header.BitCount,
            bitmapV5Header.ColorsUsed,
            bitmapV5Header.Compression,
            bitmapV5Header.SizeImage);

    /// <summary>Create a BitmapFileHeader which needs a BitmapInfoHeader to calculate the values.</summary>
    /// <param name="bitmapInfoHeader">The bitmap information header.</param>
    /// <returns>The calculated bitmap file header.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static BitmapFileHeader Create(BitmapInfoHeader bitmapInfoHeader) =>
        Create(
            bitmapInfoHeader.Size,
            bitmapInfoHeader.BitCount,
            bitmapInfoHeader.ColorsUsed,
            bitmapInfoHeader.Compression,
            bitmapInfoHeader.SizeImage);

    /// <summary>Determines whether two bitmap file headers are equal.</summary>
    /// <param name="left">The left header.</param>
    /// <param name="right">The right header.</param>
    /// <returns><see langword="true" /> when both headers are equal; otherwise, <see langword="false" />.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(BitmapFileHeader left, BitmapFileHeader right) => left.Equals(right);

    /// <summary>Determines whether two bitmap file headers are not equal.</summary>
    /// <param name="left">The left header.</param>
    /// <param name="right">The second header.</param>
    /// <returns><see langword="true" /> when the headers are not equal; otherwise, <see langword="false" />.</returns>
    public static bool operator !=(BitmapFileHeader left, BitmapFileHeader right) => !left.Equals(right);

    /// <inheritdoc />
    public readonly bool Equals(BitmapFileHeader other) =>
        FileType == other.FileType
        && Size == other.Size
        && Reserved1 == other.Reserved1
        && Reserved2 == other.Reserved2
        && OffsetToBitmapBits == other.OffsetToBitmapBits;

    /// <inheritdoc />
    public override readonly bool Equals(object obj) =>
        obj is BitmapFileHeader other && Equals(other);

    /// <inheritdoc />
    public override readonly int GetHashCode() => typeof(BitmapFileHeader).GetHashCode();

    /// <summary>Creates a file header from the layout values of a DIB header.</summary>
    /// <param name="headerSize">The size of the DIB header, in bytes.</param>
    /// <param name="bitsPerPixel">The number of bits per pixel.</param>
    /// <param name="colorsUsed">The number of color table entries, or zero for the maximum of the color depth.</param>
    /// <param name="compression">The bitmap compression mode.</param>
    /// <param name="imageSize">The size of the pixels, in bytes.</param>
    /// <returns>The calculated bitmap file header.</returns>
    private static BitmapFileHeader Create(
        uint headerSize,
        ushort bitsPerPixel,
        uint colorsUsed,
        BitmapCompressionMethods compression,
        uint imageSize)
    {
        checked
        {
            var pixelOffset = BitmapMemoryLayout.GetFilePixelOffset(
                (uint)Marshal.SizeOf<BitmapFileHeader>(),
                headerSize,
                bitsPerPixel,
                colorsUsed,
                compression);
            return new() { FileType = BitmapSignature, Size = (int)(pixelOffset + imageSize), OffsetToBitmapBits = (int)pixelOffset };
        }
    }
}
