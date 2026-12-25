// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the values and the defaults of the theme and of the accessibility settings.</summary>
public sealed class AppearanceReaderTests
{
    /// <summary>The registry value for apps.</summary>
    private const string AppValue = "AppsUseLightTheme";

    /// <summary>The registry value for Windows.</summary>
    private const string SystemValue = "SystemUsesLightTheme";

    /// <summary>The registry value for transparency.</summary>
    private const string TransparencyValue = "EnableTransparency";

    /// <summary>The first build with a light taskbar.</summary>
    private const int LightTaskbarBuild = 18_362;

    /// <summary>The caret blink time of Windows until the user changes it, in milliseconds.</summary>
    private const int DefaultBlinkTime = 530;

    /// <summary>Another caret blink time in milliseconds.</summary>
    private const int SlowBlinkTime = 1_200;

    /// <summary>The name of a contrast theme.</summary>
    private const string ContrastTheme = "Night sky";

    /// <summary>Verifies the mode for each registry value, and the default for a missing one.</summary>
    /// <param name="value">The registry value, or -1 for none.</param>
    /// <param name="expected">The expected mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, WindowsColorMode.Light)]
    [Arguments(0, WindowsColorMode.Dark)]
    [Arguments(1, WindowsColorMode.Light)]
    public async Task ReadTheme_AppMode_FollowsRegistryAsync(int value, WindowsColorMode expected)
    {
        var theme = AppearanceReader.ReadTheme(CreateSystem(AppValue, value), new FakeUserInterfaceSettingsApi());

        await Assert.That(theme.AppMode).IsEqualTo(expected);
    }

    /// <summary>Verifies the mode of Windows, whose default depends on the build.</summary>
    /// <param name="value">The registry value, or -1 for none.</param>
    /// <param name="build">The Windows build.</param>
    /// <param name="expected">The expected mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, LightTaskbarBuild, WindowsColorMode.Light)]
    [Arguments(-1, LightTaskbarBuild - 1, WindowsColorMode.Dark)]
    [Arguments(0, LightTaskbarBuild, WindowsColorMode.Dark)]
    [Arguments(1, LightTaskbarBuild - 1, WindowsColorMode.Light)]
    public async Task ReadTheme_SystemMode_FollowsRegistryAndBuildAsync(int value, int build, WindowsColorMode expected)
    {
        using var version = WindowsVersion.OverrideVersionProviderForTesting(() => new(Ten, 0, build));

        var theme = AppearanceReader.ReadTheme(CreateSystem(SystemValue, value), new FakeUserInterfaceSettingsApi());

        await Assert.That(theme.SystemMode).IsEqualTo(expected);
    }

    /// <summary>Verifies transparency is on until the user turns it off.</summary>
    /// <param name="value">The registry value, or -1 for none.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, true)]
    [Arguments(0, false)]
    [Arguments(1, true)]
    public async Task ReadTheme_Transparency_FollowsRegistryAsync(int value, bool expected)
    {
        var theme = AppearanceReader.ReadTheme(CreateSystem(TransparencyValue, value), new FakeUserInterfaceSettingsApi());

        await Assert.That(theme.IsTransparencyEnabled).IsEqualTo(expected);
    }

    /// <summary>Verifies the accent color comes from the Windows Runtime, or else from the Desktop Window Manager without its alpha value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadTheme_Accent_HasFallbackAsync()
    {
        var system = new FakeSystemSettingsApi();
        var fallback = DwmApi.ColorizationSystemDrawingColor;
        var opaque = Color.FromArgb(byte.MaxValue, fallback.R, fallback.G, fallback.B);
        AccentPalette expected = new(opaque, opaque, opaque, opaque, opaque, opaque, opaque);

        var available = AppearanceReader.ReadTheme(system, new FakeUserInterfaceSettingsApi());
        var missing = AppearanceReader.ReadTheme(system, new FakeUserInterfaceSettingsApi { ActivateResult = FakeUserInterfaceSettingsApi.Failure });

        await Assert.That(available.Accent.Accent.R).IsEqualTo((byte)UserInterfaceColorType.Accent);
        await Assert.That(missing.Accent).IsEqualTo(expected);
    }

