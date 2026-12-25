// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.RemoteDesktop;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the Remote Desktop Services functions for the sessions of this computer.</summary>
internal static class SessionNative
{
    /// <summary>The information level of the session list. Windows has only this one.</summary>
    private const uint ListLevel = 1;

    /// <summary>Lists the sessions of this computer. After a failure, Windows gives no memory and no entries, so the list is empty.</summary>
    /// <param name="sessions">Receives the sessions.</param>
    /// <param name="error">Receives the Windows error, which has a meaning only after a failure. It is never zero, so that no failure looks like a success.</param>
    /// <returns>Whether the call succeeded.</returns>
    internal static unsafe bool Enumerate(out SessionListEntry[] sessions, out int error)
    {
        var level = ListLevel;
        WTS_SESSION_INFO_1W* first = null;
        uint count = 0;
        bool succeeded = PInvoke.WTSEnumerateSessionsEx(default, &level, 0, &first, &count);
        error = Math.Max(Marshal.GetLastWin32Error(), 1);
        sessions = new SessionListEntry[count];
        for (var index = 0; index < sessions.Length; index++)
        {
            ref var native = ref first[index];
            sessions[index] = new(native.SessionId, (int)native.State, native.pSessionName.ToString(), native.pUserName.ToString(), native.pDomainName.ToString());
        }

        _ = PInvoke.WTSFreeMemoryEx(WTS_TYPE_CLASS.WTSTypeSessionInfoLevel1, first, count);
        return succeeded;
    }

    /// <summary>Copies one value of a session.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="informationClass">The WTS_INFO_CLASS value.</param>
    /// <returns>The bytes, or null when Windows does not provide the value.</returns>
    internal static unsafe byte[]? Query(uint sessionId, int informationClass)
    {
        PWSTR buffer;
        uint size;
        if (!PInvoke.WTSQuerySessionInformation(default, sessionId, (WTS_INFO_CLASS)informationClass, &buffer, &size))
        {
            return null;
        }

        var value = new ReadOnlySpan<byte>(buffer.Value, checked((int)size)).ToArray();
        PInvoke.WTSFreeMemory(buffer.Value);
        return value;
    }

    /// <summary>Gets the session of a process.</summary>
    /// <param name="processId">The process.</param>
    /// <returns>The session.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot find the process or cannot read it.</exception>
    internal static uint GetProcessSession(uint processId) =>
        PInvoke.ProcessIdToSessionId(processId, out var sessionId) ? sessionId : throw new NativeWin32Exception(Marshal.GetLastWin32Error());

    /// <summary>Gets the session that is attached to the physical console.</summary>
    /// <returns>The session, or 0xFFFFFFFF while none is attached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint GetConsoleSession() => PInvoke.WTSGetActiveConsoleSessionId();
}
