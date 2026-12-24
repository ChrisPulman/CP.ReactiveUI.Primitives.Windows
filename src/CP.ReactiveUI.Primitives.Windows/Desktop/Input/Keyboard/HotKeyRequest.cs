// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>Identifies a shared hot key registration.</summary>
/// <param name="HotKey">The hot key.</param>
/// <param name="AllowRepeat">Whether a held key is reported repeatedly.</param>
internal readonly record struct HotKeyRequest(HotKey HotKey, bool AllowRepeat)
{
    /// <summary>The flag MOD_NOREPEAT.</summary>
    private const uint NoRepeat = 0x4000U;

    /// <summary>The bits of the identifier that hold the key.</summary>
    private const int KeyBits = 8;

    /// <summary>The bit of the identifier for repeated presses. The four bits below it hold the modifiers.</summary>
    private const int RepeatBit = 1 << 12;

    /// <summary>Gets the native modifiers.</summary>
    internal uint NativeModifiers => (uint)HotKey.Modifiers | (AllowRepeat ? 0U : NoRepeat);

    /// <summary>
    /// Gets the identifier of the registration, which no other request has. The largest value is 0x1FFE. Windows accepts the identifiers
    /// of an application up to 0xBFFF.
    /// </summary>
    internal int Identifier => (int)HotKey.Key | ((int)HotKey.Modifiers << KeyBits) | (AllowRepeat ? RepeatBit : 0);
}
