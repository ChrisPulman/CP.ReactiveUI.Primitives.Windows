// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Enums;
#endif
/// <summary>
///     A raster-operation code. These codes define how the color data for the source rectangle is to be combined with the
///     color data for the destination rectangle to achieve the final color.
/// </summary>
[Flags]
public enum DrawIconExFlags
{
    /// <summary>No draw-icon flags are enabled.</summary>
    None = 0,
    /// <summary>Draws the icon or cursor using the mask.</summary>
    DI_MASK = 1 << 0,
    /// <summary>Draws the icon or cursor using the image.</summary>
    DI_IMAGE = 1 << 1,
    /// <summary>Combines DI_IMAGE and DI_MASK.</summary>
    DI_NORMAL = DI_MASK | DI_IMAGE,
    /// <summary>This flag is ignored.</summary>
    DI_COMPAT = 1 << 2,
    /// <summary>Uses system metric icon values when width and height are zero.</summary>
    DI_DEFAULTSIZE = 1 << 3,
    /// <summary>Draws the icon as an unmirrored icon.</summary>
    DI_NOMIRROR = 1 << 4,
}
