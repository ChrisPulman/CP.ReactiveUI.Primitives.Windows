// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;

/// <summary>Helper class for the WinFrame API, which is used by Citrix XenApp and XenDesktop.</summary>
public static class WinFrame
{
    /// <summary>WF_EVENT_FLUSH, the mask that releases the waits in progress instead of waiting.</summary>
    internal const EventMask FlushEvent = unchecked((EventMask)0x80000000);

    /// <summary>The current session identifier.</summary>
    private const int CurrentSession = -1;

    /// <summary>The members that marshalling needs on a structure when the application is trimmed.</summary>
    private const DynamicallyAccessedMemberTypes MarshalledMembers =
        DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors;

    /// <summary>The log source for Citrix API diagnostics.</summary>
    private static readonly HostLogger Log = new(typeof(WinFrame));

    /// <summary>The current server handle.</summary>
    private static readonly IntPtr CurrentServer = IntPtr.Zero;

    /// <summary>The native API used to perform WinFrame calls.</summary>
    private static IWinFrameApi _api = new NativeWinFrameApi();

    /// <summary>Gets a value indicating whether WinFrame, the API for Citrix, is available and answers queries about the current session.</summary>
    /// <remarks>Citrix does not limit this query to ICA sessions. A true value does not say that the session is an ICA session.</remarks>
    public static bool IsAvailable
    {
        get
        {
            try
            {
                return QuerySessionConnectState().HasValue;
            }
            catch (Exception ex)
            {
                Log.CitrixUnavailable(ex);
            }

            return false;
        }
    }

    /// <summary>Gets the value of <see cref="IsAvailable" />, which has the correct spelling and is the property to use.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool IsAvailabe => IsAvailable;

    /// <summary>Retrieves the IPv4 address of the client PC.</summary>
    /// <returns>The IP address, or <see langword="null" /> when the query fails or the client does not use IPv4.</returns>
    /// <remarks>For an IPv6 client, use <see cref="QueryClientAddress" /> and <see cref="ClientAddress.ToIPAddress" />.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetClientIpAddress() => QueryClientAddress()?.IpAddress;

    /// <summary>Retrieves the name of the client PC.</summary>
    /// <returns>The host name of the client.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetClientName() => QuerySessionInformation(InfoClasses.ClientName);

    /// <summary>Retrieves the address of the client PC, which can be an IPv4 or an IPv6 address.</summary>
    /// <returns>The client address, or <see langword="null" /> when the query fails.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ClientAddress? QueryClientAddress() => QuerySessionStructure<ClientAddress>(InfoClasses.ClientAddress);

    /// <summary>Retrieves the display size and color depth of the client.</summary>
    /// <returns>The client display, or <see langword="null" /> when the query fails, which it does outside an ICA session.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ClientDisplay? QueryClientDisplay() => QuerySessionStructure<ClientDisplay>(InfoClasses.ClientDisplay);

    /// <summary>Retrieves the latency between the session and the client.</summary>
    /// <returns>The client latency, or <see langword="null" /> when the query fails.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ClientLatency? QueryClientLatency() => QuerySessionStructure<ClientLatency>(InfoClasses.ClientLatency);

    /// <summary>Retrieves the programs that the client started in the session.</summary>
    /// <returns>The program information, or <see langword="null" /> when the query fails, which it does outside an ICA session.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AppInfo? QueryAppInfo() => QuerySessionStructure<AppInfo>(InfoClasses.AppInfo);

    /// <summary>Retrieves the name, version and address of the client.</summary>
    /// <returns>The client information, or <see langword="null" /> when the query fails, which it does outside an ICA session.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ClientInfo? QueryClientInfo() => QuerySessionStructure<ClientInfo>(InfoClasses.ClientInfo);

    /// <summary>Retrieves the user, domain and connection name of the session.</summary>
    /// <returns>The user information, or <see langword="null" /> when the query fails, which it does outside an ICA session.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static UserInfo? QueryUserInfo() => QuerySessionStructure<UserInfo>(InfoClasses.UserInfo);

    /// <summary>Retrieves the times at which the session was connected, disconnected and used.</summary>
    /// <returns>The session times, or <see langword="null" /> when the query fails.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SessionTime? QuerySessionTime() => QuerySessionStructure<SessionTime>(InfoClasses.SessionTime);

    /// <summary>Retrieves the version that WFVersion reports for the server that runs the session.</summary>
    /// <returns>The operating system version, or <see langword="null" /> when the query fails.</returns>
    /// <remarks>The Citrix function reference calls it the version of the operating system. The Citrix programming guide calls it the version of the Virtual Delivery Agent.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static OsVersionInfo? QueryOsVersion() => QuerySessionStructure<OsVersionInfo>(InfoClasses.Version);

    /// <summary>Retrieves the connection state from WFQuerySessionInformation.</summary>
    /// <returns>The connection state, or <see langword="null" /> when the query fails or answers with less data.</returns>
    public static ConnectStates? QuerySessionConnectState()
    {
        if (!_api.QuerySessionInformation(CurrentServer, CurrentSession, InfoClasses.ConnectState, out var state, out var length))
        {
            return null;
        }

        try
        {
            return length < sizeof(int) ? null : (ConnectStates)Marshal.ReadInt32(state);
        }
        finally
        {
            _api.FreeMemory(state);
        }
    }

