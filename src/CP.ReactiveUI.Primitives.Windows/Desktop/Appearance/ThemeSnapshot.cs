// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>
/// Describes the colors that the user selected for Windows and for apps. Microsoft does not document where Windows stores the setting of
/// <see cref="IsTransparencyEnabled" />, so a later Windows version can move it. The value is then <see langword="true" />.
/// </summary>
/// <param name="AppMode">The color mode for apps.</param>
/// <param name="SystemMode">The color mode for the taskbar, the Start menu and other parts of Windows.</param>
/// <param name="Accent">The accent color and its shades.</param>
/// <param name="IsTransparencyEnabled">Whether windows and surfaces can be translucent.</param>
/// <param name="IsHighContrast">Whether a contrast theme is active. An app then uses the system colors instead of its own light or dark colors.</param>
[System.Diagnostics.DebuggerDisplay("Apps: {AppMode}, system: {SystemMode}")]
public sealed record ThemeSnapshot(
    WindowsColorMode AppMode,
    WindowsColorMode SystemMode,
    AccentPalette Accent,
    bool IsTransparencyEnabled,
    bool IsHighContrast);
