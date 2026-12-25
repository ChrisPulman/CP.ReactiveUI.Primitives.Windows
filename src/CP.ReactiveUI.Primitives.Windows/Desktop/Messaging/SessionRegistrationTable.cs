// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>
/// Shares one session registration for each window. Windows ignores the scope of a second registration of the same window, so a listener
/// for all sessions replaces a narrower registration. The wider registration then stays until the last listener of the window ends, so the window
/// also gets the notifications of other sessions when only narrower listeners are left. Each listener selects its own sessions.
/// </summary>
/// <param name="register">The native registration.</param>
/// <param name="unregister">The native release.</param>
internal sealed class SessionRegistrationTable(SessionRegistrationOperation register, SessionUnregistrationOperation unregister)
{
    /// <summary>Synchronizes the table with the native registrations.</summary>
    private readonly Lock _gate = new();

    /// <summary>The number of listeners and the active scope of every registered window.</summary>
    private readonly Dictionary<nint, (int Count, int Scope)> _windows = [];

    /// <summary>Adds a listener.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="flags">The requested scope: 0 for the session of the window, and 1 for all sessions.</param>
    /// <returns>Whether the window is registered. The Windows error is available after a failure.</returns>
    /// <exception cref="InvalidOperationException">Windows refused the wider scope. The earlier listeners keep theirs.</exception>
    internal bool Register(nint windowHandle, int flags)
    {
        lock (_gate)
        {
            if (!_windows.TryGetValue(windowHandle, out var current))
            {
                var isRegistered = register(windowHandle, flags);
                if (isRegistered)
                {
                    _windows[windowHandle] = (1, flags);
                }

                return isRegistered;
            }

            if (current.Scope < flags)
            {
                Widen(windowHandle, current.Scope, flags);
            }

            _windows[windowHandle] = (current.Count + 1, Math.Max(current.Scope, flags));
            return true;
        }
    }

    /// <summary>Removes a listener, and releases the registration with the last one.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <returns>Whether the call succeeded.</returns>
    internal bool Unregister(nint windowHandle)
    {
        lock (_gate)
        {
            if (!_windows.TryGetValue(windowHandle, out var current))
            {
                return false;
            }

            if (current.Count > 1)
            {
                _windows[windowHandle] = (current.Count - 1, current.Scope);
                return true;
            }

            _ = _windows.Remove(windowHandle);
            return unregister(windowHandle);
        }
    }

    /// <summary>
    /// Replaces the registration of a window with a wider one, or restores the old one. The window gets no notification between the two
    /// native calls, which last only a moment.
    /// </summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="current">The active scope.</param>
    /// <param name="requested">The requested scope.</param>
    /// <exception cref="InvalidOperationException">Windows refused the wider scope.</exception>
    private void Widen(nint windowHandle, int current, int requested)
    {
        _ = unregister(windowHandle);
        if (register(windowHandle, requested))
        {
            return;
        }

        NativeWin32Exception failure = new(Marshal.GetLastWin32Error());
        if (!register(windowHandle, current))
        {
            _ = _windows.Remove(windowHandle);
        }

        throw new InvalidOperationException("Failed to register for the notifications of all sessions", failure);
    }
}
