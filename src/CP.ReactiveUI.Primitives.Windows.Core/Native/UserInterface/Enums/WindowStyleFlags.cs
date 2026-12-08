// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>
///     The following are the window styles. After the window has been created, these styles cannot be modified, except as
///     noted.
///     See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/ms632600(v=vs.85).aspx">Window Styles</a>
/// </summary>
/// <param name="Value">The underlying 32-bit window style mask.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct WindowStyleFlags(int Value)
{
    /// <summary>The window is an overlapped window. An overlapped window has a title bar and a border. Same as the WS_TILED style.</summary>
    public static readonly WindowStyleFlags None;

    /// <summary>The windows is a pop-up window. This style cannot be used with the WS_CHILD style.</summary>
    public static readonly WindowStyleFlags WS_POPUP = new(1 << 31);

    /// <summary>
    /// The window is a child window. A window with this style cannot have a menu bar. This style cannot be used with the WS_POPUP style. Alias WS_CHILDWINDOW: Same as
    /// the WS_CHILD style.
    /// </summary>
    public static readonly WindowStyleFlags WS_CHILD = new(1 << 30);

    /// <summary>The window is initially minimized. Same as the WS_ICONIC style.</summary>
    public static readonly WindowStyleFlags WS_MINIMIZE = new(1 << 29);

    /// <summary>The window is initially visible. This style can be turned on and off by using the ShowWindow or SetWindowPos function.</summary>
    public static readonly WindowStyleFlags WS_VISIBLE = new(1 << 28);

    /// <summary>The window is initially disabled. A disabled window cannot receive input from the user. To change this after a window has been created, use the EnableWindow function.</summary>
    public static readonly WindowStyleFlags WS_DISABLED = new(1 << 27);

    /// <summary>
    /// Clips child windows relative to each other; that is, when a particular child window receives a WM_PAINT message, the WS_CLIPSIBLINGS style clips all other
    /// overlapping child windows out of the region of the child window to be updated. If WS_CLIPSIBLINGS is not specified and child windows overlap, it is possible,
    /// when drawing within the client area of a child window, to draw within the client area of a neighboring child window.
    /// </summary>
    public static readonly WindowStyleFlags WS_CLIPSIBLINGS = new(1 << 26);

    /// <summary>Excludes the area occupied by child windows when drawing occurs within the parent window. This style is used when creating the parent window.</summary>
    public static readonly WindowStyleFlags WS_CLIPCHILDREN = new(1 << 25);

    /// <summary>The window is initially maximized.</summary>
    public static readonly WindowStyleFlags WS_MAXIMIZE = new(1 << 24);

    /// <summary>The window has a thin-line border.</summary>
    public static readonly WindowStyleFlags WS_BORDER = new(1 << 23);

    /// <summary>The window has a border of a style typically used with dialog boxes. A window with this style cannot have a title bar.</summary>
    public static readonly WindowStyleFlags WS_DLGFRAME = new(1 << 22);

    /// <summary>The window has a vertical scroll bar.</summary>
    public static readonly WindowStyleFlags WS_VSCROLL = new(1 << 21);

    /// <summary>The window has a horizontal scroll bar.</summary>
    public static readonly WindowStyleFlags WS_HSCROLL = new(1 << 20);

    /// <summary>The window has a window menu on its title bar. The WS_CAPTION style must also be specified.</summary>
    public static readonly WindowStyleFlags WS_SYSMENU = new(1 << 19);

    /// <summary>The window has a sizing border. Same as the WS_SIZEBOX style.</summary>
    public static readonly WindowStyleFlags WS_THICKFRAME = new(1 << 18);

    /// <summary>
    /// The window has a minimize button Cannot be combined with the WS_EX_CONTEXTHELP style. The WS_SYSMENU style must also be specified. Value is the same as
    /// WS_GROUP, due to a different context.
    /// </summary>
    public static readonly WindowStyleFlags WS_MINIMIZEBOX = new(1 << 17);

    /// <summary>
    /// The window has a maximize button. Cannot be combined with the WS_EX_CONTEXTHELP style. The WS_SYSMENU style must also be specified. Value is the same as
    /// WS_TABSTOP, due to a different context.
    /// </summary>
    public static readonly WindowStyleFlags WS_MAXIMIZEBOX = new(1 << 16);

    /// <summary>The WS_UNK8000 value.</summary>
    public static readonly WindowStyleFlags WS_UNK8000 = new(1 << 15);

    /// <summary>The WS_UNK4000 value.</summary>
    public static readonly WindowStyleFlags WS_UNK4000 = new(1 << 14);

    /// <summary>The WS_UNK2000 value.</summary>
    public static readonly WindowStyleFlags WS_UNK2000 = new(1 << 13);

    /// <summary>The WS_UNK1000 value.</summary>
    public static readonly WindowStyleFlags WS_UNK1000 = new(1 << 12);

    /// <summary>The WS_UNK800 value.</summary>
    public static readonly WindowStyleFlags WS_UNK800 = new(1 << 11);

    /// <summary>The WS_UNK400 value.</summary>
    public static readonly WindowStyleFlags WS_UNK400 = new(1 << 10);

    /// <summary>The WS_UNK200 value.</summary>
    public static readonly WindowStyleFlags WS_UNK200 = new(1 << 9);

    /// <summary>The WS_UNK100 value.</summary>
    public static readonly WindowStyleFlags WS_UNK100 = new(1 << 8);

    /// <summary>The WS_UNK80 value.</summary>
    public static readonly WindowStyleFlags WS_UNK80 = new(1 << 7);

    /// <summary>The WS_UNK40 value.</summary>
    public static readonly WindowStyleFlags WS_UNK40 = new(1 << 6);

    /// <summary>The WS_UNK20 value.</summary>
    public static readonly WindowStyleFlags WS_UNK20 = new(1 << 5);

    /// <summary>The WS_UNK10 value.</summary>
    public static readonly WindowStyleFlags WS_UNK10 = new(1 << 4);

    /// <summary>The WS_UNK8 value.</summary>
    public static readonly WindowStyleFlags WS_UNK8 = new(1 << 3);

    /// <summary>The WS_UNK4 value.</summary>
    public static readonly WindowStyleFlags WS_UNK4 = new(1 << 2);

    /// <summary>The WS_UNK2 value.</summary>
    public static readonly WindowStyleFlags WS_UNK2 = new(1 << 1);

    /// <summary>The WS_UNK1 value.</summary>
    public static readonly WindowStyleFlags WS_UNK1 = new(1);

    /// <summary>The window has a title bar (includes the WS_BORDER style).</summary>
    public static readonly WindowStyleFlags WS_CAPTION = WS_BORDER | WS_DLGFRAME;

    /// <summary>The window is an overlapped window. An overlapped window has a title bar and a border. Same as the WS_OVERLAPPED style.</summary>
    /// <summary>The window has a sizing border. Same as the WS_THICKFRAME style.</summary>
    /// <summary>The window is an overlapped window. Same as the WS_OVERLAPPEDWINDOW style.</summary>
    /// <summary>The window is an overlapped window. Same as the WS_TILEDWINDOW style.</summary>
    public static readonly WindowStyleFlags WS_OVERLAPPEDWINDOW = WS_CAPTION | WS_SYSMENU | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX;

    /// <summary>The window is a pop-up window. The WS_CAPTION and WS_POPUPWINDOW styles must be combined to make the window menu visible.</summary>
    public static readonly WindowStyleFlags WS_POPUPWINDOW = WS_POPUP | WS_BORDER | WS_SYSMENU;

    /// <summary>Combines two window style masks.</summary>
    /// <param name="left">The first style mask.</param>
    /// <param name="right">The second style mask.</param>
    /// <returns>The union of the style masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowStyleFlags operator |(WindowStyleFlags left, WindowStyleFlags right) => BitwiseOr(left, right);

    /// <summary>Finds the bits present in both window style masks.</summary>
    /// <param name="left">The first style mask.</param>
    /// <param name="right">The second style mask.</param>
    /// <returns>The intersection of the style masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowStyleFlags operator &(WindowStyleFlags left, WindowStyleFlags right) => BitwiseAnd(left, right);

    /// <summary>Finds the bits present in exactly one of the window style masks.</summary>
    /// <param name="left">The first style mask.</param>
    /// <param name="right">The second style mask.</param>
    /// <returns>The exclusive union of the style masks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowStyleFlags operator ^(WindowStyleFlags left, WindowStyleFlags right) => Xor(left, right);

    /// <summary>Inverts every bit in a window style mask.</summary>
    /// <param name="style">The style mask to invert.</param>
    /// <returns>The inverted mask.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowStyleFlags operator ~(WindowStyleFlags style) => OnesComplement(style);

    /// <summary>Reads the signed Windows style mask.</summary>
    /// <param name="style">The style to convert.</param>
    /// <returns>The signed 32-bit value.</returns>
    public static explicit operator int(WindowStyleFlags style) => style.ToInt32();

    /// <summary>Reads the Windows style bits as an unsigned value.</summary>
    /// <param name="style">The style to convert.</param>
    /// <returns>The unsigned 32-bit value with the same bits.</returns>
    public static explicit operator uint(WindowStyleFlags style) => style.ToUInt32();

    /// <summary>Creates a style from a signed window style mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding style.</returns>
    public static explicit operator WindowStyleFlags(int value) => FromInt32(value);

    /// <summary>Creates a style from the bits of an unsigned window style mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding style.</returns>
    public static explicit operator WindowStyleFlags(uint value) => FromUInt32(value);

    /// <summary>Combines two window style masks.</summary>
    /// <param name="left">The first style mask.</param>
    /// <param name="right">The second style mask.</param>
    /// <returns>The union of the style masks.</returns>
    public static WindowStyleFlags BitwiseOr(WindowStyleFlags left, WindowStyleFlags right) => new(left.Value | right.Value);

    /// <summary>Finds the bits present in both window style masks.</summary>
    /// <param name="left">The first style mask.</param>
    /// <param name="right">The second style mask.</param>
    /// <returns>The intersection of the style masks.</returns>
    public static WindowStyleFlags BitwiseAnd(WindowStyleFlags left, WindowStyleFlags right) => new(left.Value & right.Value);

    /// <summary>Finds the bits present in exactly one window style mask.</summary>
    /// <param name="left">The first style mask.</param>
    /// <param name="right">The second style mask.</param>
    /// <returns>The exclusive union of the style masks.</returns>
    public static WindowStyleFlags Xor(WindowStyleFlags left, WindowStyleFlags right) => new(left.Value ^ right.Value);

    /// <summary>Inverts every bit in a window style mask.</summary>
    /// <param name="style">The style mask to invert.</param>
    /// <returns>The inverted mask.</returns>
    public static WindowStyleFlags OnesComplement(WindowStyleFlags style) => new(~style.Value);

    /// <summary>Creates a style from a signed window style mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding style.</returns>
    public static WindowStyleFlags FromInt32(int value) => new(value);

    /// <summary>Creates a style from the bits of an unsigned window style mask.</summary>
    /// <param name="value">The raw style mask.</param>
    /// <returns>The corresponding style.</returns>
    public static WindowStyleFlags FromUInt32(uint value) => new(unchecked((int)value));

    /// <summary>Checks whether this style mask contains all the requested flags.</summary>
    /// <param name="flags">The flags to check.</param>
    /// <returns>Whether the requested flags are all set.</returns>
    public bool HasFlag(WindowStyleFlags flags) => (this & flags) == flags;

    /// <summary>Reads the signed Windows style mask.</summary>
    /// <returns>The signed 32-bit value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ToInt32() => Value;

    /// <summary>Reads the Windows style bits as an unsigned value.</summary>
    /// <returns>The unsigned 32-bit value with the same bits.</returns>
    public uint ToUInt32() => unchecked((uint)Value);

    /// <summary>Formats the window style as a hexadecimal mask.</summary>
    /// <returns>The formatted style mask.</returns>
    public override string ToString() => $"0x{ToUInt32():X8}";
}
