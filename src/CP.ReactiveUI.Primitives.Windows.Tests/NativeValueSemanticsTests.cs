// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the arithmetic, equality and native layout of the core value types.</summary>
public sealed class NativeValueSemanticsTests
{
    /// <summary>Defines an edge length whose square does not fit in an integer.</summary>
    private const int LargeEdge = 100_000;

    /// <summary>Defines the alpha of a blended pixel with a half-transparent source and an almost transparent target.</summary>
    private const byte BlendedAlpha = 132;

    /// <summary>Defines the red value of a blended pixel with a half-transparent source and an almost transparent target.</summary>
    private const byte BlendedRed = 245;

    /// <summary>Defines the green value of a blended pixel with a half-transparent source and an almost transparent target.</summary>
    private const byte BlendedGreen = 122;

    /// <summary>Defines a horizontal coordinate that is between two integers.</summary>
    private const float JustInside = 0.4F;

    /// <summary>Defines a coordinate that is right of the one-and-a-half edge.</summary>
    private const float JustOutside = 1.6F;

    /// <summary>Verifies that every rectangle has a hash code and is found in a hash set.</summary>
    /// <param name="left">The left coordinate.</param>
    /// <param name="top">The top coordinate.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(100, 100, 800, 600)]
    [Arguments(-1920, 0, 1920, 1080)]
    [Arguments(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue)]
    public async Task NativeRect_WithAnyCoordinates_IsAHashKeyAsync(int left, int top, int width, int height)
    {
        var rectangles = new HashSet<NativeRect> { new(left, top, width, height) };

        await Assert.That(rectangles.Contains(new(left, top, width, height))).IsTrue();
        await Assert.That(rectangles.Contains(new(left, top, width, height - One))).IsFalse();
    }

    /// <summary>Verifies that every point and size has a hash code and is found in a hash set.</summary>
    /// <param name="first">The first component.</param>
    /// <param name="second">The second component.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MaxValue, int.MinValue)]
    [Arguments(int.MinValue, int.MaxValue)]
    [Arguments(50_000_000, 1)]
    public async Task NativePointAndSize_WithAnyComponents_AreHashKeysAsync(int first, int second)
    {
        var points = new HashSet<NativePoint> { new(first, second) };
        var sizes = new HashSet<NativeSize> { new(first, second) };

        await Assert.That(points.Contains(new(first, second))).IsTrue();
        await Assert.That(sizes.Contains(new(first, second))).IsTrue();
        await Assert.That(points.Contains(new(second, first))).IsFalse();
        await Assert.That(sizes.Contains(new(second, first))).IsFalse();
    }

    /// <summary>Verifies that a value is empty only when one of its edges is zero, also when its area does not fit in an integer.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(100_000, 100_000, false)]
    [Arguments(65_536, 65_536, false)]
    [Arguments(0, 5, true)]
    [Arguments(5, 0, true)]
    public async Task IsEmpty_DependsOnTheEdgesAsync(int width, int height, bool expected)
    {
        await Assert.That(new NativeSize(width, height).IsEmpty).IsEqualTo(expected);
        await Assert.That(new NativeRect(One, Two, width, height).IsEmpty).IsEqualTo(expected);
    }

    /// <summary>Verifies that sizes are ordered by area, also when the area does not fit in an integer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeSize_CompareTo_OrdersLargeAreasAsync()
    {
        var large = new NativeSize(LargeEdge, LargeEdge);
        var small = new NativeSize(One, One);

        await Assert.That(large.CompareTo(small)).IsLessThan(Zero);
        await Assert.That(small.CompareTo(large)).IsGreaterThan(Zero);
        await Assert.That(large.CompareTo(large)).IsEqualTo(Zero);
    }

