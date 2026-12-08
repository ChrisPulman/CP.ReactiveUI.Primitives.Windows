// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.Enums;
#endif

/// <summary>Reasons supplied with Windows session-ending messages.</summary>
/// <param name="Value">The native 32-bit flag mask.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct EndSessionReasons(int Value)
{
    /// <summary>The system is shutting down or restarting (reason was not specified).</summary>
    public static readonly EndSessionReasons None;

    /// <summary>
    ///     The application is using a file that must be replaced, the system is being serviced, or system resources are exhausted.
    ///     This flag is set when the ENDSESSION_CLOSEAPP flag is set.
    /// </summary>
    public static readonly EndSessionReasons ENDSESSION_CLOSEAPP = new(1);

    /// <summary>A critical system event requires the application to close.</summary>
    public static readonly EndSessionReasons ENDSESSION_CRITICAL = new(1 << 30);

    /// <summary>The user is logging off.</summary>
    public static readonly EndSessionReasons ENDSESSION_LOGOFF = new(1 << 31);

    /// <summary>Combines two flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The union of the masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static EndSessionReasons operator |(EndSessionReasons left, EndSessionReasons right) => BitwiseOr(left, right);

    /// <summary>Finds the bits present in both flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The intersection of the masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static EndSessionReasons operator &(EndSessionReasons left, EndSessionReasons right) => BitwiseAnd(left, right);

    /// <summary>Finds the bits present in exactly one of the flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The exclusive union of the masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static EndSessionReasons operator ^(EndSessionReasons left, EndSessionReasons right) => Xor(left, right);

    /// <summary>Inverts every bit in a flag mask.</summary>
    /// <param name="style">The mask to invert.</param>
    /// <returns>The inverted mask.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static EndSessionReasons operator ~(EndSessionReasons style) => OnesComplement(style);

    /// <summary>Reads the signed native flags.</summary>
    /// <param name="style">The flags to convert.</param>
    /// <returns>The signed 32-bit value.</returns>
    public static explicit operator int(EndSessionReasons style) => style.ToInt32();

    /// <summary>Reads the native flag bits as an unsigned value.</summary>
    /// <param name="style">The flags to convert.</param>
    /// <returns>The unsigned 32-bit value with the same bits.</returns>
    public static explicit operator uint(EndSessionReasons style) => style.ToUInt32();

    /// <summary>Creates a style from a signed flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static explicit operator EndSessionReasons(int value) => FromInt32(value);

    /// <summary>Creates a style from the bits of an unsigned flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static explicit operator EndSessionReasons(uint value) => FromUInt32(value);

    /// <summary>Combines two flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The union of the masks.</returns>
    public static EndSessionReasons BitwiseOr(EndSessionReasons left, EndSessionReasons right) => new(left.Value | right.Value);

    /// <summary>Finds the bits present in both flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The intersection of the masks.</returns>
    public static EndSessionReasons BitwiseAnd(EndSessionReasons left, EndSessionReasons right) => new(left.Value & right.Value);

    /// <summary>Finds the bits present in exactly one flag mask.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The exclusive union of the masks.</returns>
    public static EndSessionReasons Xor(EndSessionReasons left, EndSessionReasons right) => new(left.Value ^ right.Value);

    /// <summary>Inverts every bit in a flag mask.</summary>
    /// <param name="style">The mask to invert.</param>
    /// <returns>The inverted mask.</returns>
    public static EndSessionReasons OnesComplement(EndSessionReasons style) => new(~style.Value);

    /// <summary>Creates a style from a signed flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static EndSessionReasons FromInt32(int value) => new(value);

    /// <summary>Creates a style from the bits of an unsigned flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static EndSessionReasons FromUInt32(uint value) => new(unchecked((int)value));

    /// <summary>Checks whether this mask contains all the requested flags.</summary>
    /// <param name="flags">The flags to check.</param>
    /// <returns>Whether the requested flags are all set.</returns>
    public bool HasFlag(EndSessionReasons flags) => (this & flags) == flags;

    /// <summary>Reads the signed native flags.</summary>
    /// <returns>The signed 32-bit value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ToInt32() => Value;

    /// <summary>Reads the native flag bits as an unsigned value.</summary>
    /// <returns>The unsigned 32-bit value with the same bits.</returns>
    public uint ToUInt32() => unchecked((uint)Value);

    /// <summary>Formats the flags as a hexadecimal mask.</summary>
    /// <returns>The formatted style mask.</returns>
    public override string ToString() => $"0x{ToUInt32():X8}";
}
