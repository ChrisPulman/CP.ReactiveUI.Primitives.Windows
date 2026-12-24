// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Drawing2D;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif
/// <summary>Creates bitmaps that do not depend on the stream of their source image.</summary>
internal static class IndependentBitmap
{
    /// <summary>Copies the pixels and the resolution of an image to a new bitmap.</summary>
    /// <param name="source">The source image, whose stream must still be open.</param>
    /// <returns>A new 32-bit ARGB bitmap that the caller must dispose.</returns>
    internal static Bitmap Copy(Image source)
    {
        Bitmap copy = new(source.Width, source.Height, PixelFormat.Format32bppArgb);
        copy.SetResolution(source.HorizontalResolution, source.VerticalResolution);
        using var graphics = Graphics.FromImage(copy);
        graphics.CompositingMode = CompositingMode.SourceCopy;
        graphics.DrawImage(
            source,
            new(0, 0, source.Width, source.Height),
            0,
            0,
            source.Width,
            source.Height,
            GraphicsUnit.Pixel);
        return copy;
    }
}
