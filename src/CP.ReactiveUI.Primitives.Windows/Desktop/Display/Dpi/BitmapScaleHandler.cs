// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Diagnostics.CodeAnalysis;
#endif
using System.Drawing.Drawing2D;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
#endif
/// <summary>Creates bitmap scale handlers.</summary>
public static class BitmapScaleHandler
{
    /// <summary>Creates a handler with custom bitmap-provider logic.</summary>
    /// <typeparam name="TKey">The bitmap key type.</typeparam>
    /// <typeparam name="TValue">The disposable bitmap value type.</typeparam>
    /// <param name="dpiHandler">The DPI handler that supplies change notifications.</param>
    /// <param name="bitmapProvider">The function that provides a requested bitmap. The handler disposes the bitmap, so return a new one from each call.</param>
    /// <returns>A bitmap scale handler.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static BitmapScaleHandler<TKey, TValue> Create<TKey, TValue>(DpiHandler dpiHandler, Func<TKey, int, TValue> bitmapProvider)
        where TValue : IDisposable => Create(dpiHandler, bitmapProvider, null);

    /// <summary>Creates a handler with custom bitmap-provider and scaler logic.</summary>
    /// <typeparam name="TKey">The bitmap key type.</typeparam>
    /// <typeparam name="TValue">The disposable bitmap value type.</typeparam>
    /// <param name="dpiHandler">The DPI handler that supplies change notifications.</param>
    /// <param name="bitmapProvider">The function that provides a requested bitmap. The handler disposes the bitmap, so return a new one from each call.</param>
    /// <param name="bitmapScaler">
    /// The function that provides a newly scaled bitmap, or the same bitmap when it needs no scaling. The handler disposes both bitmaps:
    /// the bitmap of the provider as soon as a different one is returned, so the new bitmap must not use it.
    /// </param>
    /// <returns>A bitmap scale handler.</returns>
    public static BitmapScaleHandler<TKey, TValue> Create<TKey, TValue>(DpiHandler dpiHandler, Func<TKey, int, TValue> bitmapProvider, Func<TValue, int, TValue> bitmapScaler)
        where TValue : IDisposable
    {
        Throw.IfNull(dpiHandler);
        Throw.IfNull(bitmapProvider);

        BitmapScaleHandler<TKey, TValue> bitmapScaleHandler = new();
        bitmapScaleHandler.Initialize(dpiHandler, bitmapProvider, bitmapScaler);
        return bitmapScaleHandler;
    }

    /// <summary>
    /// Creates a handler that obtains values from a component resource manager.
    /// Trimmed and Native AOT applications use <see cref="Create{TKey, TValue}(DpiHandler, Func{TKey, int, TValue}, Func{TValue, int, TValue})" />
    /// with a provider that opens the image from a manifest resource stream.
    /// </summary>
    /// <typeparam name="TValue">The disposable bitmap value type.</typeparam>
    /// <param name="dpiHandler">The DPI handler that supplies change notifications.</param>
    /// <param name="resourceType">The type used to create the component resource manager.</param>
    /// <param name="bitmapScaler">
    /// The function that provides a newly scaled bitmap, or the same bitmap when it needs no scaling. The handler disposes both bitmaps.
    /// </param>
    /// <returns>A bitmap scale handler.</returns>
#if !NETFRAMEWORK
    [RequiresUnreferencedCode("Component resources are read with reflection. Use Create with a provider that opens the image from a manifest resource stream.")]
    [RequiresDynamicCode("Component resources are read with reflection. Use Create with a provider that opens the image from a manifest resource stream.")]
#endif
    public static BitmapScaleHandler<string, TValue> WithComponentResourceManager<TValue>(DpiHandler dpiHandler, Type resourceType, Func<TValue, int, TValue> bitmapScaler)
        where TValue : IDisposable
    {
        Throw.IfNull(resourceType);

        ComponentResourceManager resourceManager = new(resourceType);
        return Create(dpiHandler, (string imageName, int _) => (TValue)resourceManager.GetObject(imageName), bitmapScaler);
    }

    /// <summary>
    /// Scales a bitmap using nearest-neighbour interpolation.
    /// A bitmap with a pixel format that cannot be drawn on, such as an indexed format, is scaled to a 32-bit ARGB bitmap.
    /// </summary>
    /// <param name="bitmap">The bitmap to scale.</param>
    /// <param name="dpi">The DPI to scale for.</param>
    /// <returns>A new scaled bitmap, or the bitmap itself at the default screen DPI.</returns>
    public static Bitmap SimpleBitmapScaler(Bitmap bitmap, int dpi)
    {
        Throw.IfNull(bitmap);
        if (dpi == DpiCalculator.DefaultScreenDpi)
        {
            return bitmap;
        }

        var newSize = DpiCalculator.ScaleWithDpi(bitmap.Size, dpi);
        Bitmap result = new(newSize.Width, newSize.Height, GetDrawableFormat(bitmap.PixelFormat));
        try
        {
            using var graphics = Graphics.FromImage(result);
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.DrawImage(bitmap, new Rectangle(0, 0, newSize.Width, newSize.Height), new(0, 0, bitmap.Width, bitmap.Height), GraphicsUnit.Pixel);
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    /// <summary>Gets a pixel format that can be drawn on and holds the colors of a source format.</summary>
    /// <param name="sourceFormat">The pixel format of the source bitmap.</param>
    /// <returns>The source format when it can be drawn on; otherwise 32-bit ARGB.</returns>
    internal static PixelFormat GetDrawableFormat(PixelFormat sourceFormat) =>
        sourceFormat
            is PixelFormat.Format16bppRgb555
            or PixelFormat.Format16bppRgb565
            or PixelFormat.Format24bppRgb
            or PixelFormat.Format32bppRgb
            or PixelFormat.Format32bppPArgb
            or PixelFormat.Format48bppRgb
            or PixelFormat.Format64bppArgb
            or PixelFormat.Format64bppPArgb
            ? sourceFormat
            : PixelFormat.Format32bppArgb;
}
