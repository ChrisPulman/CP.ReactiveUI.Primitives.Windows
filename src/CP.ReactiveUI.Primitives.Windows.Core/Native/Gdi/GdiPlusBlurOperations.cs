// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Imaging.Effects;

#endif
namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi;

/// <summary>Groups GDI+ blur operations behind a composable boundary.</summary>
internal sealed class GdiPlusBlurOperations
{
#if NETFRAMEWORK
    /// <summary>Gets the unmanaged memory allocator.</summary>
    public GdiPlusAllocateHGlobalOperation AllocateHGlobal { get; init; } = Marshal.AllocHGlobal;

    /// <summary>Gets the native effect applicator.</summary>
    public GdiPlusApplyEffectOperation ApplyEffect { get; init; } =
        GdiPlusApi.NativeMethods.GdipBitmapApplyEffect;

    /// <summary>Gets the native effect creator.</summary>
    public GdiPlusCreateEffectOperation CreateEffect { get; init; } =
        GdiPlusApi.NativeMethods.GdipCreateEffect;

    /// <summary>Gets the native effect deleter.</summary>
    public GdiPlusDeleteEffectOperation DeleteEffect { get; init; } =
        GdiPlusApi.NativeMethods.GdipDeleteEffect;

    /// <summary>Gets the native effect drawing operation.</summary>
    public GdiPlusDrawImageFxOperation DrawImageFx { get; init; } =
        GdiPlusApi.NativeMethods.GdipDrawImageFX;

    /// <summary>Gets the unmanaged memory releaser.</summary>
    public GdiPlusFreeHGlobalOperation FreeHGlobal { get; init; } = Marshal.FreeHGlobal;

    /// <summary>Gets the managed-native handle reader.</summary>
    public GdiPlusGetNativeHandleOperation GetNativeHandle { get; init; } =
        GdiPlusApi.GetNativeHandleForTesting;

#else
    /// <summary>Gets the operation that blurs part of a bitmap in place.</summary>
    public Action<Bitmap, Rectangle, int, bool> ApplyBlur { get; init; } =
        static (bitmap, area, radius, expandEdges) =>
        {
            using BlurEffect effect = new(radius, expandEdges);
            bitmap.ApplyEffect(effect, area);
        };

    /// <summary>Gets the operation that draws part of a bitmap through the blur effect.</summary>
    public Action<Graphics, Bitmap, Rectangle, Matrix, ImageAttributes, int, bool> DrawWithBlur { get; init; } =
        static (graphics, image, source, transform, imageAttributes, radius, expandEdges) =>
        {
            using BlurEffect effect = new(radius, expandEdges);
            graphics.DrawImage(image, effect, source, transform, GraphicsUnit.Pixel, imageAttributes);
        };

#endif
    /// <summary>Gets the operating-system version reader.</summary>
    public Func<Version> GetOperatingSystemVersion { get; init; } =
        GdiPlusApi.GetOperatingSystemVersion;

#if NETFRAMEWORK
    /// <summary>Gets the native effect-parameter setter.</summary>
    public GdiPlusSetEffectParametersOperation SetEffectParameters { get; init; } =
        GdiPlusApi.NativeMethods.GdipSetEffectParameters;

    /// <summary>Gets the blur-parameter writer.</summary>
    public GdiPlusStructureToPtrOperation StructureToPtr { get; init; } =
        GdiPlusApi.WriteBlurParameters;

#endif
    /// <summary>Creates the native operation group.</summary>
    /// <returns>The native operation group.</returns>
    internal static GdiPlusBlurOperations CreateNative() => new();
}