    /// <summary>Verifies that a size compared as an object has the same order as a typed size, comes after null and rejects other types.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sizes_ComparedAsObjects_FollowTheComparisonContractAsync()
    {
        IComparable size = new NativeSize(Two, Two);
        IComparable floatSize = new NativeSizeFloat(Two, Two);

        await Assert.That(size.CompareTo(new NativeSize(One, One))).IsLessThan(Zero);
        await Assert.That(size.CompareTo(new NativeSize(Three, Three))).IsGreaterThan(Zero);
        await Assert.That(size.CompareTo(null)).IsGreaterThan(Zero);
        await Assert.That(() => size.CompareTo(floatSize)).Throws<ArgumentException>();
        await Assert.That(floatSize.CompareTo(new NativeSizeFloat(One, One))).IsLessThan(Zero);
        await Assert.That(floatSize.CompareTo(new NativeSizeFloat(Three, Three))).IsGreaterThan(Zero);
        await Assert.That(floatSize.CompareTo(null)).IsGreaterThan(Zero);
        await Assert.That(() => floatSize.CompareTo(size)).Throws<ArgumentException>();
    }

    /// <summary>Verifies that floating-point values with infinite components are equal to themselves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FloatValues_WithInfiniteComponents_AreEqualToThemselvesAsync()
    {
        var rectangle = new NativeRectFloat(float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity, float.NegativeInfinity);
        var sameRectangle = new NativeRectFloat(float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity, float.NegativeInfinity);
        var point = new NativePointFloat(float.PositiveInfinity, float.NegativeInfinity);
        var size = new NativeSizeFloat(float.PositiveInfinity, float.PositiveInfinity);
        var rectangles = new HashSet<NativeRectFloat> { rectangle };

        await Assert.That(rectangle.Equals(sameRectangle)).IsTrue();
        await Assert.That(rectangles.Contains(sameRectangle)).IsTrue();
        await Assert.That(point.Equals(new(float.PositiveInfinity, float.NegativeInfinity))).IsTrue();
        await Assert.That(size.Equals(new(float.PositiveInfinity, float.PositiveInfinity))).IsTrue();
        await Assert.That(rectangle.Equals(NativeRectFloat.Empty)).IsFalse();
        await Assert.That(point.Equals(NativePointFloat.Empty)).IsFalse();
        await Assert.That(size.Equals(NativeSizeFloat.Empty)).IsFalse();
    }

    /// <summary>Verifies that two values made from the empty WPF rectangle are equal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeRectFloat_FromTheEmptyWpfRectangle_IsEqualToItselfAsync()
    {
        NativeRectFloat rectangle = System.Windows.Rect.Empty;
        NativeRectFloat sameRectangle = System.Windows.Rect.Empty;

        await Assert.That(rectangle).IsEqualTo(sameRectangle);
    }

    /// <summary>Verifies that a point with fractional coordinates is not rounded before it is tested.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeRectFloat_Contains_UsesFractionalCoordinatesAsync()
    {
        var rectangle = new NativeRectFloat(QuarterFloat, QuarterFloat, OneAndQuarterFloat, OneAndQuarterFloat);

        await Assert.That(rectangle.Contains(new(JustInside, JustInside))).IsTrue();
        await Assert.That(rectangle.Contains(new(JustOutside, One))).IsFalse();
        await Assert.That(rectangle.Contains(new(One, JustOutside))).IsFalse();
    }

    /// <summary>Verifies that every way to pass a point treats the right and bottom edges as outside.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, true)]
    [Arguments(9, 9, true)]
    [Arguments(10, 5, false)]
    [Arguments(5, 10, false)]
    [Arguments(-1, 5, false)]
    [Arguments(5, -1, false)]
    public async Task NativeRectFloat_Contains_HasExclusiveRightAndBottomEdgesAsync(int x, int y, bool expected)
    {
        var rectangle = new NativeRectFloat(0F, 0F, TenFloat, TenFloat);
        var integerOverload = typeof(NativeRectFloat).GetMethod(nameof(NativeRectFloat.Contains), [typeof(NativePoint)]);

        await Assert.That(rectangle.Contains(x, y)).IsEqualTo(expected);
        await Assert.That(rectangle.Contains(new(x, y))).IsEqualTo(expected);
        await Assert.That(rectangle.Contains(new Point(x, y))).IsEqualTo(expected);
        await Assert.That(rectangle.Contains(new NativePoint(x, y))).IsEqualTo(expected);
        await Assert.That((bool)integerOverload.Invoke(rectangle, [new NativePoint(x, y)])).IsEqualTo(expected);
        await Assert.That(new NativeRect(0, 0, Ten, Ten).Contains(new NativePoint(x, y))).IsEqualTo(expected);
    }