    /// <summary>Retrieves a string value from WFQuerySessionInformation.</summary>
    /// <param name="infoClass">The information class to retrieve.</param>
    /// <returns>The text, or <see langword="null" /> when the query fails. It ends at the first null character or at the end of the data.</returns>
    public static string QuerySessionInformation(InfoClasses infoClass)
    {
        if (!_api.QuerySessionInformation(CurrentServer, CurrentSession, infoClass, out var address, out var length))
        {
            return null;
        }

        try
        {
            return ReadText(address, length);
        }
        finally
        {
            _api.FreeMemory(address);
        }
    }

    /// <summary>Waits for a Citrix session event before returning.</summary>
    /// <param name="eventMask">The event mask to wait for.</param>
    /// <returns>The events that happened.</returns>
    /// <exception cref="Win32Exception">The native wait operation failed.</exception>
    /// <remarks>Citrix documents that WFWaitSystemEvent gives inconsistent results for a WS VDA.</remarks>
    public static EventMask WaitSystemEvent(EventMask eventMask)
    {
        if (_api.WaitSystemEvent(CurrentServer, eventMask, out var result))
        {
            return result;
        }

        throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    /// <summary>Makes every <see cref="WaitSystemEvent" /> call that is in progress return, without waiting for an event.</summary>
    /// <exception cref="Win32Exception">The native operation failed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void FlushSystemEvents() => _ = WaitSystemEvent(FlushEvent);

    /// <summary>Replaces the native API and returns the replaced adapter.</summary>
    /// <param name="api">The replacement native API adapter.</param>
    /// <returns>The replaced native API adapter.</returns>
    internal static IWinFrameApi ExchangeApi(IWinFrameApi api)
    {
        Throw.IfNull(api);
        var previousApi = _api;
        _api = api;
        return previousApi;
    }

    /// <summary>Reads a text that ends at its first null character or at the end of its buffer.</summary>
    /// <param name="address">The buffer, or zero when there is none.</param>
    /// <param name="length">The number of bytes of the buffer.</param>
    /// <returns>The text, or <see langword="null" /> when there is no buffer.</returns>
    private static unsafe string ReadText(IntPtr address, int length)
    {
        if (address == IntPtr.Zero)
        {
            return null;
        }

        var text = new ReadOnlySpan<char>((void*)address, length / sizeof(char));
        var end = text.IndexOf('\0');
        return text.Slice(0, end < 0 ? text.Length : end).ToString();
    }

    /// <summary>Retrieves the specified struct.</summary>
    /// <typeparam name="T">The type of the struct to return.</typeparam>
    /// <param name="infoClass">The information class to retrieve.</param>
    /// <returns>The struct of type <typeparamref name="T"/>, or <see langword="null" /> when the query fails or answers with less data.</returns>
    private static T? QuerySessionStructure<[DynamicallyAccessedMembers(MarshalledMembers)] T>(InfoClasses infoClass)
        where T : struct
    {
        if (!_api.QuerySessionInformation(CurrentServer, CurrentSession, infoClass, out var address, out var length))
        {
            return null;
        }

        try
        {
            return length < Marshal.SizeOf<T>() ? null : Marshal.PtrToStructure<T>(address);
        }
        finally
        {
            _api.FreeMemory(address);
        }
    }

    /// <summary>Managed adapter for the WFAPI exports.</summary>
    internal sealed class NativeWinFrameApi : IWinFrameApi
    {
        /// <summary>The native session-information query.</summary>
        private readonly QuerySessionInformationDelegate _querySessionInformation;

        /// <summary>The native session-event wait.</summary>
        private readonly WaitSystemEventDelegate _waitSystemEvent;

        /// <summary>The native memory release action.</summary>
        private readonly Action<IntPtr> _freeMemory;

        /// <summary>Initializes a new instance of the <see cref="NativeWinFrameApi" /> class.</summary>
        public NativeWinFrameApi()
            : this(NativeMethods.WFQuerySessionInformation, NativeMethods.WFWaitSystemEvent, NativeMethods.WFFreeMemory)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="NativeWinFrameApi" /> class.</summary>
        /// <param name="querySessionInformation">The session-information query delegate.</param>
        /// <param name="waitSystemEvent">The session-event wait delegate.</param>
        /// <param name="freeMemory">The memory release action.</param>
        internal NativeWinFrameApi(
            QuerySessionInformationDelegate querySessionInformation,
            WaitSystemEventDelegate waitSystemEvent,
            Action<IntPtr> freeMemory)
        {
            Throw.IfNull(querySessionInformation);
            Throw.IfNull(waitSystemEvent);
            Throw.IfNull(freeMemory);
            _querySessionInformation = querySessionInformation;
            _waitSystemEvent = waitSystemEvent;
            _freeMemory = freeMemory;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool QuerySessionInformation(
            IntPtr serverHandle,
            int sessionId,
            InfoClasses infoType,
            out IntPtr buffer,
            out int bytesReturned) =>
            _querySessionInformation(serverHandle, sessionId, infoType, out buffer, out bytesReturned);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool WaitSystemEvent(IntPtr serverHandle, EventMask eventMask, out EventMask eventFlags) =>
            _waitSystemEvent(serverHandle, eventMask, out eventFlags);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void FreeMemory(IntPtr memory) => _freeMemory(memory);
    }
}
