// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that execution state flags combine and convert without losing a native bit.</summary>
public sealed class ThreadExecutionStateFlagsTests
{
    /// <summary>The mask of the continuous, away mode and system flags.</summary>
    private const uint AwayModeMask = 0x80000041U;

    /// <summary>The fixture mask as a signed value.</summary>
    private const int SignedAwayModeMask = unchecked((int)AwayModeMask);

    /// <summary>Verifies the operators change only the bits of their operands.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Operators_FlagMasks_ChangeOnlyTheirBitsAsync()
    {
        var display = ThreadExecutionStateFlags.ES_DISPLAY_REQUIRED;
        var continuous = ThreadExecutionStateFlags.ES_CONTINUOUS;
        var both = continuous | display;

        await Assert.That(both & display).IsEqualTo(display);
        await Assert.That(both ^ display).IsEqualTo(continuous);
        await Assert.That(both & ~display).IsEqualTo(continuous);
        await Assert.That(~both & both).IsEqualTo(ThreadExecutionStateFlags.None);
        await Assert.That(both.HasFlag(display)).IsTrue();
        await Assert.That(display.HasFlag(both)).IsFalse();
    }

    /// <summary>Verifies both integer conversions keep the high bit in each direction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Conversions_HighBit_RoundTripAsync()
    {
        var expected = ThreadExecutionStateFlags.ES_CONTINUOUS | ThreadExecutionStateFlags.ES_AWAYMODE_REQUIRED | ThreadExecutionStateFlags.ES_SYSTEM_REQUIRED;

        await Assert.That((ThreadExecutionStateFlags)AwayModeMask).IsEqualTo(expected);
        await Assert.That((ThreadExecutionStateFlags)SignedAwayModeMask).IsEqualTo(expected);
        await Assert.That((uint)expected).IsEqualTo(AwayModeMask);
        await Assert.That((int)expected).IsEqualTo(SignedAwayModeMask);
        await Assert.That(expected.ToString()).IsEqualTo("0x80000041");
    }
}
