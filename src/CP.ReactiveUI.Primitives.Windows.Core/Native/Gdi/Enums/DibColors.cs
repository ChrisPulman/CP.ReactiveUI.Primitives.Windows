// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;

/// <summary>Defines how to interpret values in a device-independent bitmap color table.</summary>
public enum DibColors
{
    /// <summary>Specifies a color table containing literal RGB values.</summary>
    RgbColors = 0,

    /// <summary>Specifies a color table containing indexes into the current logical palette.</summary>
    PalColors = 1,

    /// <summary>Specifies that DIB pixels index the current logical palette.</summary>
    PalIndices = 2,
}
