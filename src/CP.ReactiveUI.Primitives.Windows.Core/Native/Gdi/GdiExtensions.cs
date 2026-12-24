// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;
using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi;

/// <summary>Provides extensions for GDI types.</summary>
public static class GdiExtensions
{
    /// <summary>Provides bitmap-specific GDI handle helpers.</summary>
    /// <param name="bitmap">The bitmap to extend.</param>
    extension(Bitmap bitmap)
    {
        /// <summary>Gets a SafeHBitmapHandle so callers can use automatic HBITMAP cleanup.</summary>
        public SafeHBitmapHandle SafeHBitmapHandle => bitmap.CreateSafeHBitmapHandle();

        /// <summary>Creates an owning bitmap handle that the caller must dispose.</summary>
        /// <returns>The newly allocated bitmap handle.</returns>
        public SafeHBitmapHandle CreateSafeHBitmapHandle() => new(bitmap);
    }

    /// <summary>Provides graphics-specific GDI drawing helpers.</summary>
    /// <param name="graphics">The graphics target to extend.</param>
    extension(Graphics graphics)
    {
        /// <summary>Gets a SafeHandle for GetHdc so callers can use automatic device context cleanup.</summary>
        /// <returns>SafeGraphicsDcHandle.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public SafeGraphicsDcHandle GetSafeDeviceContext() =>
            SafeGraphicsDcHandle.FromGraphics(graphics);

        /// <summary>Performs a BitBlt operation from a bitmap into the graphics target.</summary>
        /// <param name="sourceBitmap">Bitmap.</param>
        /// <param name="source">Rectangle.</param>
        /// <param name="destination">Point.</param>
        /// <param name="rasterOperations">RasterOperations.</param>
        public void BitBlt(
            Bitmap sourceBitmap,
            Rectangle source,
            NativePoint destination,
            RasterOperations rasterOperations)
        {
            Throw.IfNull(sourceBitmap);
            using var targetDeviceContext = graphics.GetSafeDeviceContext();
            using var compatibleDeviceContext = Gdi32Api.CreateCompatibleDC(
                targetDeviceContext);
            using SafeHBitmapHandle bitmapHandle = new(sourceBitmap.GetHbitmap());
            using (compatibleDeviceContext.SelectObject(bitmapHandle))
            {
                _ = Gdi32Api.BitBlt(
                    targetDeviceContext,
                    new(destination.X, destination.Y, source.Width, source.Height),
                    compatibleDeviceContext,
                    new(source.Left, source.Top),
                    rasterOperations);
            }
        }

        /// <summary>Performs a StretchBlt operation from a bitmap into the graphics target.</summary>
        /// <param name="sourceBitmap">Bitmap.</param>
        /// <param name="source">The source bitmap rectangle.</param>
        /// <param name="destination">The destination graphics rectangle.</param>
        /// <param name="rasterOperation">RasterOperations.</param>
        public void StretchBlt(
            Bitmap sourceBitmap,
            Rectangle source,
            Rectangle destination,
            RasterOperations rasterOperation)
        {
            Throw.IfNull(sourceBitmap);
            using var targetDeviceContext = graphics.GetSafeDeviceContext();
            using var compatibleDeviceContext = Gdi32Api.CreateCompatibleDC(
                targetDeviceContext);
            using SafeHBitmapHandle bitmapHandle = new(sourceBitmap);
            using (compatibleDeviceContext.SelectObject(bitmapHandle))
            {
                _ = Gdi32Api.StretchBlt(
                    targetDeviceContext,
                    destination,
                    compatibleDeviceContext,
                    source,
                    rasterOperation);
            }
        }
    }

    /// <summary>Provides region visibility helpers.</summary>
    /// <param name="region">The region to extend.</param>
    extension(Region region)
    {
        /// <summary>
        /// Checks if all corners of the rectangle are visible in the region.
        /// Not a perfect check, but this is currently a workaround for checking if a window is completely visible.
        /// </summary>
        /// <param name="rectangle">The rectangle to test.</param>
        /// <returns>True when the rectangle has an area and its four corner pixels are visible in the region.</returns>
        public bool AreRectangleCornersVisible(NativeRect rectangle)
        {
            Throw.IfNull(region);
            if (rectangle.Width <= 0 || rectangle.Height <= 0)
            {
                return false;
            }

            checked
            {
                var lastColumn = rectangle.X + (rectangle.Width - 1);
                var lastRow = rectangle.Y + (rectangle.Height - 1);
                return region.IsVisible(new Point(rectangle.X, rectangle.Y))
                    && region.IsVisible(new Point(lastColumn, rectangle.Y))
                    && region.IsVisible(new Point(rectangle.X, lastRow))
                    && region.IsVisible(new Point(lastColumn, lastRow));
            }
        }

        /// <summary>Checks if all corners of the rectangle are visible in the region. New code should call <c>AreRectangleCornersVisible</c>.</summary>
        /// <param name="rectangle">The rectangle to test.</param>
        /// <returns>True when the rectangle has an area and its four corner pixels are visible in the region.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AreRectangleCornersVisisble(NativeRect rectangle) =>
            region.AreRectangleCornersVisible(rectangle);
    }
}
