// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for the look of windows: themes, title bars, backdrops, accessibility settings and virtual desktops.</summary>
internal static class AppearanceAotChecks
{
    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Theme", ReadTheme),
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
}
