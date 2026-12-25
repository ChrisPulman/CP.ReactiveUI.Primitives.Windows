// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the event hooks of Windows and raises events for chosen windows.</summary>
/// <param name="hookHandle">The handle of the installed hook, or zero for a hook that Windows rejects.</param>
internal sealed class HookOperationsStub(IntPtr hookHandle) : WinEventHook.WinEventHookOperations
{
    /// <summary>The installed callback.</summary>
    private WinEventHook.WinEventDelegate _callback;

    /// <summary>Gets the first and the last event of the installed hook.</summary>
    internal (WinEvents First, WinEvents Last) Range { get; private set; }

    /// <summary>Gets the number of removed hooks.</summary>
    internal int Removals { get; private set; }

    /// <inheritdoc />
    internal override IntPtr SetWinEventHook(
        WinEvents eventMin,
        WinEvents eventMax,
        WinEventHook.WinEventDelegate callback,
        int processId,
        int threadId,
        WinEventHookFlags hookFlags)
    {
        Range = (eventMin, eventMax);
        _callback = callback;
        return hookHandle;
    }

    /// <inheritdoc />
    internal override bool UnhookWinEvent(IntPtr hookHandle)
    {
        Removals++;
        return true;
    }

    /// <summary>Raises one event the way Windows does.</summary>
    /// <param name="winEvent">The event.</param>
    /// <param name="windowHandle">The window that changed.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Raise(WinEvents winEvent, IntPtr windowHandle) =>
        _callback(hookHandle, winEvent, windowHandle, ObjectIdentifiers.Window, Zero, UIntFour, UIntEight);
}
