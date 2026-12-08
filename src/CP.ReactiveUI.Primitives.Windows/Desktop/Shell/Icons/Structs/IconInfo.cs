// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs;
#endif
/// <summary>Contains information about an icon or a cursor.</summary>
[DebuggerDisplay("IsIcon = {IsIcon}, Hotspot = {Hotspot}")]
public readonly struct IconInfo : IEquatable<IconInfo>
{
    /// <summary>Stores whether this structure describes an icon.</summary>
    private readonly int _isIcon;

    /// <summary>Stores the hotspot x-coordinate.</summary>
    private readonly int _hotspotX;

    /// <summary>Stores the hotspot y-coordinate.</summary>
    private readonly int _hotspotY;

    /// <summary>Stores the bitmask bitmap handle.</summary>
    private readonly IntPtr _maskBitmapHandle;

    /// <summary>Stores the color bitmap handle.</summary>
    private readonly IntPtr _colorBitmapHandle;

    /// <summary>Gets or sets a value indicating whether this structure defines an icon or a cursor.</summary>
    public bool IsIcon
    {
        get => _isIcon != 0;
        set => Unsafe.AsRef(in _isIcon) = (value ? 1 : 0);
    }

    /// <summary>Gets or sets the coordinates of a cursor hot spot.</summary>
    public NativePoint Hotspot
    {
        get => new(_hotspotX, _hotspotY);
        set
        {
            Unsafe.AsRef(in _hotspotX) = value.X;
            Unsafe.AsRef(in _hotspotY) = value.Y;
        }
    }

    /// <summary>Gets a new owning icon bitmask bitmap handle that the caller must dispose.</summary>
    public SafeHBitmapHandle BitmaskBitmapHandle => CreateBitmaskBitmapHandle();

    /// <summary>Gets a new owning icon color bitmap handle that the caller must dispose.</summary>
    public SafeHBitmapHandle ColorBitmapHandle => CreateColorBitmapHandle();

    /// <summary>Determines whether two icon information values are equal.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>A value indicating whether the values are equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(IconInfo left, IconInfo right) => left.Equals(right);

    /// <summary>Determines whether two icon information values are not equal.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>A value indicating whether the values are not equal.</returns>
    public static bool operator !=(IconInfo left, IconInfo right) => !left.Equals(right);

    /// <summary>Creates an owning bitmask bitmap handle that the caller must dispose.</summary>
    /// <returns>A new owning handle for the native bitmap.</returns>
    public SafeHBitmapHandle CreateBitmaskBitmapHandle() => new(_maskBitmapHandle);

    /// <summary>Creates an owning color bitmap handle that the caller must dispose.</summary>
    /// <returns>A new owning handle for the native bitmap.</returns>
    public SafeHBitmapHandle CreateColorBitmapHandle() => new(_colorBitmapHandle);

    /// <inheritdoc />
    public bool Equals(IconInfo other) =>
        _isIcon == other._isIcon
        && _hotspotX == other._hotspotX
        && _hotspotY == other._hotspotY
        && _maskBitmapHandle == other._maskBitmapHandle
        && _colorBitmapHandle == other._colorBitmapHandle;

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is IconInfo other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(_isIcon, _hotspotX, _hotspotY, _maskBitmapHandle, _colorBitmapHandle);
}
