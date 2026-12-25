// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the description of thumbnail buttons and its native form.</summary>
public sealed class ThumbnailButtonTests
{
    /// <summary>The number of characters that Windows can show.</summary>
    private const int Limit = 259;

    /// <summary>The identifier of the first button.</summary>
    private const uint FirstButton = 0xA000;

    /// <summary>Verifies the values of a new button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_Values_AreKeptAsync()
    {
        using var icon = CreateIcon();
        ThumbnailButton button = new(icon, "Play");

        await Assert.That(button.Icon).IsSameReferenceAs(icon);
        await Assert.That(button.ToolTip).IsEqualTo("Play");
        await Assert.That(button.IsEnabled).IsTrue();
        await Assert.That(button.IsHidden || button.ClosesThumbnail || button.HasNoBackground).IsFalse();
        await Assert.That(static () => new ThumbnailButton(null!, "Play")).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => new ThumbnailButton(icon, null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Verifies a tooltip is cut to the length that Windows can show, but not between the two halves of a character.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToolTip_TooLong_IsCutAsync()
    {
        const string Smiley = "\U0001F600";
        using var icon = CreateIcon();
        string fitting = new('a', Limit);
        string beforeSmiley = new('a', Limit - One);

        await Assert.That(ThumbnailButton.MaximumToolTipLength).IsEqualTo(Limit);
        await Assert.That(new ThumbnailButton(icon, fitting).ToolTip).IsEqualTo(fitting);
        await Assert.That(new ThumbnailButton(icon, $"{fitting}b").ToolTip).IsEqualTo(fitting);
        await Assert.That(new ThumbnailButton(icon, $"{beforeSmiley}{Smiley}").ToolTip).IsEqualTo(beforeSmiley);
    }

    /// <summary>Verifies the native buttons have the text, the icon and the flags of their description, and the unused ones are hidden.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThumbnailToolbar_Create_ConvertsEveryPropertyAsync()
    {
        using var icon = CreateIcon();
        string longToolTip = new('a', Limit);
        using var toolbar = ThumbnailToolbar.Create(
        [
            new(icon, longToolTip),
            new(icon, "Second") { IsEnabled = false, IsHidden = true, ClosesThumbnail = true, HasNoBackground = true },
        ]);
        var (first, second, last) = (toolbar.Buttons[Zero], toolbar.Buttons[One], toolbar.Buttons[Six]);

        await Assert.That(toolbar.Buttons.Length).IsEqualTo(Seven);
        await Assert.That(first.szTip.ToString()).IsEqualTo(longToolTip);
        await Assert.That(first.dwMask).IsEqualTo(THUMBBUTTONMASK.THB_ICON | THUMBBUTTONMASK.THB_TOOLTIP | THUMBBUTTONMASK.THB_FLAGS);
        await Assert.That(first.dwFlags).IsEqualTo(THUMBBUTTONFLAGS.THBF_ENABLED);
        await Assert.That((nint)first.hIcon).IsNotEqualTo(Zero);
        await Assert.That((nint)first.hIcon).IsNotEqualTo((nint)second.hIcon);
        await Assert.That(second.iId).IsEqualTo(FirstButton + One);
        await Assert.That(second.dwFlags).IsEqualTo(
            THUMBBUTTONFLAGS.THBF_DISABLED | THUMBBUTTONFLAGS.THBF_HIDDEN | THUMBBUTTONFLAGS.THBF_DISMISSONCLICK | THUMBBUTTONFLAGS.THBF_NOBACKGROUND);
        await Assert.That(last.iId).IsEqualTo(FirstButton + Six);
        await Assert.That(last.dwMask).IsEqualTo(THUMBBUTTONMASK.THB_FLAGS);
        await Assert.That(last.dwFlags).IsEqualTo(THUMBBUTTONFLAGS.THBF_HIDDEN);
    }

    /// <summary>Creates an icon that the test owns.</summary>
    /// <returns>The icon.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SafeIconHandle CreateIcon() => Icons.NativeIconMethods.CopyIcon(SystemIcons.Information.Handle);
}
