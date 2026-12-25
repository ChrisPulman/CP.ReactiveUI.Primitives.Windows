// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>One message of a finger or pen.</summary>
[System.Diagnostics.DebuggerDisplay("{Device} {PointerId} {Action}")]
public sealed record PointerInput
{
    /// <summary>Gets the identifier of the pointer, which stays the same until the pointer goes out of range.</summary>
    public uint PointerId { get; init; }

    /// <summary>Gets what the pointer did.</summary>
    public PointerAction Action { get; init; }

    /// <summary>Gets the kind of device.</summary>
    public PointerDeviceKind Device { get; init; }

    /// <summary>Gets the position on the screen, in pixels.</summary>
    public NativePoint Position { get; init; }

    /// <summary>Gets the local time of the input.</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>Gets a value indicating whether the pointer touches the screen. This can also be so for <see cref="PointerAction.CaptureLost"/>.</summary>
    public bool IsInContact { get; init; }

    /// <summary>Gets a value indicating whether this is the pointer that Windows also translates to mouse input.</summary>
    public bool IsPrimary { get; init; }

    /// <summary>Gets a value indicating whether the device is confident that the input is intended, and no palm for example.</summary>
    public bool IsConfident { get; init; }

    /// <summary>Gets a value indicating whether the interaction ended abnormally, so that its effects should be undone.</summary>
    public bool IsCanceled { get; init; }

    /// <summary>Gets the pressure from 0 to 1, or <see langword="null"/> when the device does not report it.</summary>
    public double? Pressure { get; init; }

    /// <summary>Gets the clockwise rotation from 0 to 359 degrees, or <see langword="null"/> when the device does not report it.</summary>
    public int? Rotation { get; init; }

    /// <summary>Gets the tilt of a pen to the right, from -90 to 90 degrees, or <see langword="null"/> when the device does not report it.</summary>
    public int? TiltX { get; init; }

    /// <summary>Gets the tilt of a pen toward the user, from -90 to 90 degrees, or <see langword="null"/> when the device does not report it.</summary>
    public int? TiltY { get; init; }

    /// <summary>Gets the screen area that a finger covers, in pixels, or <see langword="null"/> when the device does not report it.</summary>
    public NativeRect? ContactArea { get; init; }

    /// <summary>Gets the buttons of a pen.</summary>
    public PenButtons PenButtons { get; init; }
}
