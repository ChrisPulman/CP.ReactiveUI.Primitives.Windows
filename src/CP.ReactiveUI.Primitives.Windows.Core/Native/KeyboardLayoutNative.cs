// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the native keyboard layouts.</summary>
internal static class KeyboardLayoutNative
{
    /// <summary>Gets the thread of the window that the user works with.</summary>
    /// <returns>The thread identifier, or zero when there is no such window.</returns>
    internal static uint GetForegroundThread() => unchecked((uint)User32Api.GetWindowThreadProcessId(User32Api.GetForegroundWindow(), IntPtr.Zero));

    /// <summary>Gets the keyboard layout of a thread.</summary>
    /// <param name="threadId">The thread identifier, or zero for the calling thread.</param>
    /// <returns>The input locale identifier, or zero when Windows does not report one.</returns>
    internal static long GetLayout(uint threadId) => (nint)PInvoke.GetKeyboardLayout(threadId);

    /// <summary>Gets the installed keyboard layouts.</summary>
    /// <returns>The input locale identifiers.</returns>
    internal static long[] GetInstalledLayouts()
    {
        var layouts = new HKL[PInvoke.GetKeyboardLayoutList(default)];
        var count = PInvoke.GetKeyboardLayoutList(layouts);
        return Array.ConvertAll(layouts.AsSpan(0, count).ToArray(), static layout => (long)(nint)layout);
    }
}
