// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows.Media.Imaging;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif

/// <summary>The pixels of an image from the top row to the bottom row. Each pixel has the bytes blue, green, red and alpha.</summary>
/// <param name="width">The width in pixels.</param>
/// <param name="height">The height in pixels.</param>
/// <param name="pixels">The bytes. The colors are multiplied by the alpha value.</param>
internal sealed unsafe class ThumbnailPixels(int width, int height, byte[] pixels)
{
    /// <summary>The number of bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of bits of a pixel.</summary>
    private const ushort BitsPerPixel = 32;

    /// <summary>The position of the alpha value in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The alpha value of a pixel that is not transparent.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>Half of <see cref="Opaque"/>, so that a division by it rounds to the nearest number.</summary>
    private const int HalfOpaque = 0x7F;

    /// <summary>The resolution that WPF uses for a size in pixels.</summary>
    private const double DotsPerInch = 96;

    /// <summary>The Windows error for a bitmap that cannot be read.</summary>
    private const int InvalidHandle = 6;

    /// <summary>Copies the pixels of a native bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The pixels.</returns>
    /// <exception cref="Win32Exception">The bitmap cannot be read.</exception>
    internal static ThumbnailPixels FromBitmap(SafeHBitmapHandle bitmap)
    {
        var information = default(GdiBitmap);
        _ = Gdi32Api.GetObject(bitmap, sizeof(GdiBitmap), ref information);
        var (width, height) = (information.Width, information.Height);

        // A negative height asks for the top row first. The size is zero when the handle is not valid, and then no line is copied.
        var header = BitmapInfoHeader.Create(width, -height, BitsPerPixel);
        var pixels = new byte[width * height * BytesPerPixel];
        int lines;
        using (var screen = SafeWindowDcHandle.FromDesktop())
        {
            fixed (byte* target = pixels.AsSpan())
            {
                lines = Gdi32Api.GetDIBits(screen, bitmap, 0, (uint)height, (IntPtr)target, ref header, DibColors.RgbColors);
            }
        }

        if (lines == 0)
        {
            throw new Win32Exception(InvalidHandle);
        }

        Normalize(pixels);
        return new(width, height, pixels);
    }

    /// <summary>
    /// Makes the colors match the alpha values. An image without transparency has no alpha values, so all are zero. The documentation does not
    /// say whether the colors are multiplied by the alpha value. A color that is larger than its alpha value shows that they are not.
    /// </summary>
    /// <param name="pixels">The bytes, which are changed.</param>
    internal static void Normalize(Span<byte> pixels)
    {
        var hasAlpha = false;
        var isStraight = false;
        for (var index = 0; index < pixels.Length; index += BytesPerPixel)
        {
            var alpha = pixels[index + AlphaOffset];
            hasAlpha |= alpha != 0;
            isStraight |= Math.Max(Math.Max(pixels[index], pixels[index + 1]), pixels[index + AlphaOffset - 1]) > alpha;
        }

        if (hasAlpha && !isStraight)
        {
            return;
        }

        for (var index = 0; index < pixels.Length; index++)
        {
            var alphaIndex = index | AlphaOffset;
            if (!hasAlpha)
            {
                pixels[alphaIndex] = Opaque;
            }
            else if (index != alphaIndex)
            {
                pixels[index] = (byte)(((pixels[index] * pixels[alphaIndex]) + HalfOpaque) / Opaque);
            }
        }
    }

    /// <summary>Creates a bitmap for Windows Forms and GDI+.</summary>
    /// <returns>The bitmap.</returns>
    internal Bitmap ToBitmap()
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        var data = bitmap.LockBits(new(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bitmap.UnlockBits(data);
        return bitmap;
    }

    /// <summary>Creates an image for WPF.</summary>
    /// <returns>The frozen image.</returns>
    internal BitmapSource ToBitmapSource()
    {
        var image = BitmapSource.Create(width, height, DotsPerInch, DotsPerInch, System.Windows.Media.PixelFormats.Pbgra32, null, pixels, width * BytesPerPixel);
        image.Freeze();
        return image;
    }
}