    /// <summary>Verifies that blending over a translucent pixel combines the coverage of both pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bgra32_AlphaBlend_CombinesTheAlphaAsync()
    {
        var translucentTarget = new Bgra32(0, 0, 0, Ten);
        var source = new Bgra32(TwoHundredFiftyFive, OneHundredTwentySeven, 0, OneHundredTwentyEight);
        Bgra32.AlphaBlend(ref translucentTarget, source);

        var transparentTarget = new Bgra32(Nine, Eight, Seven, 0);
        Bgra32.AlphaBlend(ref transparentTarget, source);

        await Assert.That(translucentTarget).IsEqualTo(new(BlendedRed, BlendedGreen, 0, BlendedAlpha));
        await Assert.That(transparentTarget).IsEqualTo(source);
    }

    /// <summary>Verifies that blending over an opaque pixel ignores the target alpha and gives an opaque pixel.</summary>
    /// <param name="targetAlpha">The alpha value to ignore.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((byte)0)]
    [Arguments((byte)255)]
    public async Task Bgra32_AlphaBlendOpaque_IgnoresTheTargetAlphaAsync(byte targetAlpha)
    {
        var target = new Bgra32(TwoHundredFiftyFive, TwoHundredFiftyFive, TwoHundredFiftyFive, targetAlpha);

        Bgra32.AlphaBlendOpaque(ref target, new(TwoHundredFiftyFive, 0, 0, OneHundredTwentyEight));

        await Assert.That(target).IsEqualTo(new(TwoHundredFiftyFive, OneHundredTwentySeven, OneHundredTwentySeven));
    }

    /// <summary>Verifies that the thumb positions are read from their native offsets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBarInfo_ReadsTheNativeLayoutAsync()
    {
        const int LineButtonOffset = 20;
        const int ThumbTopOffset = 24;
        const int ThumbBottomOffset = 28;
        var buffer = Marshal.AllocHGlobal(Sixty);
        ScrollBarInfo value;
        try
        {
            Marshal.Copy(new byte[Sixty], Zero, buffer, Sixty);
            Marshal.WriteInt32(buffer, LineButtonOffset, Seventeen);
            Marshal.WriteInt32(buffer, ThumbTopOffset, Twenty);
            Marshal.WriteInt32(buffer, ThumbBottomOffset, Fifty);
            value = Marshal.PtrToStructure<ScrollBarInfo>(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        await Assert.That(Marshal.SizeOf<ScrollBarInfo>()).IsEqualTo(Sixty);
        await Assert.That(value.ThumbSize).IsEqualTo(Seventeen);
        await Assert.That(value.ThumbTop).IsEqualTo(Twenty);
        await Assert.That(value.ThumbBottom).IsEqualTo(Fifty);
    }

    /// <summary>Verifies that a new range and page size reach the native layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollInfo_RangeAndPageSize_AreWritableAsync()
    {
        const int MinimumOffset = 8;
        const int MaximumOffset = 12;
        const int PageSizeOffset = 16;
        var value = ScrollInfo.Create(ScrollInfoMask.All);
        value.Minimum = One;
        value.Maximum = Hundred;
        value.PageSize = UIntTen;
        var buffer = Marshal.AllocHGlobal(Marshal.SizeOf<ScrollInfo>());
        int[] native;
        try
        {
            Marshal.StructureToPtr(value, buffer, fDeleteOld: false);
            native = [Marshal.ReadInt32(buffer, MinimumOffset), Marshal.ReadInt32(buffer, MaximumOffset), Marshal.ReadInt32(buffer, PageSizeOffset)];
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        await Assert.That(native).IsEquivalentTo([One, Hundred, Ten]);
        await Assert.That(value.Minimum).IsEqualTo(One);
        await Assert.That(value.Maximum).IsEqualTo(Hundred);
        await Assert.That(value.PageSize).IsEqualTo(UIntTen);
    }

    /// <summary>Verifies that the animation state can be read.</summary>
    /// <param name="enabled">The animation state.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AnimationInfo_IsAnimationEnabled_ReturnsTheStateAsync(bool enabled) =>
        await Assert.That(AnimationInfo.Create(enabled).IsAnimationEnabled).IsEqualTo(enabled);
}
