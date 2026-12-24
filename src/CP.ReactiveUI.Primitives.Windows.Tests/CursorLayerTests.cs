// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Imaging;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the size and the composition of captured cursor layers.</summary>
public sealed class CursorLayerTests
{
    /// <summary>The width and height of a custom cursor.</summary>
    private const int CustomCursorSize = 48;

    /// <summary>Verifies that color and mask layers can have different pixel formats on every supported target format.</summary>
    /// <param name="isTarget32Bit">A value indicating whether the target has 32 bits per pixel instead of 24.</param>
    /// <param name="isColor32Bit">A value indicating whether the color layer has 32 bits per pixel and the mask layer 24, or the other way around.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task DrawCursorOnBitmap_ComposesLayersWithDifferentFormatsAsync(bool isTarget32Bit, bool isColor32Bit)
    {
        var targetFormat = isTarget32Bit ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb;
        var colorFormat = isColor32Bit ? PixelFormat.Format32bppPArgb : PixelFormat.Format24bppRgb;
        var maskFormat = isColor32Bit ? PixelFormat.Format24bppRgb : PixelFormat.Format32bppArgb;
        using var target = CreateSolidBitmap(new(Four, Four), targetFormat, Color.White);
        using var color = CreateSolidBitmap(new(Two, Two), colorFormat, Color.Blue);
        using var mask = CreateSolidBitmap(new(Two, Two), maskFormat, Color.Black);
        using var cursor = new CapturedCursor { ColorLayer = color, MaskLayer = mask, Size = new(Two, Two) };

        CursorHelper.DrawCursorOnBitmap(target, cursor, new(One, One));

        await Assert.That(target.GetPixel(One, One).ToArgb()).IsEqualTo(Color.Blue.ToArgb());
        await Assert.That(target.GetPixel(Three, Three).ToArgb()).IsEqualTo(Color.White.ToArgb());
    }

    /// <summary>Verifies that transparent mask pixels keep the target pixel and its alpha.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawCursorOnBitmap_KeepsTargetAlphaUnderTransparentMaskPixelsAsync()
    {
        var translucent = Color.FromArgb(OneHundredTwentyEight, Ten, Sixteen, ThirtyTwo);
        using var target = CreateSolidBitmap(new(Four, One), PixelFormat.Format32bppArgb, Color.Transparent);
        using var color = CreateSolidBitmap(new(Three, One), PixelFormat.Format24bppRgb, Color.Black);
        using var mask = CreateSolidBitmap(new(Three, One), PixelFormat.Format24bppRgb, Color.White);
        target.SetPixel(Zero, Zero, translucent);
        target.SetPixel(One, Zero, translucent);
        target.SetPixel(Two, Zero, translucent);
        color.SetPixel(One, Zero, Color.White);
        mask.SetPixel(Two, Zero, Color.Black);
        using var cursor = new CapturedCursor { ColorLayer = color, MaskLayer = mask, Size = new(Three, One) };

        CursorHelper.DrawCursorOnBitmap(target, cursor, new(Zero, Zero));

        await Assert.That(target.GetPixel(Zero, Zero).ToArgb()).IsEqualTo(translucent.ToArgb());
        await Assert.That(target.GetPixel(One, Zero).ToArgb()).IsEqualTo(Color.FromArgb(
            TwoHundredFiftyFive,
            TwoHundredFiftyFive - Ten,
            TwoHundredFiftyFive - Sixteen,
            TwoHundredFiftyFive - ThirtyTwo).ToArgb());
        await Assert.That(target.GetPixel(Two, Zero).ToArgb()).IsEqualTo(Color.Black.ToArgb());
        await Assert.That((int)target.GetPixel(Three, Zero).A).IsEqualTo(Zero);
    }

    /// <summary>Verifies that a custom color cursor without alpha gets a mask of its own size and can be drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaptureCurrentCursor_RendersEveryLayerAtCapturedSizeAsync()
    {
        var previousProvider = CursorHelper.SetCursorBaseSizeProviderForTesting(static () => ThirtyTwo);
        try
        {
            using var source = new Bitmap(CustomCursorSize, CustomCursorSize, PixelFormat.Format32bppArgb);
            using var colorHandle = new SafeHBitmapHandle(source.GetHbitmap(Color.FromArgb(Zero)));
            using var maskHandle = new SafeHBitmapHandle(source.GetHbitmap(Color.FromArgb(Zero)));
            var colorCursorInfo = CreateIconInfo(colorHandle, maskHandle);
            var monochromeCursorInfo = CreateIconInfo(null, maskHandle);
            using var colorCursor = new CapturedCursor();
            using var monochromeCursor = new CapturedCursor();

            CursorHelper.CaptureCurrentCursor(colorCursor, new(One), colorCursorInfo);
            CursorHelper.CaptureCurrentCursor(monochromeCursor, new(One), monochromeCursorInfo);

            await Assert.That(colorCursor.Size).IsEqualTo(new(CustomCursorSize, CustomCursorSize));
            await Assert.That(colorCursor.ColorLayer.Size).IsEqualTo(new(CustomCursorSize, CustomCursorSize));
            await Assert.That(colorCursor.MaskLayer.Size).IsEqualTo(new(CustomCursorSize, CustomCursorSize));
            await Assert.That(monochromeCursor.Size).IsEqualTo(new(CustomCursorSize, CustomCursorSize / Two));
            await Assert.That(monochromeCursor.ColorLayer.Size).IsEqualTo(new(CustomCursorSize, CustomCursorSize / Two));
            await Assert.That(monochromeCursor.MaskLayer.Size).IsEqualTo(new(CustomCursorSize, CustomCursorSize / Two));

            using var target = CreateSolidBitmap(new(CustomCursorSize, CustomCursorSize), PixelFormat.Format32bppArgb, Color.White);
            CursorHelper.DrawCursorOnBitmap(target, colorCursor, new(Zero, Zero));
            await Assert.That(target.GetPixel(CustomCursorSize - One, CustomCursorSize - One).ToArgb()).IsEqualTo(Color.White.ToArgb());
        }
        finally
        {
            _ = CursorHelper.SetCursorBaseSizeProviderForTesting(previousProvider);
        }
    }