    /// <summary>Verifies a contrast theme counts only when it can be read and is on, and only then has a name.</summary>
    /// <param name="isReadable">Whether Windows returns the setting.</param>
    /// <param name="flags">The HCF flags.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 1U, false)]
    [Arguments(true, 0x7EU, false)]
    [Arguments(true, 0x7FU, true)]
    public async Task Read_HighContrast_NeedsFlagAsync(bool isReadable, uint flags, bool expected)
    {
        var system = new FakeSystemSettingsApi { HasHighContrast = isReadable, HighContrastFlags = flags, HighContrastScheme = ContrastTheme };

        var theme = AppearanceReader.ReadTheme(system, new FakeUserInterfaceSettingsApi());
        var accessibility = AppearanceReader.ReadAccessibility(system, new FakeUserInterfaceSettingsApi());

        await Assert.That(theme.IsHighContrast).IsEqualTo(expected);
        await Assert.That(accessibility.IsHighContrast).IsEqualTo(expected);
        await Assert.That(accessibility.HighContrastScheme).IsEqualTo(expected ? ContrastTheme : null);
    }

    /// <summary>Verifies the defaults when Windows returns no parameter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadAccessibility_NothingAvailable_GivesDefaultsAsync()
    {
        var settings = new FakeUserInterfaceSettingsApi { ActivateResult = FakeUserInterfaceSettingsApi.Failure };

        var snapshot = AppearanceReader.ReadAccessibility(new FakeSystemSettingsApi { HasHighContrast = false }, settings);

        await Assert.That(snapshot).IsEqualTo(new AccessibilitySnapshot
        {
            AreAnimationsEnabled = true,
            TextScaleFactor = 1,
            FocusBorderWidth = 1,
            FocusBorderHeight = 1,
            CaretWidth = 1,
            CaretBlinkInterval = TimeSpan.FromMilliseconds(DefaultBlinkTime),
            MessageDuration = TimeSpan.FromSeconds(Five),
        });
    }

    /// <summary>Verifies each parameter goes to its own property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadAccessibility_DistinctValues_AreAssignedAsync()
    {
        const double TextScaleFactor = 1.75;
        var system = new FakeSystemSettingsApi { CaretBlinkTime = SlowBlinkTime };
        system.Parameters[SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETCLIENTAREAANIMATION] = 0;
        system.Parameters[SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETFOCUSBORDERWIDTH] = Two;
        system.Parameters[SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETFOCUSBORDERHEIGHT] = Three;
        system.Parameters[SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETCARETWIDTH] = Four;
        system.Parameters[SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETMESSAGEDURATION] = Seven;

        var snapshot = AppearanceReader.ReadAccessibility(system, new FakeUserInterfaceSettingsApi { TextScaleFactor = TextScaleFactor });

        await Assert.That(snapshot.AreAnimationsEnabled).IsFalse();
        await Assert.That(snapshot.TextScaleFactor).IsEqualTo(TextScaleFactor);
        await Assert.That(snapshot.FocusBorderWidth).IsEqualTo(Two);
        await Assert.That(snapshot.FocusBorderHeight).IsEqualTo(Three);
        await Assert.That(snapshot.CaretWidth).IsEqualTo(Four);
        await Assert.That(snapshot.CaretBlinkInterval).IsEqualTo(TimeSpan.FromMilliseconds(SlowBlinkTime));
        await Assert.That(snapshot.MessageDuration).IsEqualTo(TimeSpan.FromSeconds(Seven));
    }

    /// <summary>Verifies the parameter of each switch that is off by default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadAccessibility_Switches_UseOwnParametersAsync()
    {
        await Assert.That(ReadWith(SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETSCREENREADER)).IsEqualTo((true, false, false));
        await Assert.That(ReadWith(SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETKEYBOARDCUES)).IsEqualTo((false, true, false));
        await Assert.That(ReadWith(SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETKEYBOARDPREF)).IsEqualTo((false, false, true));

        static (bool ScreenReader, bool AccessKeys, bool Keyboard) ReadWith(SYSTEM_PARAMETERS_INFO_ACTION action)
        {
            var system = new FakeSystemSettingsApi();
            system.Parameters[action] = 1;
            var snapshot = AppearanceReader.ReadAccessibility(system, new FakeUserInterfaceSettingsApi());
            return (snapshot.IsScreenReaderPresent, snapshot.AreAccessKeysUnderlined, snapshot.IsKeyboardPreferred);
        }
    }

    /// <summary>Verifies a caret that does not blink has no interval.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public async Task ToCaretBlinkInterval_Infinite_IsNullAsync() => await Assert.That(AppearanceReader.ToCaretBlinkInterval(uint.MaxValue)).IsNull();

    /// <summary>Creates settings with at most one registry value.</summary>
    /// <param name="name">The value name.</param>
    /// <param name="value">The number, or a negative one for a missing value.</param>
    /// <returns>The settings.</returns>
    private static FakeSystemSettingsApi CreateSystem(string name, int value)
    {
        var system = new FakeSystemSettingsApi();
        if (value >= 0)
        {
            system.Personalization[name] = value;
        }

        return system;
    }
}
