// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the native global hot keys.</summary>
internal static class HotKeyNative
{
    /// <summary>Registers a hot key. The calling thread has to own the window.</summary>
    /// <param name="window">The window that receives WM_HOTKEY, or zero for the message queue of the calling thread.</param>
    /// <param name="identifier">The identifier of the hot key.</param>
    /// <param name="modifiers">The modifier keys, including MOD_NOREPEAT.</param>
    /// <param name="key">The virtual key code.</param>
    /// <returns><see langword="true"/> when Windows accepted the hot key; otherwise, the last error has the reason.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Register(nint window, int identifier, uint modifiers, uint key) =>
        PInvoke.RegisterHotKey(new(window), identifier, (HOT_KEY_MODIFIERS)modifiers, key);

    /// <summary>Releases a hot key that the calling thread registered.</summary>
    /// <param name="window">The window of the hot key.</param>
    /// <param name="identifier">The identifier of the hot key.</param>
    /// <returns><see langword="true"/> when the hot key was released.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Unregister(nint window, int identifier) => PInvoke.UnregisterHotKey(new(window), identifier);

    /// <summary>Posts a message without parameters other than an identifier.</summary>
    /// <param name="window">The window that receives the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="identifier">The word parameter.</param>
    /// <returns><see langword="true"/> when the message was posted.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Post(nint window, uint message, int identifier) =>
        PInvoke.PostMessage(new(window), message, new((nuint)checked((uint)identifier)), default);
}
