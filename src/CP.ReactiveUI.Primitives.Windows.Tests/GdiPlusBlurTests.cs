// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using GdiPlusApi = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusApi;
using GdiPlusBlurOperations = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusBlurOperations;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the blur effect on real bitmaps and its failure handling.</summary>
[NotInParallel]
public sealed class GdiPlusBlurTests
{
    /// <summary>Defines the smallest radius that modern Windows blurs.</summary>
    private const int BlurRadius = 20;

    /// <summary>Defines a radius that modern Windows does not blur.</summary>
    private const int UnsupportedBlurRadius = 19;

    /// <summary>Defines the size of the test bitmaps.</summary>
    private const int BitmapSize = 64;

    /// <summary>Defines the first column of the black half of the test bitmap.</summary>
    private const int EdgeColumn = BitmapSize / 2;

    /// <summary>Defines the major version of Windows Vista, 7, and 8.</summary>
    private const int LegacyMajorVersion = 6;

    /// <summary>Defines the Windows version without a usable GDI+ blur.</summary>
    private static readonly Version WindowsEight = new(LegacyMajorVersion, 2);

    /// <summary>Defines a modern Windows version.</summary>
    private static readonly Version WindowsTen = new(10, 0);

    /// <summary>Verifies the Windows versions and radii that support blur.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsBlurPossible_DependsOnStateWindowsVersionAndRadiusAsync()
    {
        await Assert.That(GdiPlusApi.IsBlurPossible(false, WindowsTen, BlurRadius)).IsFalse();
        await Assert.That(GdiPlusApi.IsBlurPossible(true, new(5, 0), BlurRadius)).IsFalse();
        await Assert.That(GdiPlusApi.IsBlurPossible(true, new(LegacyMajorVersion, 1), 0)).IsTrue();
        await Assert.That(GdiPlusApi.IsBlurPossible(true, WindowsEight, BlurRadius)).IsFalse();
        await Assert.That(GdiPlusApi.IsBlurPossible(true, WindowsTen, UnsupportedBlurRadius)).IsFalse();
        await Assert.That(GdiPlusApi.IsBlurPossible(true, WindowsTen, BlurRadius)).IsTrue();
        await Assert.That(static () => GdiPlusApi.IsBlurPossible(true, null!, BlurRadius)).Throws<ArgumentNullException>();
        await Assert.That(static () => GdiPlusApi.ReplaceStateForTesting(null!, true)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a hard black and white edge becomes gray when the bitmap is blurred in place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplyBlur_SoftensTheEdgeOfTheBitmapAsync()
    {
        using var bitmap = CreateEdgeBitmap();

        await Assert.That(GdiPlusApi.ApplyBlur(bitmap, new(0, 0, BitmapSize, BitmapSize), BlurRadius, false)).IsTrue();
        await Assert.That(IsGray(bitmap)).IsTrue();
    }

    /// <summary>Verifies that a hard black and white edge becomes gray when the bitmap is drawn through the effect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawWithBlur_DrawsASoftenedCopyAsync()
    {
        using var source = CreateEdgeBitmap();
        using var target = new Bitmap(BitmapSize, BitmapSize, PixelFormat.Format32bppArgb);
        using var transform = new Matrix();
        using var attributes = new ImageAttributes();
        bool isDrawn;
        using (var graphics = Graphics.FromImage(target))
        {
            isDrawn = GdiPlusApi.DrawWithBlur(graphics, source, new(0, 0, BitmapSize, BitmapSize), transform, attributes, BlurRadius, false);
        }

        await Assert.That(isDrawn).IsTrue();
        await Assert.That(IsGray(target)).IsTrue();
        await Assert.That(IsGray(source)).IsFalse();
    }

    /// <summary>Verifies that unsupported radii leave the bitmap untouched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Blur_WithUnsupportedRadius_ReturnsFalseAsync()
    {
        using var bitmap = CreateEdgeBitmap();
        using var graphics = Graphics.FromImage(bitmap);
        var previous = GdiPlusApi.ReplaceStateForTesting(new() { GetOperatingSystemVersion = static () => WindowsTen }, true);
        try
        {
            await Assert.That(GdiPlusApi.ApplyBlur(bitmap, default, UnsupportedBlurRadius, false)).IsFalse();
            await Assert.That(GdiPlusApi.DrawWithBlur(graphics, bitmap, default, null, null, UnsupportedBlurRadius, false)).IsFalse();
            await Assert.That(IsGray(bitmap)).IsFalse();
        }
        finally
        {
            GdiPlusApi.RestoreStateForTesting(previous);
        }
    }

#if !NETFRAMEWORK
    /// <summary>Verifies that a rejected call reports failure and keeps blur available.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Blur_WhenGdiPlusRejectsTheCall_StaysAvailableAsync() =>
        VerifyFailureAsync(new InvalidOperationException("rejected"), true);

    /// <summary>Verifies that missing entry points turn blur off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Blur_WhenGdiPlusLacksTheEffect_IsTurnedOffAsync() =>
        VerifyFailureAsync(new EntryPointNotFoundException("missing"), false);

    /// <summary>Runs both blur operations with a failure and verifies the result.</summary>
    /// <param name="failure">The failure raised by GDI+.</param>
    /// <param name="staysAvailable">Whether blur stays available after the failure.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task VerifyFailureAsync(Exception failure, bool staysAvailable)
    {
        var operations = new GdiPlusBlurOperations
        {
            GetOperatingSystemVersion = static () => WindowsTen,
            ApplyBlur = (_, _, _, _) => throw failure,
            DrawWithBlur = (_, _, _, _, _, _, _) => throw failure,
        };
        var previous = GdiPlusApi.ReplaceStateForTesting(operations, true);
        try
        {
            await Assert.That(GdiPlusApi.ApplyBlur(null, default, BlurRadius, false)).IsFalse();
            await Assert.That(GdiPlusApi.IsBlurPossible(BlurRadius)).IsEqualTo(staysAvailable);
            _ = GdiPlusApi.ReplaceStateForTesting(operations, true);
            await Assert.That(GdiPlusApi.DrawWithBlur(null, null, default, null, null, BlurRadius, false)).IsFalse();
            await Assert.That(GdiPlusApi.IsBlurPossible(BlurRadius)).IsEqualTo(staysAvailable);
        }
        finally
        {
            GdiPlusApi.RestoreStateForTesting(previous);
        }
    }

#endif
    /// <summary>Creates a bitmap whose left half is white and whose right half is black.</summary>
    /// <returns>The bitmap.</returns>
    private static Bitmap CreateEdgeBitmap()
    {
        var bitmap = new Bitmap(BitmapSize, BitmapSize, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        graphics.FillRectangle(Brushes.Black, EdgeColumn, 0, BitmapSize - EdgeColumn, BitmapSize);
        return bitmap;
    }

    /// <summary>Determines whether the pixel next to the edge is neither black nor white.</summary>
    /// <param name="bitmap">The bitmap to inspect.</param>
    /// <returns><see langword="true" /> when the edge is blurred.</returns>
    private static bool IsGray(Bitmap bitmap)
    {
        const int Tolerance = 16;
        var red = bitmap.GetPixel(EdgeColumn, EdgeColumn).R;
        return red is > Tolerance and < byte.MaxValue - Tolerance;
    }
}
