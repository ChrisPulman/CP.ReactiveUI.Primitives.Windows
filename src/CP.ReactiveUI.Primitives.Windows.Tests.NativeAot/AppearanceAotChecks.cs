// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition;
using CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for the look of windows: themes, title bars, backdrops, accessibility settings and virtual desktops.</summary>
internal static class AppearanceAotChecks
{
    /// <summary>The largest text size that Windows offers.</summary>
    private const double LargestTextScaleFactor = 2.25;

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Theme", ReadTheme),
        new("Accessibility", ReadAccessibility),
        new("Title bar", ChangeTitleBar),
        new("Virtual desktops", ReadVirtualDesktop),
    ];

    /// <summary>Reads the theme and receives it from the stream.</summary>
    /// <returns>The result.</returns>
    private static string ReadTheme()
    {
        using var received = new ManualResetEventSlim();
        using var subscription = ThemeMonitor.ObserveChanges().Subscribe(_ => received.Set());
        Wait(received, "theme");
        var theme = ThemeMonitor.GetSnapshot();
        _ = Positive(theme.Accent.Accent.A);
        return $"apps: {theme.AppMode}, accent: {theme.Accent.Accent}";
    }

    /// <summary>Reads the accessibility settings and receives them from the stream.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The text size is outside the documented range.</exception>
    private static string ReadAccessibility()
    {
        using var received = new ManualResetEventSlim();
        using var subscription = AccessibilityMonitor.ObserveChanges().Subscribe(_ => received.Set());
        Wait(received, "accessibility settings");
        var settings = AccessibilityMonitor.GetSnapshot();
        return settings.TextScaleFactor is >= 1 and <= LargestTextScaleFactor
            ? $"text size: {settings.TextScaleFactor}, animations: {settings.AreAnimationsEnabled}"
            : throw new InvalidOperationException($"The text size {settings.TextScaleFactor} is outside the documented range.");
    }

    /// <summary>Changes the title bar and reads the material of a window that does not exist, which Windows must reject.</summary>
    /// <returns>The result.</returns>
    private static string ChangeTitleBar()
    {
        var isDark = Expect(bool.FalseString, DwmApi.SetImmersiveDarkMode(IntPtr.Zero, true).ToString());
        var backdrop = Expect(nameof(DwmSystemBackdropType.Auto), DwmApi.GetSystemBackdrop(IntPtr.Zero).ToString());
        return $"dark: {isDark}, material: {backdrop}";
    }

    /// <summary>Asks the virtual desktop manager about a window that does not exist, and about the desktop window.</summary>
    /// <returns>The result.</returns>
    private static string ReadVirtualDesktop()
    {
        _ = Expect(bool.FalseString, new InteropWindow(IntPtr.Zero).TryGetVirtualDesktopId(out _).ToString());
        var isKnown = InteropWindowFactory.CreateFor(User32Api.GetDesktopWindow()).TryIsOnCurrentVirtualDesktop(out var isOnCurrentDesktop);
        return $"known: {isKnown}, on the current desktop: {isOnCurrentDesktop}";
    }
}
