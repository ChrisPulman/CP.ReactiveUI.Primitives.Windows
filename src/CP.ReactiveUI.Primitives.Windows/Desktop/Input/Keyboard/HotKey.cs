// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>A key with its modifier keys, such as Ctrl+Alt+F5.</summary>
/// <param name="Modifiers">The modifier keys.</param>
/// <param name="Key">The key, which is not a modifier key itself.</param>
/// <remarks>
/// Store <see cref="ToString"/> in your settings and read it with <see cref="Parse"/> or <see cref="TryParse"/>, because this text does not
/// depend on the language of the user. Show <see cref="ToDisplayText"/> to the user.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("{ToString(),nq}")]
public readonly record struct HotKey(HotKeyModifiers Modifiers, VirtualKeyCode Key)
{
    /// <summary>The separator between the keys.</summary>
    private const char Separator = '+';

    /// <summary>The separator of enumeration names, which .NET would combine to another key.</summary>
    private const char NameSeparator = ',';

    /// <summary>The name of the Windows key. Its name in the keyboard layout tells the side of the keyboard.</summary>
    private const string WindowsKeyName = "Win";

    /// <summary>All modifier keys.</summary>
    private const HotKeyModifiers AllModifiers = HotKeyModifiers.Alt | HotKeyModifiers.Control | HotKeyModifiers.Shift | HotKeyModifiers.Windows;

    /// <summary>The largest virtual key code.</summary>
    private const int MaximumKey = 254;

    /// <summary>The fewest digits of a key without a name, because a single digit is the key of this digit.</summary>
    private const int MinimumDigits = 2;

    /// <summary>The modifier keys in the order in which Windows shows them.</summary>
    private static readonly (HotKeyModifiers Modifier, VirtualKeyCode Key)[] ModifierKeys =
    [
        (HotKeyModifiers.Control, VirtualKeyCode.Control),
        (HotKeyModifiers.Alt, VirtualKeyCode.Menu),
        (HotKeyModifiers.Shift, VirtualKeyCode.Shift),
        (HotKeyModifiers.Windows, VirtualKeyCode.LeftWin),
    ];

    /// <summary>
    /// Gets a value indicating whether <see cref="HotKeys"/> accepts this combination: known modifiers, and a key that is neither a
    /// modifier key nor Caps Lock, Num Lock or Scroll Lock.
    /// </summary>
    public bool IsValid => (int)Key is > 0 and <= MaximumKey && !Key.IsModifier() && (Modifiers & ~AllModifiers) == 0;

    /// <summary>Reads a hot key from text such as <c>Ctrl+Alt+F5</c>, without regard to case or order.</summary>
    /// <param name="text">The keys, separated by plus signs.</param>
    /// <returns>The hot key.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The text is no valid hot key.</exception>
    public static HotKey Parse(string text)
    {
        Throw.IfNull(text, nameof(text));
        return TryParse(text, out var hotKey) ? hotKey : throw new FormatException($"'{text}' is not a valid hot key.");
    }

    /// <summary>
    /// Reads a hot key from text such as <c>Ctrl+Alt+F5</c>, without regard to case or order. The modifiers are Ctrl, Alt, Shift and Win.
    /// The key is a letter, a digit, a name of <see cref="VirtualKeyCode"/>, or the number of a virtual key with at least two digits.
    /// </summary>
    /// <param name="text">The keys, separated by plus signs.</param>
    /// <param name="hotKey">The hot key, or the default value.</param>
    /// <returns><see langword="true"/> when the text is a valid hot key.</returns>
    public static bool TryParse(string? text, out HotKey hotKey)
    {
        hotKey = default;
        if (string.IsNullOrEmpty(text) || SpanText.Contains(text!, NameSeparator))
        {
            return false;
        }

        var modifiers = HotKeyModifiers.None;
        var key = VirtualKeyCode.None;
        foreach (var part in text!.Split(Separator))
        {
            var code = KeyHelper.VirtualKeyCodeFromString(part.Trim());
            var modifier = ToModifier(code);
            if (modifier != HotKeyModifiers.None)
            {
                modifiers |= modifier;
            }
            else if (key != VirtualKeyCode.None || code == VirtualKeyCode.None)
            {
                return false;
            }
            else
            {
                key = code;
            }
        }

        hotKey = new(modifiers, key);
        if (hotKey.IsValid)
        {
            return true;
        }

        hotKey = default;
        return false;
    }

    /// <summary>Gets the text that <see cref="Parse"/> reads, which does not depend on the language of the user.</summary>
    /// <returns>The text, such as <c>Ctrl+Alt+F5</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString() => Format(GetInvariantName);

    /// <summary>Gets the text to show to the user, with the key names of the current keyboard layout.</summary>
    /// <returns>The text, such as <c>Ctrl+Alt+F5</c>, or <c>Strg+Alt+F5</c> with a German layout.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ToDisplayText() => Format(GetDisplayName);

    /// <summary>Gets the modifier of a modifier key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The modifier, or none for another key.</returns>
    private static HotKeyModifiers ToModifier(VirtualKeyCode key) => key switch
    {
        VirtualKeyCode.Menu or VirtualKeyCode.LeftMenu or VirtualKeyCode.RightMenu => HotKeyModifiers.Alt,
        VirtualKeyCode.Control or VirtualKeyCode.LeftControl or VirtualKeyCode.RightControl => HotKeyModifiers.Control,
        VirtualKeyCode.Shift or VirtualKeyCode.LeftShift or VirtualKeyCode.RightShift => HotKeyModifiers.Shift,
        VirtualKeyCode.LeftWin or VirtualKeyCode.RightWin => HotKeyModifiers.Windows,
        _ => HotKeyModifiers.None,
    };

    /// <summary>Gets the name of a key that does not depend on the keyboard layout.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The short name of a modifier, the character of a letter or digit, the name of the virtual key, or its number.</returns>
    private static string GetInvariantName(VirtualKeyCode key) => key switch
    {
        VirtualKeyCode.Control => "Ctrl",
        VirtualKeyCode.Menu => "Alt",
        VirtualKeyCode.LeftWin => WindowsKeyName,
        (>= VirtualKeyCode.Key0 and <= VirtualKeyCode.Key9) or (>= VirtualKeyCode.KeyA and <= VirtualKeyCode.KeyZ) => ((char)key).ToString(),
        _ => key.ToString().PadLeft(MinimumDigits, '0'),
    };

    /// <summary>Gets the name of a key in the current keyboard layout.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name.</returns>
    private static string GetDisplayName(VirtualKeyCode key) => key == VirtualKeyCode.LeftWin ? WindowsKeyName : KeyHelper.VirtualCodeToLocaleDisplayText(key);

    /// <summary>Joins the names of the modifier keys and the key.</summary>
    /// <param name="getName">Gets the name of a key.</param>
    /// <returns>The text.</returns>
    private string Format(Func<VirtualKeyCode, string> getName)
    {
        StringBuilder text = new();
        foreach (var (modifier, key) in ModifierKeys)
        {
            if ((Modifiers & modifier) != 0)
            {
                _ = text.Append(getName(key)).Append(Separator);
            }
        }

        return text.Append(getName(Key)).ToString();
    }
}
