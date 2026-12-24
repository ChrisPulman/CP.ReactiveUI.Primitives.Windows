// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the absolute coordinates and wheel moves of generated mouse input.</summary>
[NotInParallel]
public sealed class MouseInputBehaviorTests
{
    /// <summary>The width of the virtual desktop.</summary>
    private const int DesktopWidth = 1920;

    /// <summary>The height of the virtual desktop.</summary>
    private const int DesktopHeight = 1080;

    /// <summary>The number of absolute coordinates.</summary>
    private const int CoordinateCount = 65_536;

    /// <summary>The time stamp of the generated input.</summary>
    private const uint TimeStamp = 42;

    /// <summary>The virtual desktop of the tests, which starts left of the primary screen.</summary>
    private static readonly NativeRect Bounds = new(-Hundred, -Ten, DesktopWidth, DesktopHeight);

    /// <summary>Checks that every pixel survives the conversion to absolute coordinates and back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MouseMove_ReachesEveryPixelAsync()
    {
        using var bounds = MouseInput.OverrideScreenBoundsForTesting(static () => Bounds);
        List<int> wrongPixels = [];
        for (var pixel = 0; pixel < DesktopWidth; pixel++)
        {
            var input = MouseInput.MouseMove(new(Bounds.Left + pixel, Bounds.Top + Math.Min(pixel, DesktopHeight - 1)));
            if ((input.Dx * DesktopWidth) / CoordinateCount != pixel || (input.Dy * DesktopHeight) / CoordinateCount != Math.Min(pixel, DesktopHeight - 1))
            {
                wrongPixels.Add(pixel);
            }
        }

        await Assert.That(wrongPixels.Count).IsEqualTo(0);
    }

    /// <summary>Checks the records for horizontal wheel moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HorizontalWheel_CreatesNativeRecordsAsync()
    {
        using var bounds = MouseInput.OverrideScreenBoundsForTesting(static () => Bounds);
        var right = MouseInput.MoveMouseHorizontalWheel(OneHundredTwenty);
        var left = MouseInput.MoveMouseHorizontalWheel(-OneHundredTwenty, new(Ten, Twenty));
        var timed = MouseInput.MoveMouseHorizontalWheel(OneHundredTwenty, null, TimeStamp);

        await Assert.That(right.MouseEventFlags).IsEqualTo(MouseEventFlags.HorizontalWheel);
        await Assert.That(right.MouseData).IsEqualTo(OneHundredTwenty);
        await Assert.That(left.MouseEventFlags)
            .IsEqualTo(MouseEventFlags.HorizontalWheel | MouseEventFlags.Absolute | MouseEventFlags.Virtualdesk | MouseEventFlags.Move);
        await Assert.That(left.MouseData).IsEqualTo(-OneHundredTwenty);
        await Assert.That(timed.Timestamp).IsEqualTo(TimeStamp);
    }

    /// <summary>Checks that the generator and the deferred commands send horizontal wheel moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HorizontalWheel_IsSentAsync()
    {
        using var bounds = MouseInput.OverrideScreenBoundsForTesting(static () => Bounds);
        var fake = new InputCoverage2Tests.FakeNativeInputApi { SendReturn = 1U };
        var previous = NativeInput.SetApiForTesting(fake);
        try
        {
            var sends = new Func<uint>[]
            {
                static () => MouseInputGenerator.MoveMouseHorizontalWheel(OneHundredTwenty),
                static () => MouseInputGenerator.MoveMouseHorizontalWheel(OneHundredTwenty, new(Ten, Twenty)),
                InputOperations.MoveMouseHorizontalWheel(OneHundredTwenty).Capture,
                InputOperations.MoveMouseHorizontalWheel(OneHundredTwenty, new(Ten, Twenty)).Capture,
            };
            await Assert.That(fake.SendCalls).IsEqualTo(0);
            foreach (var send in sends)
            {
                await Assert.That(send()).IsEqualTo(1U);
                await Assert.That(fake.LastInputs.Length).IsEqualTo(One);
                await Assert.That(fake.LastInputs[0].InputUnion.MouseInput.MouseEventFlags).HasFlag(MouseEventFlags.HorizontalWheel);
                await Assert.That(fake.LastInputs[0].InputUnion.MouseInput.MouseData).IsEqualTo(OneHundredTwenty);
            }

            await Assert.That(fake.SendCalls).IsEqualTo(sends.Length);
        }
        finally
        {
            _ = NativeInput.SetApiForTesting(previous);
        }
    }
}
