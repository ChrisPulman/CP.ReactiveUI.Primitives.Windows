// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power.Enums;
#endif

/// <summary>Flags that request or report Windows thread execution state.</summary>
/// <param name="Value">The native 32-bit flag mask.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct ThreadExecutionStateFlags(int Value)
{
    /// <summary>No thread execution state flags.</summary>
    public static readonly ThreadExecutionStateFlags None;

    /// <summary>
    /// Enables away mode. This value must be specified with <see cref="ES_CONTINUOUS" />.
    /// Away mode should be used only by media-recording and media-distribution applications that must perform
    /// critical background processing on desktop computers while the computer appears to be sleeping.
    /// </summary>
    public static readonly ThreadExecutionStateFlags ES_AWAYMODE_REQUIRED = new(1 << 6);

    /// <summary>
    /// Informs the system that the state being set should remain in effect until the next call
    /// that includes <see cref="ES_CONTINUOUS" /> and one of the other state flags is cleared.
    /// </summary>
    public static readonly ThreadExecutionStateFlags ES_CONTINUOUS = new(1 << 31);

    /// <summary>Forces the display to be on by resetting the display idle timer.</summary>
    public static readonly ThreadExecutionStateFlags ES_DISPLAY_REQUIRED = new(1 << 1);

    /// <summary>Forces the system to be in the working state by resetting the system idle timer.</summary>
    public static readonly ThreadExecutionStateFlags ES_SYSTEM_REQUIRED = new(1);

    /// <summary>Combines two flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The union of the masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreadExecutionStateFlags operator |(ThreadExecutionStateFlags left, ThreadExecutionStateFlags right) => BitwiseOr(left, right);

    /// <summary>Finds the bits present in both flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The intersection of the masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreadExecutionStateFlags operator &(ThreadExecutionStateFlags left, ThreadExecutionStateFlags right) => BitwiseAnd(left, right);

    /// <summary>Finds the bits present in exactly one of the flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The exclusive union of the masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreadExecutionStateFlags operator ^(ThreadExecutionStateFlags left, ThreadExecutionStateFlags right) => Xor(left, right);

    /// <summary>Inverts every bit in a flag mask.</summary>
    /// <param name="style">The mask to invert.</param>
    /// <returns>The inverted mask.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreadExecutionStateFlags operator ~(ThreadExecutionStateFlags style) => OnesComplement(style);

    /// <summary>Reads the signed native flags.</summary>
    /// <param name="style">The flags to convert.</param>
    /// <returns>The signed 32-bit value.</returns>
    public static explicit operator int(ThreadExecutionStateFlags style) => style.ToInt32();

    /// <summary>Reads the native flag bits as an unsigned value.</summary>
    /// <param name="style">The flags to convert.</param>
    /// <returns>The unsigned 32-bit value with the same bits.</returns>
    public static explicit operator uint(ThreadExecutionStateFlags style) => style.ToUInt32();

    /// <summary>Creates a style from a signed flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static explicit operator ThreadExecutionStateFlags(int value) => FromInt32(value);

    /// <summary>Creates a style from the bits of an unsigned flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static explicit operator ThreadExecutionStateFlags(uint value) => FromUInt32(value);

    /// <summary>Combines two flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The union of the masks.</returns>
    public static ThreadExecutionStateFlags BitwiseOr(ThreadExecutionStateFlags left, ThreadExecutionStateFlags right) => new(left.Value | right.Value);

    /// <summary>Finds the bits present in both flag masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The intersection of the masks.</returns>
    public static ThreadExecutionStateFlags BitwiseAnd(ThreadExecutionStateFlags left, ThreadExecutionStateFlags right) => new(left.Value & right.Value);

    /// <summary>Finds the bits present in exactly one flag mask.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>The exclusive union of the masks.</returns>
    public static ThreadExecutionStateFlags Xor(ThreadExecutionStateFlags left, ThreadExecutionStateFlags right) => new(left.Value ^ right.Value);

    /// <summary>Inverts every bit in a flag mask.</summary>
    /// <param name="style">The mask to invert.</param>
    /// <returns>The inverted mask.</returns>
    public static ThreadExecutionStateFlags OnesComplement(ThreadExecutionStateFlags style) => new(~style.Value);

    /// <summary>Creates a style from a signed flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static ThreadExecutionStateFlags FromInt32(int value) => new(value);

    /// <summary>Creates a style from the bits of an unsigned flag mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding flags.</returns>
    public static ThreadExecutionStateFlags FromUInt32(uint value) => new(unchecked((int)value));

    /// <summary>Checks whether this mask contains all the requested flags.</summary>
    /// <param name="flags">The flags to check.</param>
    /// <returns>Whether the requested flags are all set.</returns>
    public bool HasFlag(ThreadExecutionStateFlags flags) => (this & flags) == flags;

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
