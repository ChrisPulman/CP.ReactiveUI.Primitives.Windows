// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Net;
using CP.ReactiveUI.Primitives.Windows.Native;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Converts the values of the session functions.</summary>
internal static class WindowsSessionReader
{
    /// <summary>The WTS_INFO_CLASS value for the name of the client.</summary>
    internal const int ClientName = 10;

    /// <summary>The WTS_INFO_CLASS value for a WTS_CLIENT_ADDRESS structure.</summary>
    internal const int ClientAddress = 14;

    /// <summary>The WTS_INFO_CLASS value for a WTS_CLIENT_DISPLAY structure.</summary>
    internal const int ClientDisplay = 15;

    /// <summary>The WTS_INFO_CLASS value for the protocol: 0 is the console, and 2 is Remote Desktop.</summary>
    internal const int ClientProtocolType = 16;

    /// <summary>The WTS_INFO_CLASS value for a WTSINFOEXW structure.</summary>
    internal const int SessionInfoEx = 25;

    /// <summary>The WTS_INFO_CLASS value that tells whether the session of this process is remote.</summary>
    internal const int IsRemoteSession = 29;

    /// <summary>The WTS_CURRENT_SESSION value.</summary>
    internal const int CurrentSession = -1;

    /// <summary>The session identifier that means that no session is attached to the physical screen.</summary>
    private const uint NoSession = 0xFFFFFFFF;

    /// <summary>The offset of SessionFlags in WTSINFOEXW.</summary>
    private const int FlagsOffset = 16;

    /// <summary>The offset of LogonTime in WTSINFOEXW.</summary>
    private const int LogonOffset = 168;

    /// <summary>The offset of ConnectTime in WTSINFOEXW.</summary>
    private const int ConnectOffset = 176;

    /// <summary>The offset of DisconnectTime in WTSINFOEXW.</summary>
    private const int DisconnectOffset = 184;

    /// <summary>The offset of LastInputTime in WTSINFOEXW.</summary>
    private const int LastInputOffset = 192;

    /// <summary>The size of WTSINFOEXW.</summary>
    private const int InfoExSize = 232;

    /// <summary>The offset of VerticalResolution in WTS_CLIENT_DISPLAY.</summary>
    private const int HeightOffset = 4;

    /// <summary>The size of WTS_CLIENT_DISPLAY.</summary>
    private const int DisplaySize = 12;

    /// <summary>The size of WTS_CLIENT_ADDRESS.</summary>
    private const int AddressSize = 24;

    /// <summary>The address family AF_INET.</summary>
    private const int FamilyInternet = 2;

    /// <summary>The offset of an IPv4 address in WTS_CLIENT_ADDRESS.</summary>
    private const int InternetOffset = 6;

    /// <summary>The size of an IPv4 address.</summary>
    private const int InternetSize = 4;

    /// <summary>The address family AF_INET6.</summary>
    private const int FamilyInternet6 = 23;

    /// <summary>The offset of an IPv6 address in WTS_CLIENT_ADDRESS.</summary>
    private const int Internet6Offset = 4;

    /// <summary>The size of an IPv6 address.</summary>
    private const int Internet6Size = 16;

    /// <summary>Tells whether the session of this process is remote.</summary>
    /// <param name="api">The session functions.</param>
    /// <returns><see langword="true"/> in a remote session. The system metric decides when Windows does not provide the value.</returns>
    internal static bool IsRemote(ISessionApi api) => api.Query(CurrentSession, IsRemoteSession) is { Length: > 0 } value ? value[0] != 0 : api.HasRemoteMetric;

    /// <summary>Gets the session at the physical screen.</summary>
    /// <param name="api">The session functions.</param>
    /// <returns>The session, or null while none is attached.</returns>
    internal static int? GetConsoleSession(ISessionApi api) => api.ConsoleSessionId is not NoSession and var sessionId ? unchecked((int)sessionId) : null;

    /// <summary>Reads all sessions.</summary>
    /// <param name="api">The session functions.</param>
    /// <returns>The sessions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static WindowsSession[] ReadAll(ISessionApi api) => Array.ConvertAll(Enumerate(api), entry => Create(api, entry));

    /// <summary>Reads one session.</summary>
    /// <param name="api">The session functions.</param>
    /// <param name="sessionId">The session.</param>
    /// <returns>The session, or null when Windows does not list it.</returns>
    internal static WindowsSession? Read(ISessionApi api, int sessionId)
    {
        foreach (var entry in Enumerate(api))
        {
            if (unchecked((int)entry.SessionId) == sessionId)
            {
                return Create(api, entry);
            }
        }

        return null;
    }

