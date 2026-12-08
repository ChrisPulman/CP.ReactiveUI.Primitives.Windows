// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;

/// <summary>Specifies the unit of measure used by GDI+.</summary>
public enum GpUnit
{
    /// <summary>Specifies a nonphysical world-coordinate unit.</summary>
    UnitWorld = 0,

    /// <summary>Specifies a variable unit used only for page transforms.</summary>
    UnitDisplay = 1,

    /// <summary>Specifies a device pixel.</summary>
    UnitPixel = 2,

    /// <summary>Specifies one printer point, or one seventy-second of an inch.</summary>
    UnitPoint = 3,

    /// <summary>Specifies one inch.</summary>
    UnitInch = 4,

    /// <summary>Specifies one three-hundredth of an inch.</summary>
    UnitDocument = 5,

    /// <summary>Specifies one millimeter.</summary>
    UnitMillimeter = 6,
}
