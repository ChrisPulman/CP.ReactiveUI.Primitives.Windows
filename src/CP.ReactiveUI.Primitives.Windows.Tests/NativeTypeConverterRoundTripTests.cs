// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that the text of the native value converters can be read back.</summary>
public sealed class NativeTypeConverterRoundTripTests
{
    /// <summary>Defines the minus sign some cultures use instead of the hyphen.</summary>
    private const string MinusSign = "\u2212";

    /// <summary>Defines a placement text without flags.</summary>
    private const string PlacementText = "ShowMinimized|1,2|3,4|5,6,7,8";

    /// <summary>Verifies that a size is written as width and height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeSize_RoundTripsWidthAndHeightAsync()
    {
        var converter = new NativeSizeTypeConverter();
        var size = new NativeSize(OneThousandNineHundredTwenty, OneThousandEighty);

        var text = converter.ConvertToInvariantString(size);

        await Assert.That(text).IsEqualTo("1920,1080");
        await Assert.That((NativeSize)converter.ConvertFromInvariantString(text)).IsEqualTo(size);
    }

    /// <summary>Verifies that negative values are written with a hyphen in every culture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IntegerConverters_WithAnotherMinusSign_RoundTripAsync()
    {
        var point = new NativePoint(-One, -Two);
        var size = new NativeSize(-Three, -Four);
        var rectangle = new NativeRect(-One, -Two, Three, Four);

        var (pointText, sizeText, rectangleText) = ConvertWithAnotherMinusSign(point, size, rectangle);

        await Assert.That(pointText).IsEqualTo("-1,-2");
        await Assert.That(sizeText).IsEqualTo("-3,-4");
        await Assert.That(rectangleText).IsEqualTo("-1,-2,3,4");
        await Assert.That(new NativePointTypeConverter().ConvertFromInvariantString(pointText)).IsEqualTo(point);
        await Assert.That((NativeSize)new NativeSizeTypeConverter().ConvertFromInvariantString(sizeText)).IsEqualTo(size);
        await Assert.That(new NativeRectTypeConverter().ConvertFromInvariantString(rectangleText)).IsEqualTo(rectangle);
    }

    /// <summary>Verifies that placement flags survive a round trip and are left out when there are none.</summary>
    /// <param name="flags">The placement flags.</param>
    /// <param name="expected">The expected text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowPlacementFlags.None, PlacementText)]
    [Arguments(WindowPlacementFlags.RestoreToMaximized, $"{PlacementText}|RestoreToMaximized")]
    [Arguments(WindowPlacementFlags.SetMinPosition | WindowPlacementFlags.RestoreToMaximized, $"{PlacementText}|SetMinPosition, RestoreToMaximized")]
    public async Task WindowPlacement_RoundTripsTheFlagsAsync(WindowPlacementFlags flags, string expected)
    {
        var converter = new WindowPlacementTypeConverter();
        var placement = WindowPlacement.Create();
        placement.Flags = flags;
        placement.ShowCmd = ShowWindowCommands.ShowMinimized;
        placement.MinPosition = new(One, Two);
        placement.MaxPosition = new(Three, Four);
        placement.NormalPosition = new(Five, Six, Seven, Eight);

        var text = converter.ConvertToInvariantString(placement);

        await Assert.That(text).IsEqualTo(expected);
        await Assert.That(converter.ConvertFromInvariantString(text)).IsEqualTo(placement);
    }

    /// <summary>Verifies that a placement text with unknown flags or too many segments is rejected.</summary>
    /// <param name="text">The placement text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments($"{PlacementText}|unknown")]
    [Arguments($"{PlacementText}|")]
    [Arguments($"{PlacementText}|None|None")]
    public async Task WindowPlacement_WithInvalidFlags_ThrowsAsync(string text) =>
        await Assert.That(() => new WindowPlacementTypeConverter().ConvertFromInvariantString(text)).Throws<NotSupportedException>();

    /// <summary>Converts values to text while the current culture uses another minus sign.</summary>
    /// <param name="point">The point to convert.</param>
    /// <param name="size">The size to convert.</param>
    /// <param name="rectangle">The rectangle to convert.</param>
    /// <returns>The text of every value.</returns>
    private static (string Point, string Size, string Rectangle) ConvertWithAnotherMinusSign(NativePoint point, NativeSize size, NativeRect rectangle)
    {
        var previous = CultureInfo.CurrentCulture;
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = MinusSign;
        CultureInfo.CurrentCulture = culture;
        try
        {
            return (
                (string)new NativePointTypeConverter().ConvertTo(null, culture, point, typeof(string)),
                (string)new NativeSizeTypeConverter().ConvertTo(null, culture, size, typeof(string)),
                (string)new NativeRectTypeConverter().ConvertTo(null, culture, rectangle, typeof(string)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
