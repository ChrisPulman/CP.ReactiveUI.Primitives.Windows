// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Imaging;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how 256 by 256 pixel images are found in and decoded from icon streams.</summary>
public sealed class IconStreamTests
{
    /// <summary>The size of the icon directory header, in bytes.</summary>
    private const int HeaderSize = 6;

    /// <summary>The size of one icon directory entry, in bytes.</summary>
    private const int EntrySize = 16;

    /// <summary>The offset of the image size field in an icon directory entry.</summary>
    private const int ImageSizeFieldOffset = 8;

    /// <summary>The offset of the image offset field in an icon directory entry.</summary>
    private const int ImageOffsetFieldOffset = 12;

    /// <summary>The synthetic encoded image.</summary>
    private static readonly byte[] EncodedImage = [One, Two, Three, Four, Five];

    /// <summary>Verifies that the first entry with zero dimensions is found, also when the stream returns single bytes.</summary>
    /// <param name="readsSingleBytes">A value indicating whether each read returns one byte.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task FindVistaImage_ReadsWholeStreamAsync(bool readsSingleBytes)
    {
        var iconBytes = CreateIconBytes((Sixteen, Sixteen), (Zero, Sixteen), (Zero, Zero));

        await Assert.That(FindImage(iconBytes, readsSingleBytes)).IsEquivalentTo(EncodedImage);
    }

    /// <summary>Verifies that streams without a complete 256 by 256 pixel entry have no image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindVistaImage_ReturnsEmptySegmentForMissingOrIncompleteImageAsync()
    {
        var smallOnly = CreateIconBytes((Sixteen, Sixteen));
        var complete = CreateIconBytes((Zero, Zero));
        var negativeOffset = CreateIconBytes((Zero, Zero));
        BitConverter.GetBytes(-One).CopyTo(negativeOffset, HeaderSize + ImageOffsetFieldOffset);

        await Assert.That(FindImage([], readsSingleBytes: false)).IsEmpty();
        await Assert.That(FindImage(smallOnly, readsSingleBytes: false)).IsEmpty();
        await Assert.That(FindImage(complete, readsSingleBytes: false)).IsEquivalentTo(EncodedImage);
        await Assert.That(FindImage(Truncate(complete, HeaderSize - One), readsSingleBytes: false)).IsEmpty();
        await Assert.That(FindImage(Truncate(complete, HeaderSize + EntrySize - One), readsSingleBytes: false)).IsEmpty();
        await Assert.That(FindImage(Truncate(complete, complete.Length - One), readsSingleBytes: false)).IsEmpty();
        await Assert.That(FindImage(negativeOffset, readsSingleBytes: false)).IsEmpty();
    }

    /// <summary>Verifies that incomplete icon data gives no bitmap instead of an exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractVistaIcon_ReturnsNullForTruncatedDirectoryAsync()
    {
        using var bitmap = ExtractIcon(Truncate(CreateIconBytes((Zero, Zero)), HeaderSize + One));

        await Assert.That(bitmap).IsNull();
    }

    /// <summary>Verifies that an image that cannot be decoded gives no bitmap instead of an exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractVistaIcon_ReturnsNullForAnUnreadableImageAsync()
    {
        using var bitmap = ExtractIcon(CreateIconBytes((Zero, Zero)));

        await Assert.That(bitmap).IsNull();
    }

    /// <summary>Verifies that an extracted bitmap can be used after its source data is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractVistaIcon_ReturnsIndependentBitmapAsync()
    {
        using var extracted = ExtractIcon(CreateIconFile(TwoHundredFiftySix, Color.Blue));
        Rectangle bounds = new(Zero, Zero, TwoHundredFiftySix, TwoHundredFiftySix);
        using var converted = extracted.Clone(bounds, PixelFormat.Format24bppRgb);

        await Assert.That(extracted.PixelFormat).IsEqualTo(PixelFormat.Format32bppArgb);
        await Assert.That(extracted.GetPixel(Ten, Ten).ToArgb()).IsEqualTo(Color.Blue.ToArgb());
        await Assert.That(converted.GetPixel(Ten, Ten).ToArgb()).IsEqualTo(Color.Blue.ToArgb());
        await Assert.That(GetPngLength(extracted)).IsGreaterThan(Zero);
    }

