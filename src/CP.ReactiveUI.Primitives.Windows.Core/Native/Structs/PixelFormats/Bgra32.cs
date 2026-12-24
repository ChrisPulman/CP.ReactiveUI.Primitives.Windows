// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

/// <summary>
/// Represents a pixel in BGRA format (Blue, Green, Red, Alpha) - 32 bits per pixel.
/// This is the native format for Format32bppArgb in System.Drawing.
/// </summary>
/// <param name="r">The red component.</param>
/// <param name="g">The green component.</param>
/// <param name="b">The blue component.</param>
/// <param name="a">The alpha component.</param>
[System.Diagnostics.DebuggerDisplay("Bgra32: {B}")]
public readonly struct Bgra32(byte r, byte g, byte b, byte a = byte.MaxValue) : IEquatable<Bgra32>
{
    /// <summary>The maximum channel value for an opaque pixel component.</summary>
    private const byte MaxChannelValue = byte.MaxValue;

    /// <summary>Gets the blue component value.</summary>
    public byte B { get; } = b;

    /// <summary>Gets the green component value.</summary>
    public byte G { get; } = g;

    /// <summary>Gets the red component value.</summary>
    public byte R { get; } = r;

    /// <summary>Gets the alpha component value.</summary>
    public byte A { get; } = a;

    /// <summary>Compares two <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats.Bgra32" /> objects for equality.</summary>
    /// <param name="left">The left pixel.</param>
    /// <param name="right">The right pixel.</param>
    /// <returns>true when the pixels have equal channels.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Bgra32 left, Bgra32 right) => left.Equals(right);

    /// <summary>Compares two <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats.Bgra32" /> objects for inequality.</summary>
    /// <param name="left">The left pixel.</param>
    /// <param name="right">The right pixel.</param>
    /// <returns>true when the pixels have any different channel.</returns>
    public static bool operator !=(Bgra32 left, Bgra32 right) => !left.Equals(right);

    /// <summary>Blends a source pixel over a target pixel, both with straight alpha, and stores the combined coverage in the target alpha.</summary>
    /// <param name="target">The target pixel to blend onto.</param>
    /// <param name="source">The source pixel to blend from.</param>
    public static void AlphaBlend(ref Bgra32 target, Bgra32 source)
    {
        checked
        {
            if (source.A == 0)
            {
                return;
            }

            var sourceWeight = source.A * MaxChannelValue;
            var targetWeight = target.A * (MaxChannelValue - source.A);
            var totalWeight = sourceWeight + targetWeight;
            target = new(
                (byte)(((source.R * sourceWeight) + (target.R * targetWeight)) / totalWeight),
                (byte)(((source.G * sourceWeight) + (target.G * targetWeight)) / totalWeight),
                (byte)(((source.B * sourceWeight) + (target.B * targetWeight)) / totalWeight),
                (byte)(totalWeight / MaxChannelValue));
        }
    }

    /// <summary>Compares this pixel with another <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats.Bgra32" /> for equality.</summary>
    /// <param name="other">The pixel to compare with this instance.</param>
    /// <returns>true when all channels match.</returns>
    public bool Equals(Bgra32 other) =>
        B == other.B && G == other.G && R == other.R && A == other.A;

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is Bgra32 other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(B, G, R, A);

    /// <inheritdoc />
    public override string ToString() => $"Bgra32({R}, {G}, {B}, {A})";

    /// <summary>Blends a source pixel over a target pixel which is always opaque, and ignores the target alpha.</summary>
    /// <param name="target">The target pixel to blend onto.</param>
    /// <param name="source">The source pixel to blend from.</param>
    internal static void AlphaBlendOpaque(ref Bgra32 target, Bgra32 source)
    {
        var opaqueTarget = new Bgra32(target.R, target.G, target.B);
        AlphaBlend(ref opaqueTarget, source);
        target = opaqueTarget;
    }
}