    /// <summary>Verifies that a tall alpha cursor is drawn with its whole height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawCursorOnGraphics_DrawsWholeHeightOfAlphaCursorAsync()
    {
        using var target = CreateSolidBitmap(new(Eight, Sixteen), PixelFormat.Format32bppArgb, Color.White);
        using var color = CreateSolidBitmap(new(Eight, Sixteen), PixelFormat.Format32bppArgb, Color.Red);
        using (var colorGraphics = Graphics.FromImage(color))
        {
            using var brush = new SolidBrush(Color.Blue);
            colorGraphics.FillRectangle(brush, Zero, Eight, Eight, Eight);
        }

        using var cursor = new CapturedCursor { ColorLayer = color, Size = new(Eight, Sixteen) };
        using (var graphics = Graphics.FromImage(target))
        {
            CursorHelper.DrawCursorOnGraphics(graphics, cursor, new(Zero, Zero));
        }

        var upperPixel = target.GetPixel(Four, Two);
        var lowerPixel = target.GetPixel(Four, Twelve);
        await Assert.That(upperPixel.R - upperPixel.B).IsGreaterThan(Hundred);
        await Assert.That(lowerPixel.B - lowerPixel.R).IsGreaterThan(Hundred);
    }

    /// <summary>Verifies that a masked cursor follows the translation and the scale of the target graphics.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawCursorOnGraphics_AppliesTransformToMaskedCursorAsync()
    {
        using var target = CreateSolidBitmap(new(Sixteen, Sixteen), PixelFormat.Format24bppRgb, Color.White);
        using var color = CreateSolidBitmap(new(Two, Two), PixelFormat.Format24bppRgb, Color.Blue);
        using var mask = CreateSolidBitmap(new(Two, Two), PixelFormat.Format24bppRgb, Color.Black);
        using var cursor = new CapturedCursor { ColorLayer = color, MaskLayer = mask, Size = new(Two, Two) };
        using (var graphics = Graphics.FromImage(target))
        {
            graphics.TranslateTransform(Four, Four);
            graphics.ScaleTransform(Two, Two);
            CursorHelper.DrawCursorOnGraphics(graphics, cursor, new(One, One));
        }

        await Assert.That(target.GetPixel(Five, Five).ToArgb()).IsEqualTo(Color.White.ToArgb());
        await Assert.That(target.GetPixel(Six, Six).ToArgb()).IsEqualTo(Color.Blue.ToArgb());
        await Assert.That(target.GetPixel(Nine, Nine).ToArgb()).IsEqualTo(Color.Blue.ToArgb());
        await Assert.That(target.GetPixel(Ten, Ten).ToArgb()).IsEqualTo(Color.White.ToArgb());
    }

    /// <summary>Verifies that missing target graphics are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawCursorOnGraphics_RejectsNullGraphicsAsync()
    {
        using var cursor = new CapturedCursor();

        await Assert.That(() => CursorHelper.DrawCursorOnGraphics(null, cursor, new(Zero, Zero))).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a bitmap with one color.</summary>
    /// <param name="size">The bitmap size.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="color">The color.</param>
    /// <returns>The created bitmap.</returns>
    private static Bitmap CreateSolidBitmap(Size size, PixelFormat format, Color color)
    {
        var bitmap = new Bitmap(size.Width, size.Height, format);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(color);
        return bitmap;
    }

    /// <summary>Creates extended cursor information that refers to the supplied bitmaps.</summary>
    /// <param name="colorHandle">The color bitmap, or <see langword="null" /> for a monochrome cursor.</param>
    /// <param name="maskHandle">The mask bitmap.</param>
    /// <returns>The extended cursor information.</returns>
    private static IconInfoEx CreateIconInfo(SafeHBitmapHandle colorHandle, SafeHBitmapHandle maskHandle)
    {
        const int maskOffset = Four * sizeof(int);
        var buffer = Marshal.AllocHGlobal(Marshal.SizeOf<IconInfoEx>());
        try
        {
            Marshal.StructureToPtr(IconInfoEx.Create(), buffer, fDeleteOld: false);
            Marshal.WriteIntPtr(buffer, maskOffset, maskHandle.UseNativeHandle(static handle => handle));
            Marshal.WriteIntPtr(
                buffer,
                maskOffset + IntPtr.Size,
                colorHandle?.UseNativeHandle(static handle => handle) ?? IntPtr.Zero);
            return Marshal.PtrToStructure<IconInfoEx>(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}