    /// <summary>Verifies that an app logo can be returned as an icon that owns its image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAppLogoFromProcessPath_ReturnsIconAsync()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"cp-reactive-logo-icon-{Guid.NewGuid():N}"));
        try
        {
            using (var logo = CreateSolidBitmap(ThirtyTwo, Color.Red))
            {
                logo.Save(Path.Combine(directory.FullName, "Logo.png"), ImageFormat.Png);
            }

            WriteManifest(directory.FullName);

            using var icon = Icons.IconHelper.GetAppLogoFromProcessPath(
                Path.Combine(directory.FullName, "app.exe"),
                default(Icon),
                Hundred);

            await Assert.That(icon).IsNotNull();
            using var image = icon.ToBitmap();
            await Assert.That(icon.Size).IsEqualTo(new(ThirtyTwo, ThirtyTwo));
            await Assert.That(image.GetPixel(Ten, Ten).ToArgb()).IsEqualTo(Color.Red.ToArgb());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Verifies that an app logo keeps its pixels and resolution after its file is deleted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAppLogoFromProcessPath_ReturnsIndependentBitmapAsync()
    {
        const float resolution = 120F;
        const float resolutionTolerance = 0.1F;
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"cp-reactive-logo-copy-{Guid.NewGuid():N}"));
        try
        {
            var logoPath = Path.Combine(directory.FullName, "Logo.png");
            using (var logo = CreateSolidBitmap(Sixteen, Color.Red))
            {
                logo.SetResolution(resolution, resolution);
                logo.Save(logoPath, ImageFormat.Png);
            }

            WriteManifest(directory.FullName);

            using var loaded = Icons.IconHelper.GetAppLogoFromProcessPath(
                Path.Combine(directory.FullName, "app.exe"),
                default(Bitmap),
                Hundred);
            File.Delete(logoPath);

            await Assert.That(loaded.GetPixel(One, One).ToArgb()).IsEqualTo(Color.Red.ToArgb());
            await Assert.That(Math.Abs(loaded.HorizontalResolution - resolution)).IsLessThan(resolutionTolerance);
            await Assert.That(GetPngLength(loaded)).IsGreaterThan(Zero);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Finds the encoded image in icon data.</summary>
    /// <param name="iconBytes">The icon data.</param>
    /// <param name="readsSingleBytes">A value indicating whether each read returns one byte.</param>
    /// <returns>The encoded image, or an empty array when no image is found.</returns>
    private static byte[] FindImage(byte[] iconBytes, bool readsSingleBytes)
    {
        using var stream = new PartialReadStream(iconBytes, readsSingleBytes);
        return stream.FindVistaImage().AsSpan().ToArray();
    }

    /// <summary>Extracts an icon from a stream that returns single bytes and is closed afterwards.</summary>
    /// <param name="iconBytes">The icon data.</param>
    /// <returns>The extracted bitmap, or <see langword="null" />.</returns>
    private static Bitmap ExtractIcon(byte[] iconBytes)
    {
        using var stream = new PartialReadStream(iconBytes, readsSingleBytes: true);
        return stream.ExtractVistaIcon();
    }

    /// <summary>Creates an icon file with one image.</summary>
    /// <param name="size">The image width and height.</param>
    /// <param name="color">The image color.</param>
    /// <returns>The icon file bytes.</returns>
    private static byte[] CreateIconFile(int size, Color color)
    {
        using var source = CreateSolidBitmap(size, color);
        using var iconData = new MemoryStream();
        Icons.IconFileWriter.WriteIconFile(iconData, [source]);
        return iconData.ToArray();
    }

    /// <summary>Encodes a bitmap as PNG.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The number of encoded bytes.</returns>
    private static long GetPngLength(Bitmap bitmap)
    {
        using var encoded = new MemoryStream();
        bitmap.Save(encoded, ImageFormat.Png);
        return encoded.Length;
    }

    /// <summary>Copies the start of a byte array.</summary>
    /// <param name="data">The source bytes.</param>
    /// <param name="length">The number of bytes to copy.</param>
    /// <returns>The copied bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] Truncate(byte[] data, int length) => data.AsSpan(0, length).ToArray();

    /// <summary>Creates icon data whose entries all refer to the synthetic image.</summary>
    /// <param name="sizes">The width and height bytes of each entry.</param>
    /// <returns>The icon data.</returns>
    private static byte[] CreateIconBytes(params (int Width, int Height)[] sizes)
    {
        var imageOffset = HeaderSize + (EntrySize * sizes.Length);
        var iconBytes = new byte[imageOffset + EncodedImage.Length];
        iconBytes[Two] = One;
        iconBytes[Four] = (byte)sizes.Length;
        for (var index = 0; index < sizes.Length; index++)
        {
            var entryOffset = HeaderSize + (EntrySize * index);
            iconBytes[entryOffset] = (byte)sizes[index].Width;
            iconBytes[entryOffset + One] = (byte)sizes[index].Height;
            BitConverter.GetBytes(EncodedImage.Length).CopyTo(iconBytes, entryOffset + ImageSizeFieldOffset);
            BitConverter.GetBytes(imageOffset).CopyTo(iconBytes, entryOffset + ImageOffsetFieldOffset);
        }

        EncodedImage.CopyTo(iconBytes, imageOffset);
        return iconBytes;
    }

    /// <summary>Creates a square bitmap with one color.</summary>
    /// <param name="size">The width and height.</param>
    /// <param name="color">The color.</param>
    /// <returns>The created bitmap.</returns>
    private static Bitmap CreateSolidBitmap(int size, Color color)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(color);
        return bitmap;
    }

    /// <summary>Writes a package manifest that declares the test logo.</summary>
    /// <param name="directory">The package directory.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteManifest(string directory) =>
        File.WriteAllText(
            Path.Combine(directory, "AppxManifest.xml"),
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10">
              <Properties>
                <Logo>Logo.png</Logo>
              </Properties>
            </Package>
            """);

    /// <summary>A stream that can return fewer bytes than requested.</summary>
    /// <param name="data">The stream data.</param>
    /// <param name="readsSingleBytes">A value indicating whether each read returns at most one byte.</param>
    private sealed class PartialReadStream(byte[] data, bool readsSingleBytes) : MemoryStream(data)
    {
        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) =>
            base.Read(buffer, offset, readsSingleBytes ? Math.Min(count, One) : count);
    }
}
