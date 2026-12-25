// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Reads settings that only Windows.UI.ViewManagement.UISettings documents.</summary>
internal static class UserInterfaceSettings
{
    /// <summary>The runtime class name.</summary>
    private const string ClassName = "Windows.UI.ViewManagement.UISettings";

    /// <summary>The factor for text that is not enlarged.</summary>
    private const double DefaultTextScaleFactor = 1;

    /// <summary>The interface identifier of IUISettings2.</summary>
    private static readonly Guid TextScaleInterfaceId = new("BAD82401-2721-44F9-BB91-2BB228BE442F");

    /// <summary>The interface identifier of IUISettings3.</summary>
    private static readonly Guid ColorInterfaceId = new("03021BE4-5254-4781-8194-5168F7D06D7B");

    /// <summary>Reads the accent color and its shades.</summary>
    /// <param name="api">The native functions.</param>
    /// <returns>The colors, or <see langword="null" /> when Windows does not provide all of them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AccentPalette? ReadAccent(IUserInterfaceSettingsApi api) => Read(api, ColorInterfaceId, null, ReadAccent);

    /// <summary>Reads the text size that the user selected.</summary>
    /// <param name="api">The native functions.</param>
    /// <returns>The factor, or 1 when Windows does not provide it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static double ReadTextScaleFactor(IUserInterfaceSettingsApi api) => Read(api, TextScaleInterfaceId, DefaultTextScaleFactor, ReadTextScaleFactor);

    /// <summary>Reads all accent colors.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="settings">The IUISettings3 pointer.</param>
    /// <returns>The colors, or <see langword="null" /> when one is missing.</returns>
    private static AccentPalette? ReadAccent(IUserInterfaceSettingsApi api, IntPtr settings)
    {
        var colors = new DrawingColor[UserInterfaceColorType.AccentLight3 - UserInterfaceColorType.AccentDark3 + 1];
        for (var index = 0; index < colors.Length; index++)
        {
            if (api.GetColorValue(settings, UserInterfaceColorType.AccentDark3 + index, out var color) < 0)
            {
                return null;
            }

            colors[index] = color.ToDrawingColor();
        }

        return new(
            Select(UserInterfaceColorType.Accent),
            Select(UserInterfaceColorType.AccentLight1),
            Select(UserInterfaceColorType.AccentLight2),
            Select(UserInterfaceColorType.AccentLight3),
            Select(UserInterfaceColorType.AccentDark1),
            Select(UserInterfaceColorType.AccentDark2),
            Select(UserInterfaceColorType.AccentDark3));

        DrawingColor Select(UserInterfaceColorType type) => colors[type - UserInterfaceColorType.AccentDark3];
    }

    /// <summary>Reads the text size.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="settings">The IUISettings2 pointer.</param>
    /// <returns>The factor, or 1 when it cannot be read.</returns>
    private static double ReadTextScaleFactor(IUserInterfaceSettingsApi api, IntPtr settings) =>
        api.GetTextScaleFactor(settings, out var factor) < 0 ? DefaultTextScaleFactor : factor;

    /// <summary>Creates the settings object for one read, because an object that is kept would need an owner and a thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="api">The native functions.</param>
    /// <param name="interfaceId">The interface that has the setting.</param>
    /// <param name="fallback">The result when Windows has no such object.</param>
    /// <param name="read">Reads the setting.</param>
    /// <returns>The setting.</returns>
    private static T Read<T>(IUserInterfaceSettingsApi api, Guid interfaceId, T fallback, Func<IUserInterfaceSettingsApi, IntPtr, T> read)
    {
        if (!WindowsVersion.IsWindows10OrLater)
        {
            return fallback;
        }

        var initialization = api.Initialize();
        try
        {
            if (api.Activate(ClassName, interfaceId, out var settings) < 0)
            {
                return fallback;
            }

            try
            {
                return read(api, settings);
            }
            finally
            {
                api.Release(settings);
            }
        }
        finally
        {
            if (initialization >= 0)
            {
                api.Uninitialize();
            }
        }
    }
}
