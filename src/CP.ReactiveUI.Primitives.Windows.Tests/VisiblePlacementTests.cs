// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies where a restored window can be, without a window.</summary>
public sealed class VisiblePlacementTests
{
    /// <summary>The working area of the primary display.</summary>
    private static readonly NativeRect PrimaryArea = new(0, 0, OneThousandNineHundredTwenty, 1_040);

    /// <summary>The working area of a display to the right of the primary one.</summary>
    private static readonly NativeRect SecondArea = new(OneThousandNineHundredTwenty, 0, OneThousandTwoHundredEighty, 984);

    /// <summary>Verifies a window stays when the user can reach its title bar.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(100, 100, 800, 600)]
    [Arguments(1700, 100, 800, 600)]
    [Arguments(-7, -7, 1934, 1054)]
    [Arguments(1900, 100, 20, 10)]
    [Arguments(1820, 100, 800, 600)]
    [Arguments(100, -16, 800, 600)]
    public async Task FindReachableBounds_ReachableTitleBar_IsNullAsync(int x, int y, int width, int height) =>
        await Assert.That(VisiblePlacement.FindReachableBounds(new(x, y, width, height), [CreateDisplay(PrimaryArea, true)])).IsNull();

    /// <summary>Verifies a window without a reachable title bar moves into the only display and shrinks only when it does not fit.</summary>
    /// <param name="bounds">The left edge, the top edge, the width and the height.</param>
    /// <param name="expected">The expected left edge, top edge, width and height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(new[] { 3000, 100, 800, 600 }, new[] { 1120, 100, 800, 600 })]
    [Arguments(new[] { 100, -300, 800, 400 }, new[] { 100, 0, 800, 400 })]
    [Arguments(new[] { 0, 1030, 2500, 1500 }, new[] { 0, 0, 1920, 1040 })]
    [Arguments(new[] { 1821, 100, 800, 600 }, new[] { 1120, 100, 800, 600 })]
    [Arguments(new[] { 100, -17, 800, 600 }, new[] { 100, 0, 800, 600 })]
    public async Task FindReachableBounds_HiddenTitleBar_MovesInsideAsync(int[] bounds, int[] expected) =>
        await Assert.That(VisiblePlacement.FindReachableBounds(ToRect(bounds), [CreateDisplay(PrimaryArea, true)])).IsEqualTo(ToRect(expected));

    /// <summary>Verifies the display that shows most of the window wins, whatever the order of the displays is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindReachableBounds_TwoDisplays_UsesTheOneWithTheLargestPartAsync()
    {
        const int Left = 3_150;
        const int ExpectedLeft = 2_400;
        NativeRect bounds = new(Left, Hundred, FourHundred + FourHundred, NineHundred - ThreeHundred);
        NativeRect expected = new(ExpectedLeft, Hundred, bounds.Width, bounds.Height);
        var primary = CreateDisplay(PrimaryArea, true);
        var second = CreateDisplay(SecondArea, false);

        await Assert.That(VisiblePlacement.FindReachableBounds(bounds, [primary, second])).IsEqualTo(expected);
        await Assert.That(VisiblePlacement.FindReachableBounds(bounds, [second, primary])).IsEqualTo(expected);
    }

    /// <summary>Verifies a window that no display shows goes to the primary display, and stays when there is no display.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindReachableBounds_NoOverlap_UsesThePrimaryDisplayAsync()
    {
        NativeRect bounds = new(-FourThousandEightHundred, Hundred, FourHundred, ThreeHundred);

        await Assert.That(VisiblePlacement.FindReachableBounds(bounds, [CreateDisplay(SecondArea, false), CreateDisplay(PrimaryArea, true)])).IsEqualTo(new(0, Hundred, FourHundred, ThreeHundred));
        await Assert.That(VisiblePlacement.FindReachableBounds(bounds, [])).IsNull();
    }

    /// <summary>Verifies a minimized window opens as it was before, and other states stay.</summary>
    /// <param name="command">The saved show state.</param>
    /// <param name="flags">The saved flags.</param>
    /// <param name="expected">The show state to apply.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ShowWindowCommands.ShowMinimized, WindowPlacementFlags.None, ShowWindowCommands.Normal)]
    [Arguments(ShowWindowCommands.ShowMinimized, WindowPlacementFlags.RestoreToMaximized, ShowWindowCommands.Maximize)]
    [Arguments(ShowWindowCommands.Minimize, WindowPlacementFlags.None, ShowWindowCommands.Normal)]
    [Arguments(ShowWindowCommands.ShowMinNoActivation, WindowPlacementFlags.RestoreToMaximized, ShowWindowCommands.Maximize)]
    [Arguments(ShowWindowCommands.Normal, WindowPlacementFlags.RestoreToMaximized, ShowWindowCommands.Normal)]
    [Arguments(ShowWindowCommands.Maximize, WindowPlacementFlags.None, ShowWindowCommands.Maximize)]
    public async Task Open_ShowState_IsNeverMinimizedAsync(ShowWindowCommands command, WindowPlacementFlags flags, ShowWindowCommands expected)
    {
        var placement = WindowPlacement.Create();
        placement.ShowCmd = command;
        placement.Flags = flags;
        placement.NormalPosition = PrimaryArea;

        var opened = VisiblePlacement.Open(placement);

        await Assert.That(opened.ShowCmd).IsEqualTo(expected);
        await Assert.That(opened.Flags).IsEqualTo(WindowPlacementFlags.None);
        await Assert.That(opened.NormalPosition).IsEqualTo(PrimaryArea);
    }

    /// <summary>Creates a display.</summary>
    /// <param name="workingArea">The working area.</param>
    /// <param name="isPrimary">Whether it is the primary display.</param>
    /// <returns>The display.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static DisplayInfo CreateDisplay(NativeRect workingArea, bool isPrimary) => new() { WorkingArea = workingArea, IsPrimary = isPrimary };

    /// <summary>Creates a rectangle.</summary>
    /// <param name="values">The left edge, the top edge, the width and the height.</param>
    /// <returns>The rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NativeRect ToRect(int[] values) => new(values[Zero], values[One], values[Two], values[Three]);
}
