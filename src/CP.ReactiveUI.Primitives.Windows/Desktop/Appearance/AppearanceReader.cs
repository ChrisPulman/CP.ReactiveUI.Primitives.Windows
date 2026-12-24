// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Reads theme and accessibility settings and replaces missing ones with the defaults of Windows.</summary>
internal static class AppearanceReader
{
    /// <summary>The first Windows build with a light taskbar and Start menu.</summary>
    private const int LightSystemModeBuild = 18_362;

    /// <summary>The caret blink time that Windows uses until the user changes it, in milliseconds.</summary>
    private const uint DefaultCaretBlinkTime = 530;

    /// <summary>The time for which Windows shows a message until the user changes it, in seconds.</summary>
    private const uint DefaultMessageDuration = 5;

    /// <summary>Reads the theme.</summary>
    /// <param name="system">The user32 and registry functions.</param>
    /// <param name="settings">The Windows Runtime functions.</param>
    /// <returns>The theme.</returns>
    internal static ThemeSnapshot ReadTheme(ISystemSettingsApi system, IUserInterfaceSettingsApi settings) => new(
        ReadMode(system, "AppsUseLightTheme", WindowsColorMode.Light),
        ReadMode(
            system,
            "SystemUsesLightTheme",
            WindowsVersion.IsWindows10BuildOrLater(LightSystemModeBuild) ? WindowsColorMode.Light : WindowsColorMode.Dark),
        UserInterfaceSettings.ReadAccent(settings) ?? CreatePalette(DwmApi.ColorizationSystemDrawingColor),
        system.ReadPersonalization("EnableTransparency") != 0,
        ReadHighContrast(system, out _));

    /// <summary>Reads the accessibility settings.</summary>
    /// <param name="system">The user32 and registry functions.</param>
    /// <param name="settings">The Windows Runtime functions.</param>
    /// <returns>The settings.</returns>
    internal static AccessibilitySnapshot ReadAccessibility(ISystemSettingsApi system, IUserInterfaceSettingsApi settings) => new()
    {
        AreAnimationsEnabled = ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETCLIENTAREAANIMATION, 1) != 0,
        IsHighContrast = ReadHighContrast(system, out var scheme),
        HighContrastScheme = scheme,
        IsScreenReaderPresent = ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETSCREENREADER, 0) != 0,
        AreAccessKeysUnderlined = ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETKEYBOARDCUES, 0) != 0,
        IsKeyboardPreferred = ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETKEYBOARDPREF, 0) != 0,
        TextScaleFactor = UserInterfaceSettings.ReadTextScaleFactor(settings),
        FocusBorderWidth = checked((int)ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETFOCUSBORDERWIDTH, 1)),
        FocusBorderHeight = checked((int)ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETFOCUSBORDERHEIGHT, 1)),
        CaretWidth = checked((int)ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETCARETWIDTH, 1)),
        CaretBlinkInterval = ToCaretBlinkInterval(system.GetCaretBlinkTime()),
        MessageDuration = TimeSpan.FromSeconds(ReadParameter(system, SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETMESSAGEDURATION, DefaultMessageDuration)),
    };

    /// <summary>Converts the native caret blink time.</summary>
    /// <param name="milliseconds">The native result: zero is a failure, the largest number means that the caret does not blink.</param>
    /// <returns>The interval, or <see langword="null" /> when the caret does not blink.</returns>
    internal static TimeSpan? ToCaretBlinkInterval(uint milliseconds) => milliseconds switch
    {
        uint.MaxValue => null,
        0 => TimeSpan.FromMilliseconds(DefaultCaretBlinkTime),
        _ => TimeSpan.FromMilliseconds(milliseconds),
    };

    /// <summary>Reads a color mode.</summary>
    /// <param name="system">The registry functions.</param>
    /// <param name="valueName">The registry value, which is zero for the dark mode.</param>
    /// <param name="missing">The mode that Windows uses when the value does not exist.</param>
    /// <returns>The color mode.</returns>
    private static WindowsColorMode ReadMode(ISystemSettingsApi system, string valueName, WindowsColorMode missing) => system.ReadPersonalization(valueName) switch
    {
        null => missing,
        0 => WindowsColorMode.Dark,
        _ => WindowsColorMode.Light,
    };

    /// <summary>Reads whether a contrast theme is active.</summary>
    /// <param name="system">The user32 functions.</param>
    /// <param name="scheme">The name of the active contrast theme, or <see langword="null" /> when none is active.</param>
    /// <returns><see langword="true" /> when a contrast theme is active.</returns>
    private static bool ReadHighContrast(ISystemSettingsApi system, out string? scheme)
    {
        var isActive = system.TryGetHighContrast(out var flags, out scheme) && (flags & (uint)HIGHCONTRASTW_FLAGS.HCF_HIGHCONTRASTON) != 0;
        scheme = isActive ? scheme : null;
        return isActive;
    }

    /// <summary>Reads a 32-bit system parameter.</summary>
    /// <param name="system">The user32 functions.</param>
    /// <param name="action">The parameter to read.</param>
    /// <param name="missing">The result when Windows does not return the parameter.</param>
    /// <returns>The number.</returns>
    private static uint ReadParameter(ISystemSettingsApi system, SYSTEM_PARAMETERS_INFO_ACTION action, uint missing) =>
        system.TryGetParameter(action, out var value) ? value : missing;

    /// <summary>Uses one color for the accent color and all its shades.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The palette.</returns>
    private static AccentPalette CreatePalette(DrawingColor color)
    {
        var opaque = DrawingColor.FromArgb(color.R, color.G, color.B);
        return new(opaque, opaque, opaque, opaque, opaque, opaque, opaque);
    }
}
