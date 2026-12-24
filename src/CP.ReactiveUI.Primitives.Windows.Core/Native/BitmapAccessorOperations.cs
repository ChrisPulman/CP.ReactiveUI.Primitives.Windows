// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;
using System.Drawing.Imaging;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Composes the operations a bitmap accessor uses to lock a bitmap and to read and write its palette.</summary>
internal sealed class BitmapAccessorOperations
{
    /// <summary>Initializes a new instance of the <see cref="BitmapAccessorOperations"/> class without operations.</summary>
    internal BitmapAccessorOperations()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapAccessorOperations"/> class for a bitmap.</summary>
    /// <param name="bitmap">The bitmap to access.</param>
    internal BitmapAccessorOperations(Bitmap bitmap)
    {
        PixelFormat = bitmap.PixelFormat;
        Lock = mode => bitmap.LockBits(new(0, 0, bitmap.Width, bitmap.Height), mode, bitmap.PixelFormat);
        Unlock = bitmap.UnlockBits;
        ReadPalette = () => bitmap.Palette.Entries;
        WritePalette = colors => WriteBitmapPalette(bitmap, colors);
    }

    /// <summary>Gets the pixel format of the bitmap.</summary>
    internal PixelFormat PixelFormat { get; init; }

    /// <summary>Gets the operation which locks the whole bitmap.</summary>
    internal Func<ImageLockMode, BitmapData> Lock { get; init; }

    /// <summary>Gets the operation which unlocks the bitmap.</summary>
    internal Action<BitmapData> Unlock { get; init; }

    /// <summary>Gets the operation which reads the palette colors.</summary>
    internal Func<Color[]> ReadPalette { get; init; }

    /// <summary>Gets the operation which replaces the palette colors.</summary>
    internal Action<Color[]> WritePalette { get; init; }

    /// <summary>Replaces the first palette colors of a bitmap.</summary>
    /// <param name="bitmap">The bitmap to change.</param>
    /// <param name="colors">The replacement colors.</param>
    private static void WriteBitmapPalette(Bitmap bitmap, Color[] colors)
    {
        var palette = bitmap.Palette;
        Array.Copy(colors, palette.Entries, Math.Min(colors.Length, palette.Entries.Length));
        bitmap.Palette = palette;
    }
}