    /// <summary>Converts the lock flags.</summary>
    /// <param name="flags">The WTS_SESSIONSTATE value: 0 is locked, 1 is unlocked, and other values are unknown.</param>
    /// <param name="isReversed">Whether the two values have the opposite meaning.</param>
    /// <returns>Whether the session is locked, or null.</returns>
    internal static bool? ToLocked(int flags, bool isReversed) => flags switch
    {
        0 => !isReversed,
        1 => isReversed,
        _ => null,
    };

    /// <summary>Converts the address of a client.</summary>
    /// <param name="value">The bytes of a WTS_CLIENT_ADDRESS structure, or null.</param>
    /// <returns>The address, or null when there is none or its family is not supported.</returns>
    internal static IPAddress? ToAddress(byte[]? value) => value is not { Length: >= AddressSize }
        ? null
        : BitConverter.ToInt32(value, 0) switch
        {
            FamilyInternet => new(Copy(value, InternetOffset, InternetSize)),
            FamilyInternet6 => new(Copy(value, Internet6Offset, Internet6Size)),
            _ => null,
        };

    /// <summary>Lists the sessions.</summary>
    /// <param name="api">The session functions.</param>
    /// <returns>The entries.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot list the sessions.</exception>
    private static SessionListEntry[] Enumerate(ISessionApi api)
    {
        var error = api.Enumerate(out var entries);
        return error == 0 ? entries : throw new NativeWin32Exception(error);
    }

    /// <summary>Reads the details of a session.</summary>
    /// <param name="api">The session functions.</param>
    /// <param name="entry">The entry of the session list.</param>
    /// <returns>The session.</returns>
    private static WindowsSession Create(ISessionApi api, in SessionListEntry entry)
    {
        var id = unchecked((int)entry.SessionId);
        var details = OfSize(api.Query(id, SessionInfoEx), InfoExSize);
        var (width, height) = ToSize(api.Query(id, ClientDisplay));
        return new()
        {
            SessionId = id,
            State = (WindowsSessionState)entry.State,
            Name = NullIfEmpty(entry.Name),
            UserName = NullIfEmpty(entry.UserName),
            DomainName = NullIfEmpty(entry.DomainName),
            IsRemote = api.Query(id, ClientProtocolType) is { Length: >= sizeof(ushort) } protocol ? BitConverter.ToUInt16(protocol, 0) != 0 : null,
            IsLocked = details is null ? null : ToLocked(BitConverter.ToInt32(details, FlagsOffset), api.HasReversedLockFlags),
            LogonTime = ToTime(details, LogonOffset),
            ConnectTime = ToTime(details, ConnectOffset),
            DisconnectTime = ToTime(details, DisconnectOffset),
            LastInputTime = ToTime(details, LastInputOffset),
            ClientName = ToText(api.Query(id, ClientName)),
            ClientAddress = ToAddress(api.Query(id, ClientAddress)),
            ClientWidth = width,
            ClientHeight = height,
        };
    }

    /// <summary>Rejects a structure that is too short.</summary>
    /// <param name="value">The bytes, or null.</param>
    /// <param name="size">The size of the structure.</param>
    /// <returns>The bytes, or null when the structure is missing or too short.</returns>
    private static byte[]? OfSize(byte[]? value, int size) => value?.Length >= size ? value : null;

    /// <summary>Converts the size of the client display.</summary>
    /// <param name="value">The bytes of a WTS_CLIENT_DISPLAY structure, or null.</param>
    /// <returns>The size in pixels, or null for both when there is no client.</returns>
    private static (int? Width, int? Height) ToSize(byte[]? value) => value is { Length: >= DisplaySize } && BitConverter.ToInt32(value, 0) is > 0 and var width
        ? (width, BitConverter.ToInt32(value, HeightOffset))
        : (null, null);

    /// <summary>Converts a time.</summary>
    /// <param name="details">The bytes of a WTSINFOEXW structure, or null.</param>
    /// <param name="offset">The offset of the time.</param>
    /// <returns>The time, or null when it is not set.</returns>
    private static DateTimeOffset? ToTime(byte[]? details, int offset) =>
        details is not null && BitConverter.ToInt64(details, offset) is > 0 and var time ? DateTimeOffset.FromFileTime(time) : null;

    /// <summary>Converts a text that ends with a zero character.</summary>
    /// <param name="value">The UTF-16 bytes, or null.</param>
    /// <returns>The text, or null when it is missing or empty.</returns>
    private static string? ToText(byte[]? value) => value is null ? null : NullIfEmpty(Encoding.Unicode.GetString(value).TrimEnd('\0'));

    /// <summary>Replaces an empty text.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The text, or null when it is empty.</returns>
    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>Copies a part of an array.</summary>
    /// <param name="value">The array.</param>
    /// <param name="offset">The offset of the part.</param>
    /// <param name="size">The size of the part.</param>
    /// <returns>The copy.</returns>
    private static byte[] Copy(byte[] value, int offset, int size)
    {
        var part = new byte[size];
        Array.Copy(value, offset, part, 0, size);
        return part;
    }
}
