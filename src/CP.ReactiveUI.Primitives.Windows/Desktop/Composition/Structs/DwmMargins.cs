// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Composition.Structs;
#endif

/// <summary>Holds the distances in pixels by which the window frame reaches into the client area. It has the native layout of MARGINS.</summary>
/// <param name="Left">The distance from the left edge.</param>
/// <param name="Right">The distance from the right edge.</param>
/// <param name="Top">The distance from the top edge.</param>
/// <param name="Bottom">The distance from the bottom edge.</param>
[System.Diagnostics.DebuggerDisplay("{Left}, {Right}, {Top}, {Bottom}")]
public readonly record struct DwmMargins(int Left, int Right, int Top, int Bottom)
{
    /// <summary>Gets the margins that extend the frame over the complete client area.</summary>
    public static DwmMargins WholeWindow => new(-1, -1, -1, -1);
}
