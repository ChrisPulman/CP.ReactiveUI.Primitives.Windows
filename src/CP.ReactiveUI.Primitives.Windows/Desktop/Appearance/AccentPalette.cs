// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Holds the accent color of the user and the shades that Windows derives from it.</summary>
/// <param name="Accent">The accent color.</param>
/// <param name="Light1">The light accent color.</param>
/// <param name="Light2">The lighter accent color.</param>
/// <param name="Light3">The lightest accent color.</param>
/// <param name="Dark1">The dark accent color.</param>
/// <param name="Dark2">The darker accent color.</param>
/// <param name="Dark3">The darkest accent color.</param>
[System.Diagnostics.DebuggerDisplay("{Accent}")]
public sealed record AccentPalette(
    DrawingColor Accent,
    DrawingColor Light1,
    DrawingColor Light2,
    DrawingColor Light3,
    DrawingColor Dark1,
    DrawingColor Dark2,
    DrawingColor Dark3);
