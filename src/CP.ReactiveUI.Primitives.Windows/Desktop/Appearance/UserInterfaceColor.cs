// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Holds a color in the layout of Windows.UI.Color.</summary>
/// <param name="A">The alpha channel.</param>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
internal readonly record struct UserInterfaceColor(byte A, byte R, byte G, byte B)
{
    /// <summary>Converts the color to a drawing color.</summary>
    /// <returns>The drawing color.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal DrawingColor ToDrawingColor() => DrawingColor.FromArgb(A, R, G, B);
}
