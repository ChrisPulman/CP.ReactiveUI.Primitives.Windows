// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the title bar, the border and the material of a window.</summary>
public sealed class DwmWindowAppearanceTests
{
    /// <summary>The HRESULT for a failure that has no special meaning.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The native color for a color that Windows selects.</summary>
    private const uint DefaultColor = 0xFFFFFFFF;

    /// <summary>Verifies a color is converted to the order blue, green, red without its alpha value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToColorReference_Channels_AreReversedAsync()
    {
        await Assert.That(DwmApi.ToColorReference(Color.Red)).IsEqualTo(0x000000FFU);
        await Assert.That(DwmApi.ToColorReference(Color.Blue)).IsEqualTo(0x00FF0000U);
        await Assert.That(DwmApi.ToColorReference(Color.FromArgb(0, 0x12, 0x34, 0x56))).IsEqualTo(0x00563412U);
        await Assert.That(DwmApi.ToColorReference(null)).IsEqualTo(DefaultColor);
    }

    /// <summary>Verifies the material comes from Windows, and a failure gives the automatic one.</summary>
    /// <param name="result">The native result.</param>
    /// <param name="expected">The expected material.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, DwmSystemBackdropType.MainWindow)]
    [Arguments(Failure, DwmSystemBackdropType.Auto)]
    public async Task GetSystemBackdrop_NativeResult_IsConvertedAsync(int result, DwmSystemBackdropType expected)
    {
        var requested = default(DwmWindowAttributes);
        using var operation = DwmApi.OverrideUIntWindowAttributeOperationForTesting((IntPtr _, DwmWindowAttributes attribute, out uint value, int _) =>
        {
            requested = attribute;
            value = (uint)DwmSystemBackdropType.MainWindow;
            return (HResult)result;
        });

        await Assert.That(DwmApi.GetSystemBackdrop(IntPtr.Zero)).IsEqualTo(expected);
        await Assert.That(requested).IsEqualTo(DwmWindowAttributes.SystemBackdropType);
    }

    /// <summary>Verifies each member sets its own attribute to the native value, and its result is that of Windows.</summary>
    /// <param name="result">The native result.</param>
    /// <param name="expected">The expected result of each member.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, true)]
    [Arguments(Failure, false)]
    public async Task Setters_Values_UseTheirAttributesAsync(int result, bool expected)
    {
        const uint NoColor = 0xFFFFFFFE;
        const uint RedColor = 0x000000FF;
        List<(IntPtr Window, DwmWindowAttributes Attribute, uint Value)> calls = [];
        var window = new IntPtr(One);
        using var operation = DwmApi.OverrideSetWindowAttributeForTesting((handle, attribute, value) =>
        {
            calls.Add((handle, attribute, value));
            return (HResult)result;
        });

        bool[] results =
        [
            DwmApi.SetImmersiveDarkMode(window, true),
            DwmApi.SetImmersiveDarkMode(window, false),
            DwmApi.SetSystemBackdrop(window, DwmSystemBackdropType.TabbedWindow),
            DwmApi.SetBorderColor(window, Color.Red),
            DwmApi.SetBorderColor(window, Color.Transparent),
            DwmApi.SetBorderColor(window, null),
            DwmApi.SetCaptionColor(window, Color.Red),
            DwmApi.SetCaptionTextColor(window, null),
        ];

        await Assert.That(calls).IsEquivalentTo(
            [
                (window, DwmWindowAttributes.UseImmersiveDarkMode, 1U),
                (window, DwmWindowAttributes.UseImmersiveDarkMode, 0U),
                (window, DwmWindowAttributes.SystemBackdropType, UIntFour),
                (window, DwmWindowAttributes.BorderColor, RedColor),
                (window, DwmWindowAttributes.BorderColor, NoColor),
                (window, DwmWindowAttributes.BorderColor, DefaultColor),
                (window, DwmWindowAttributes.CaptionColor, RedColor),
                (window, DwmWindowAttributes.TextColor, DefaultColor),
            ],
            CollectionOrdering.Matching);
        await Assert.That(Array.TrueForAll(results, accepted => accepted == expected)).IsTrue();
    }

    /// <summary>Verifies a missing window changes nothing and is no exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingWindow_ReturnFalseAsync()
    {
        bool[] results =
        [
            DwmApi.SetImmersiveDarkMode(IntPtr.Zero, true),
            DwmApi.SetImmersiveDarkMode(IntPtr.Zero, false),
            DwmApi.SetSystemBackdrop(IntPtr.Zero, DwmSystemBackdropType.TabbedWindow),
            DwmApi.SetBorderColor(IntPtr.Zero, null),
            DwmApi.SetBorderColor(IntPtr.Zero, Color.Red),
            DwmApi.SetBorderColor(IntPtr.Zero, Color.Transparent),
            DwmApi.SetCaptionColor(IntPtr.Zero, Color.Red),
            DwmApi.SetCaptionTextColor(IntPtr.Zero, Color.White),
            DwmApi.ExtendFrameIntoClientArea(IntPtr.Zero, DwmMargins.WholeWindow),
        ];

        await Assert.That(DwmApi.GetSystemBackdrop(IntPtr.Zero)).IsEqualTo(DwmSystemBackdropType.Auto);
        await Assert.That(Array.TrueForAll(results, static result => !result)).IsTrue();
    }

    /// <summary>
    /// Verifies a real window. Windows accepts the three colors from version 11 on and the material from version 11 22H2 on. It accepts the
    /// dark mode earlier than documented.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_RealWindow_MatchWindowsVersionAsync()
    {
        using var form = new Form();
        var isBackdropSupported = DwmApi.SetSystemBackdrop(form.Handle, DwmSystemBackdropType.MainWindow);
        var areColorsSupported = DwmApi.SetCaptionColor(form.Handle, Color.Red);

        await Assert.That(DwmApi.GetSystemBackdrop(form.Handle)).IsEqualTo(isBackdropSupported ? DwmSystemBackdropType.MainWindow : DwmSystemBackdropType.Auto);
        await Assert.That(DwmApi.SetImmersiveDarkMode(form.Handle, true) || !areColorsSupported).IsTrue();
        await Assert.That(DwmApi.SetBorderColor(form.Handle, Color.Transparent)).IsEqualTo(areColorsSupported);
        await Assert.That(DwmApi.SetCaptionTextColor(form.Handle, null)).IsEqualTo(areColorsSupported);
        await Assert.That(DwmApi.ExtendFrameIntoClientArea(form.Handle, DwmMargins.WholeWindow)).IsEqualTo(DwmApi.IsDwmEnabled);
    }

    /// <summary>Verifies the margins have the native order: left, right, top, bottom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DwmMargins_NativeLayout_IsLeftRightTopBottomAsync()
    {
        var margins = new DwmMargins(One, Two, Three, Four);
        var native = Unsafe.As<DwmMargins, global::Windows.Win32.UI.Controls.MARGINS>(ref margins);

        await Assert.That((native.cxLeftWidth, native.cxRightWidth, native.cyTopHeight, native.cyBottomHeight)).IsEqualTo((margins.Left, margins.Right, margins.Top, margins.Bottom));
        await Assert.That(Unsafe.SizeOf<DwmMargins>()).IsEqualTo(Unsafe.SizeOf<global::Windows.Win32.UI.Controls.MARGINS>());
        await Assert.That(DwmMargins.WholeWindow).IsEqualTo(new(-1, -1, -1, -1));
    }
}
