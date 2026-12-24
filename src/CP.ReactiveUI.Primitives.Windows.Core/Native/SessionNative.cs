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
    /// <summary>Lists the sessions of this computer.</summary>
    /// <param name="level">The information level. Windows accepts only one, so tests pass another value to make the call fail.</param>
    /// <param name="sessions">Receives the sessions.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Enumerate(uint level, out SessionListEntry[] sessions)
    {
        WTS_SESSION_INFO_1W* first;
        uint count;
        if (!PInvoke.WTSEnumerateSessionsEx(default, &level, 0, &first, &count))
        {
            sessions = [];
            return Marshal.GetLastWin32Error();
        }

        sessions = new SessionListEntry[count];
        for (var index = 0; index < sessions.Length; index++)
        {
            ref var native = ref first[index];
            sessions[index] = new(native.SessionId, (int)native.State, native.pSessionName.ToString(), native.pUserName.ToString(), native.pDomainName.ToString());
        }

        _ = PInvoke.WTSFreeMemoryEx(WTS_TYPE_CLASS.WTSTypeSessionInfoLevel1, first, count);
        return 0;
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
