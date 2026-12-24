// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies bitmap header sizes, mask layouts, and color-space identifiers.</summary>
public sealed class BitmapLayoutTests
{
    /// <summary>Defines the size of a BITMAPFILEHEADER.</summary>
    private const int FileHeaderSize = 14;

    /// <summary>Defines the size of three DWORD color masks.</summary>
    private const int ColorMaskSize = 12;

    /// <summary>Defines the size of a color table entry.</summary>
    private const int ColorEntrySize = 4;

    /// <summary>Verifies every DIB header aligns each row to a DWORD.</summary>
    /// <param name="width">The bitmap width.</param>
    /// <param name="height">The bitmap height.</param>
    /// <param name="bitsPerPixel">The color depth.</param>
    /// <param name="expected">The expected image size.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(3, 2, 24, 24U)]
    [Arguments(3, -2, 24, 24U)]
    [Arguments(1, 1, 1, 4U)]
    [Arguments(33, 2, 1, 16U)]
    [Arguments(9, 3, 4, 24U)]
    [Arguments(5, 2, 8, 16U)]
    [Arguments(3, 2, 16, 16U)]
    [Arguments(3, 2, 32, 24U)]
    [Arguments(0, 2, 32, 0U)]
    public async Task Create_AlignsEachRowToDoubleWordAsync(int width, int height, int bitsPerPixel, uint expected)
    {
        var depth = checked((ushort)bitsPerPixel);
        await Assert.That(BitmapInfoHeader.Create(width, height, depth).SizeImage).IsEqualTo(expected);
        await Assert.That(BitmapV4Header.Create(width, height, depth).SizeImage).IsEqualTo(expected);
        await Assert.That(BitmapV5Header.Create(width, height, depth).SizeImage).IsEqualTo(expected);
    }

    /// <summary>Verifies an image that does not fit the native size field is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_ImageSizeAboveNativeLimit_ThrowsAsync() =>
        await Assert.That(static () => BitmapInfoHeader.Create(1, int.MinValue, 1)).Throws<OverflowException>();

    /// <summary>Verifies a file header covers the color table that the color depth implies.</summary>
    /// <param name="bitsPerPixel">The color depth.</param>
    /// <param name="colorsUsed">The declared color count.</param>
    /// <param name="expectedColors">The expected color table length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(8, 256U, 256)]
    [Arguments(8, 0U, 256)]
    [Arguments(4, 0U, 16)]
    [Arguments(1, 0U, 2)]
    [Arguments(8, 10U, 10)]
    [Arguments(24, 0U, 0)]
    [Arguments(0, 0U, 0)]
    public async Task BitmapFileHeader_IncludesColorTableInOffsetAndSizeAsync(int bitsPerPixel, uint colorsUsed, int expectedColors)
    {
        var depth = checked((ushort)bitsPerPixel);
        var infoHeader = BitmapInfoHeader.Create(ColorEntrySize, 1, depth) with { ColorsUsed = colorsUsed };
        var v5Header = BitmapV5Header.Create(ColorEntrySize, 1, depth) with { ColorsUsed = colorsUsed };
        var infoOffset = FileHeaderSize + Marshal.SizeOf<BitmapInfoHeader>() + (expectedColors * ColorEntrySize);
        var v5Offset = FileHeaderSize + Marshal.SizeOf<BitmapV5Header>() + (expectedColors * ColorEntrySize);

        await Assert.That(BitmapFileHeader.Create(infoHeader).OffsetToBitmapBits).IsEqualTo(infoOffset);
        await Assert.That(BitmapFileHeader.Create(infoHeader).Size).IsEqualTo(infoOffset + (int)infoHeader.SizeImage);
        await Assert.That(BitmapFileHeader.Create(v5Header).OffsetToBitmapBits).IsEqualTo(v5Offset);
        await Assert.That(BitmapFileHeader.Create(v5Header).Size).IsEqualTo(v5Offset + (int)v5Header.SizeImage);
    }

