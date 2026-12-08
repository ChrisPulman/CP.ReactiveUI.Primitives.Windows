// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display;
#endif

/// <summary>Defines the clockwise rotation applied to a display target.</summary>
public enum DisplayRotation
{
    /// <summary>The rotation has not been specified.</summary>
    None = 0,
    /// <summary>No rotation.</summary>
    Identity = 1,
    /// <summary>A 90 degree rotation.</summary>
    Rotate90 = 2,
    /// <summary>A 180 degree rotation.</summary>
    Rotate180 = 3,
    /// <summary>A 270 degree rotation.</summary>
    Rotate270 = 4,
}
