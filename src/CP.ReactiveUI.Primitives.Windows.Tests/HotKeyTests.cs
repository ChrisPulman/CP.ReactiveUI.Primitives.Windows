// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the text and the validation of hot keys.</summary>
[NotInParallel]
public sealed class HotKeyTests
{
    /// <summary>The largest virtual key code.</summary>
    private const int MaximumKey = 254;

    /// <summary>Checks that the text of every valid key is read as the same key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_OfEveryValidKey_IsReadAsTheSameKeyAsync()
    {
        List<HotKey> changed = [];
        var count = 0;
        for (var code = Zero; code <= byte.MaxValue; code++)
        {
            HotKey hotKey = new(HotKeyModifiers.Control | HotKeyModifiers.Shift, (VirtualKeyCode)code);
            if (!hotKey.IsValid)
            {
                continue;
            }

            count++;
            if (HotKey.Parse(hotKey.ToString()) != hotKey)
            {
                changed.Add(hotKey);
            }
        }

        await Assert.That(changed).IsEmpty();
        await Assert.That(count).IsGreaterThan(MaximumKey / Two);
    }

    /// <summary>Checks the order of the modifiers and the names of the keys.</summary>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="key">The key.</param>
    /// <param name="expected">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((int)HotKeyModifiers.None, VirtualKeyCode.F5, "F5")]
    [Arguments((int)(HotKeyModifiers.Alt | HotKeyModifiers.Control), VirtualKeyCode.F5, "Ctrl+Alt+F5")]
    [Arguments((int)(HotKeyModifiers.Windows | HotKeyModifiers.Shift | HotKeyModifiers.Alt | HotKeyModifiers.Control), VirtualKeyCode.KeyA, "Ctrl+Alt+Shift+Win+A")]
    [Arguments((int)HotKeyModifiers.Windows, VirtualKeyCode.Key7, "Win+7")]
    [Arguments((int)HotKeyModifiers.None, VirtualKeyCode.KeyZ, "Z")]
    [Arguments((int)HotKeyModifiers.None, VirtualKeyCode.Key0, "0")]
    [Arguments((int)HotKeyModifiers.None, (VirtualKeyCode)Seven, "07")]
    public async Task ToString_UsesTheOrderOfWindowsAsync(int modifiers, VirtualKeyCode key, string expected) =>
        await Assert.That(new HotKey((HotKeyModifiers)modifiers, key).ToString()).IsEqualTo(expected);

    /// <summary>Checks the accepted texts.</summary>
    /// <param name="text">The text.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="key">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("ctrl + alt+f5", (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt), VirtualKeyCode.F5)]
    [Arguments("Shift+Win+A", (int)(HotKeyModifiers.Shift | HotKeyModifiers.Windows), VirtualKeyCode.KeyA)]
    [Arguments("7", (int)HotKeyModifiers.None, VirtualKeyCode.Key7)]
    [Arguments("MediaPlayPause", (int)HotKeyModifiers.None, VirtualKeyCode.MediaPlayPause)]
    [Arguments("Ctrl+OemPlus", (int)HotKeyModifiers.Control, VirtualKeyCode.OemPlus)]
    [Arguments("F1+Menu", (int)HotKeyModifiers.Alt, VirtualKeyCode.F1)]
    [Arguments("Control+Control+F1", (int)HotKeyModifiers.Control, VirtualKeyCode.F1)]
    [Arguments("LeftMenu+LeftControl+LeftShift+LeftWin+F1", (int)(HotKeyModifiers.Alt | HotKeyModifiers.Control | HotKeyModifiers.Shift | HotKeyModifiers.Windows), VirtualKeyCode.F1)]
    [Arguments("RightMenu+RightControl+RightShift+RightWin+F1", (int)(HotKeyModifiers.Alt | HotKeyModifiers.Control | HotKeyModifiers.Shift | HotKeyModifiers.Windows), VirtualKeyCode.F1)]
    public async Task TryParse_AcceptsNamesInAnyOrderAsync(string text, int modifiers, VirtualKeyCode key)
    {
        var isValid = HotKey.TryParse(text, out var hotKey);

        await Assert.That(isValid).IsTrue();
        await Assert.That(hotKey).IsEqualTo(new((HotKeyModifiers)modifiers, key));
    }

    /// <summary>Checks the rejected texts.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("Ctrl")]
    [Arguments("A+B")]
    [Arguments("Ctrl+Foo")]
    [Arguments("Ctrl++")]
    [Arguments("Ctrl+-5")]
    [Arguments("Ctrl+300")]
    [Arguments("Ctrl+NumLock")]
    [Arguments("Ctrl+F1,F2")]
    public async Task TryParse_RejectsOtherTextAsync(string? text)
    {
        var isValid = HotKey.TryParse(text, out var hotKey);

        await Assert.That(isValid).IsFalse();
        await Assert.That(hotKey).IsEqualTo(default(HotKey));
    }

    /// <summary>Checks that reading text without a hot key throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_TextWithoutHotKey_ThrowsAsync()
    {
        await Assert.That(static () => HotKey.Parse(null!)).Throws<ArgumentNullException>().WithParameterName("text");
        await Assert.That(static () => HotKey.Parse("Ctrl+")).Throws<FormatException>();
    }

    /// <summary>Checks which combinations are valid.</summary>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="key">The key.</param>
    /// <param name="expected">Whether the combination is valid.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, false)]
    [Arguments(0, 1, true)]
    [Arguments(0, 254, true)]
    [Arguments(0, 255, false)]
    [Arguments(2, 0x11, false)]
    [Arguments(2, 0x14, false)]
    [Arguments(15, 0x70, true)]
    [Arguments(16, 0x70, false)]
    public async Task IsValid_ChecksKeyAndModifiersAsync(int modifiers, int key, bool expected) =>
        await Assert.That(new HotKey((HotKeyModifiers)modifiers, (VirtualKeyCode)key).IsValid).IsEqualTo(expected);

    /// <summary>Checks that the text for the user has the key names of the keyboard layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToDisplayText_UsesTheKeyNamesOfTheLayoutAsync()
    {
        string text;
        var previous = KeyHelper.SetDisplayApiForTesting(new GermanDisplayApi());
        try
        {
            text = new HotKey(HotKeyModifiers.Control | HotKeyModifiers.Shift | HotKeyModifiers.Windows, VirtualKeyCode.F5).ToDisplayText();
        }
        finally
        {
            _ = KeyHelper.SetDisplayApiForTesting(previous);
        }

        await Assert.That(text).IsEqualTo("Strg+Umschalt+Win+Taste 116");
    }

    /// <summary>Names the keys of a German keyboard.</summary>
    private sealed class GermanDisplayApi : INativeKeyboardDisplayApi
    {
        /// <summary>The position of the scan code in the parameter of a key name.</summary>
        private const int ScanCodeShift = 16;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr GetKeyboardLayout(uint threadId) => IntPtr.Zero;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint MapVirtualKeyEx(uint code, uint mapType, IntPtr keyboardLayout) => code;

        /// <inheritdoc />
        public int GetKeyNameText(uint longParameter, Span<char> text)
        {
            var key = (longParameter >> ScanCodeShift) & byte.MaxValue;
            var name = (VirtualKeyCode)key switch
            {
                VirtualKeyCode.Control => "Strg",
                VirtualKeyCode.Shift => "Umschalt",
                _ => $"Taste {key}",
            };
            name.AsSpan().CopyTo(text);
            return name.Length;
        }
    }
}
