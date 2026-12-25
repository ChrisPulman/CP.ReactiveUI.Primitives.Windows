// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the flashing of windows.</summary>
public sealed class WindowAttentionTests
{
    /// <summary>The handle of a window.</summary>
    private const int WindowHandle = 0x1234;

    /// <summary>FLASHW_TIMERNOFG from winuser.h.</summary>
    private const uint UntilForeground = 0x0C;

    /// <summary>The longest interval that Windows accepts.</summary>
    private static readonly TimeSpan LongestInterval = TimeSpan.FromMilliseconds(uint.MaxValue);

    /// <summary>Verifies a request flashes until the window is in the foreground, and stops once when it is disposed.</summary>
    /// <param name="parts">The parts to flash.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowFlashParts.Caption)]
    [Arguments(WindowFlashParts.TaskbarButton)]
    [Arguments(WindowFlashParts.All)]
    public async Task Request_Disposal_StopsOnceAsync(WindowFlashParts parts)
    {
        List<(IntPtr Window, uint Flags, uint Count, uint Interval)> calls = [];

        var request = WindowAttention.Request((IntPtr)WindowHandle, parts, (window, flags, count, interval) => calls.Add((window, flags, count, interval)));
        request.Dispose();
        request.Dispose();

        await Assert.That(calls).IsEquivalentTo(
            [((IntPtr)WindowHandle, (uint)parts | UntilForeground, 0U, 0U), ((IntPtr)WindowHandle, 0U, 0U, 0U)],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the number of flashes and the interval reach Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Flash_CountAndInterval_ReachWindowsAsync()
    {
        List<(IntPtr Window, uint Flags, uint Count, uint Interval)> calls = [];
        FlashWindowOperation flash = (window, flags, count, interval) => calls.Add((window, flags, count, interval));

        WindowAttention.Flash((IntPtr)WindowHandle, WindowFlashParts.TaskbarButton, Three, TimeSpan.Zero, flash);
        WindowAttention.Flash((IntPtr)WindowHandle, WindowFlashParts.All, One, LongestInterval, flash);
        WindowAttention.Stop((IntPtr)WindowHandle, flash);

        await Assert.That(calls).IsEquivalentTo(
            [((IntPtr)WindowHandle, (uint)Two, (uint)Three, 0U), ((IntPtr)WindowHandle, (uint)Three, 1U, uint.MaxValue), ((IntPtr)WindowHandle, 0U, 0U, 0U)],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the numbers of the parts.</summary>
    /// <param name="parts">The parts.</param>
    /// <param name="expected">The value in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowFlashParts.None, 0)]
    [Arguments(WindowFlashParts.Caption, 1)]
    [Arguments(WindowFlashParts.TaskbarButton, 2)]
    [Arguments(WindowFlashParts.All, 3)]
    public async Task WindowFlashParts_HasTheNativeValueAsync(WindowFlashParts parts, int expected) =>
        await Assert.That((int)parts).IsEqualTo(expected);

    /// <summary>Verifies the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Methods_InvalidArguments_ThrowAsync()
    {
        const WindowFlashParts UnknownPart = (WindowFlashParts)UntilForeground;

        await Assert.That(static () => WindowAttention.Request(IntPtr.Zero, WindowFlashParts.None)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => WindowAttention.Request(IntPtr.Zero, UnknownPart)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => WindowAttention.Flash(IntPtr.Zero, WindowFlashParts.None, One, TimeSpan.Zero))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => WindowAttention.Flash(IntPtr.Zero, WindowFlashParts.All, Zero, TimeSpan.Zero))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => WindowAttention.Flash(IntPtr.Zero, WindowFlashParts.All, One, TimeSpan.FromMilliseconds(-One)))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => WindowAttention.Flash(IntPtr.Zero, WindowFlashParts.All, One, LongestInterval + TimeSpan.FromMilliseconds(One)))
            .ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the native function with a real window and without a window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Methods_RealWindow_DoNotThrowAsync()
    {
        using var form = new Form();
        IntPtr[] windows = [form.Handle, IntPtr.Zero];
        foreach (var window in windows)
        {
            await Assert.That(() =>
            {
                WindowAttention.Request(window).Dispose();
                WindowAttention.Flash(window, WindowFlashParts.TaskbarButton, One, TimeSpan.Zero);
                WindowAttention.Stop(window);
            }).ThrowsNothing();
        }
    }
}