    /// <summary>Verifies the masks that follow a BITMAPINFOHEADER are counted, and the V5 masks are not counted twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapFileHeader_CountsSeparateColorMasksAsync()
    {
        const ushort Depth = 32;
        var infoHeader = BitmapInfoHeader.Create(1, 1, Depth) with { Compression = BitmapCompressionMethods.BI_BITFIELDS };
        var v5Header = BitmapV5Header.Create(1, 1, Depth) with { Compression = BitmapCompressionMethods.BI_BITFIELDS };
        var infoFile = BitmapFileHeader.Create(infoHeader);
        var v5File = BitmapFileHeader.Create(v5Header);

        await Assert.That(infoFile.OffsetToBitmapBits).IsEqualTo(FileHeaderSize + (int)infoHeader.Size + ColorMaskSize);
        await Assert.That(infoFile.Size).IsEqualTo(infoFile.OffsetToBitmapBits + (int)infoHeader.SizeImage);
        await Assert.That(v5File.OffsetToBitmapBits).IsEqualTo(FileHeaderSize + (int)v5Header.Size);
        await Assert.That(v5File.Size).IsEqualTo(v5File.OffsetToBitmapBits + (int)v5Header.SizeImage);
    }

    /// <summary>Verifies the masks are stored as the red, green, and blue DWORD values of a DIB.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitfieldColorMask_StoresRedGreenBlueDoubleWordsAsync()
    {
        BitfieldColorMask[] masks = [new()];
        var values = MemoryMarshal.Cast<BitfieldColorMask, uint>(masks.AsSpan()).ToArray();
        uint[] expected = [0x00FF0000U, 0x0000FF00U, 0x000000FFU];

        await Assert.That(string.Join(",", values)).IsEqualTo(string.Join(",", expected));
    }

    /// <summary>Verifies the profile color spaces use their wingdi.h values.</summary>
    /// <param name="colorSpace">The color space.</param>
    /// <param name="expected">The four character codes of the value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ColorSpace.PROFILE_LINKED, "LINK")]
    [Arguments(ColorSpace.PROFILE_EMBEDDED, "MBED")]
    [Arguments(ColorSpace.LCS_sRGB, "sRGB")]
    [Arguments(ColorSpace.LCS_WINDOWS_COLOR_SPACE, "Win ")]
    public async Task ColorSpace_ProfileValuesMatchWindowsSdkAsync(ColorSpace colorSpace, string expected)
    {
        var bytes = BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder((int)colorSpace));

        await Assert.That(Encoding.ASCII.GetString(bytes)).IsEqualTo(expected);
    }

    /// <summary>Verifies the bitmap metadata exposes every BITMAP field that GetObject fills.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GdiBitmap_ExposesStrideDepthAndBitsAsync()
    {
        const int Width = 3;
        const int Height = 2;
        const int Stride = 12;
        const short Planes = 1;
        const short Depth = 32;
        const int Bits = 0x1234;
        const int DepthOffset = 18;
        const int BitsOffset = 24;
        var is64Bit = IntPtr.Size == sizeof(long);
        var memory = Marshal.AllocHGlobal(Marshal.SizeOf<GdiBitmap>());
        try
        {
            Marshal.StructureToPtr(default(GdiBitmap), memory, fDeleteOld: false);
            Marshal.WriteInt32(memory, sizeof(int), Width);
            Marshal.WriteInt32(memory, sizeof(int) * Height, Height);
            Marshal.WriteInt32(memory, Stride, Stride);
            Marshal.WriteInt16(memory, DepthOffset - sizeof(short), Planes);
            Marshal.WriteInt16(memory, DepthOffset, Depth);
            Marshal.WriteIntPtr(memory, is64Bit ? BitsOffset : BitsOffset - sizeof(int), new(Bits));
            var bitmap = Marshal.PtrToStructure<GdiBitmap>(memory);

            await Assert.That(bitmap.Width).IsEqualTo(Width);
            await Assert.That(bitmap.Height).IsEqualTo(Height);
            await Assert.That(bitmap.WidthBytes).IsEqualTo(Stride);
            await Assert.That(bitmap.Planes).IsEqualTo(Planes);
            await Assert.That(bitmap.BitsPixel).IsEqualTo(Depth);
            await Assert.That(bitmap.ToBitsPointer()).IsEqualTo(new(Bits));
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }
}
