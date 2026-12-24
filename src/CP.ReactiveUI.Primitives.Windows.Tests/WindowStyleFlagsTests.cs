// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the bit operations and conversions of window styles.</summary>
public sealed class WindowStyleFlagsTests
{
    /// <summary>Defines the native value of a pop-up window style, which is the sign bit.</summary>
    private const uint PopupValue = 0x80000000U;

    /// <summary>Verifies that the operators add, select, toggle and remove styles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Operators_CombineStylesAsync()
    {
        var caption = WindowStyleFlags.WS_CAPTION;
        var border = WindowStyleFlags.WS_BORDER;
        var dialogFrame = WindowStyleFlags.WS_DLGFRAME;

        await Assert.That(border | dialogFrame).IsEqualTo(caption);
        await Assert.That(caption & border).IsEqualTo(border);
        await Assert.That(caption ^ border).IsEqualTo(dialogFrame);
        await Assert.That(dialogFrame ^ border).IsEqualTo(caption);
        await Assert.That(caption & ~border).IsEqualTo(dialogFrame);
        await Assert.That((~WindowStyleFlags.None).HasFlag(WindowStyleFlags.WS_OVERLAPPEDWINDOW)).IsTrue();
    }

    /// <summary>Verifies that a style which uses the sign bit keeps its bits in every conversion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Conversions_KeepTheSignBitAsync()
    {
        var popup = WindowStyleFlags.WS_POPUP;

        await Assert.That((int)popup).IsEqualTo(int.MinValue);
        await Assert.That((uint)popup).IsEqualTo(PopupValue);
        await Assert.That((WindowStyleFlags)int.MinValue).IsEqualTo(popup);
        await Assert.That((WindowStyleFlags)PopupValue).IsEqualTo(popup);
    }
}
