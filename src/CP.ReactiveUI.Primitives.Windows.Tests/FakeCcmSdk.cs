// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;
using CitrixHostNativeMethods = CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host.NativeMethods;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Plays the exports of the Citrix CCM SDK with managed callbacks and the module with a Windows library.</summary>
internal sealed class FakeCcmSdk : IDisposable
{
    /// <summary>The application connection name of every adapter.</summary>
    internal const string ConnectionName = "test-\u00E9\u4E2D";

    /// <summary>The connection identifier of every session.</summary>
    internal const int ConnectionId = 9;

    /// <summary>The number of 32-bit fields of the session structure.</summary>
    private const int NumberCount = 24;

    /// <summary>The number of string fields of the session structure.</summary>
    private const int TextCount = 7;

    /// <summary>The LOAD_LIBRARY_SEARCH_SYSTEM32 flag.</summary>
    private const uint SearchSystem32 = 0x800U;

    /// <summary>The exported callbacks by name.</summary>
    private readonly Dictionary<string, Delegate> _exports;

    /// <summary>The strings of the allocated session structures.</summary>
    private readonly List<IntPtr> _texts = [];

    /// <summary>Initializes a new instance of the <see cref="FakeCcmSdk"/> class.</summary>
    internal FakeCcmSdk()
    {
        InitializeOperation initialize = Initialize;
        UninitializeOperation uninitialize = Uninitialize;
        GetSessionOperation getSession = GetSession;
        SessionOperation disconnect = Disconnect;
        SessionOperation logoff = Logoff;
        FreeSessionOperation freeSession = FreeSession;
        _exports = new(StringComparer.Ordinal)
        {
            ["CCMInitialize"] = initialize,
            ["CCMUninitialize"] = uninitialize,
            ["CCMGetSessionInfo"] = getSession,
            ["CCMDisconnectSession"] = disconnect,
            ["CCMLogoffSession"] = logoff,
            ["CCMFreeICASession"] = freeSession,
        };
    }

    /// <summary>Starts the use of the SDK.</summary>
    /// <param name="connectionName">The UTF-8 connection name.</param>
    /// <returns>The result code.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int InitializeOperation(IntPtr connectionName);

    /// <summary>Ends the use of the SDK.</summary>
    /// <returns>The result code.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int UninitializeOperation();

    /// <summary>Allocates the information of a session.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <param name="session">Receives the session structure.</param>
    /// <returns>The result code.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetSessionOperation(int sessionId, out IntPtr session);

    /// <summary>Changes a session.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <returns>The result code.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SessionOperation(int sessionId);

    /// <summary>Releases session structures.</summary>
    /// <param name="count">The number of structures.</param>
    /// <param name="session">The first structure.</param>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate void FreeSessionOperation(uint count, IntPtr session);

    /// <summary>Gets the loaded Windows library that takes the place of the SDK module.</summary>
    internal SafeCitrixModuleHandle Module { get; } = CitrixHostNativeMethods.LoadLibraryEx("kernel32.dll", IntPtr.Zero, SearchSystem32);

    /// <summary>Gets the calls in order, with their arguments.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the name of an export that the module does not have.</summary>
    internal string MissingExport { get; init; }

    /// <summary>Gets the result code of the initialization.</summary>
    internal int InitializeResult { get; init; }

    /// <summary>Gets the result code of a session query.</summary>
    internal int SessionResult { get; init; }

    /// <summary>Gets a value indicating whether a session query returns a structure.</summary>
    internal bool HasSession { get; init; } = true;

    /// <summary>Gets the value of the flags at odd positions of the structure. The others have the opposite value.</summary>
    internal bool OddFlags { get; init; } = true;

    /// <summary>Gets the result code of a disconnect request.</summary>
    internal int DisconnectResult { get; init; }

    /// <summary>Gets the result code of a logoff request.</summary>
    internal int LogoffResult { get; init; }

    /// <summary>Gets the number of allocated session structures that were not released.</summary>
    internal int OpenSessions { get; private set; }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Module.Dispose();

    /// <summary>Opens an adapter that uses the callbacks.</summary>
    /// <returns>The adapter, which owns the module.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal NativeCitrixCcmHostSessionApi Open() => new(CcmLibrary.Open(Module, ConnectionName, GetExport));

    /// <summary>Gets the information that a query returns.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <returns>The expected information.</returns>
    internal CcmHostSessionInformation CreateExpectedInformation(int sessionId) =>
        new(
            sessionId,
            ConnectionId,
            FriendlyName: "Published Desktop",
            NonSeamlessAppTitle: string.Empty,
            IsFullScreen: OddFlags,
            Ssl: !OddFlags,
            EncryptionLevel: "Basic",
            EngineVersion: "24.2",
            ServerName: "server-\u00E9\u4E2D",
            UserName: "user",
            DomainName: "domain",
            RxFrameCount: One,
            TxFrameCount: Two,
            RxByteCount: Three,
            TxByteCount: uint.MaxValue,
            RxFrameErrorCount: Five,
            TxFrameErrorCount: Six,
            SeamlessMode: OddFlags,
            ZlMode: !OddFlags,
            Cgp: OddFlags,
            SpeedBrowseEnabled: !OddFlags,
            LastLatency: Seven,
            AverageLatency: Eight,
            RoundTripDeviation: Nine,
            HorizontalResolution: OneThousandTwentyFour,
            VerticalResolution: SevenHundredSixtyEight,
            ColorDepth: ThirtyTwo,
            AudioEnabled: OddFlags,
            PdaEnabled: !OddFlags,
            TwnEnabled: OddFlags,
            PnpEnabled: !OddFlags);

    /// <summary>Writes 32-bit fields and moves behind them.</summary>
    /// <param name="position">The position in the structure.</param>
    /// <param name="values">The values.</param>
    private static void WriteNumbers(ref IntPtr position, params uint[] values)
    {
        foreach (var value in values)
        {
            Marshal.WriteInt32(position, unchecked((int)value));
            position += sizeof(uint);
        }
    }

    /// <summary>Allocates a UTF-8 string.</summary>
    /// <param name="value">The string, or <see langword="null" /> for no string.</param>
    /// <returns>The native string, or zero.</returns>
    private static IntPtr AllocateText(string value)
    {
        if (value is null)
        {
            return IntPtr.Zero;
        }

        var bytes = Encoding.UTF8.GetBytes($"{value}\0");
        var text = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, text, bytes.Length);
        return text;
    }

    /// <summary>Reads a UTF-8 string.</summary>
    /// <param name="text">The native string.</param>
    /// <returns>The string.</returns>
    private static string ReadText(IntPtr text)
    {
        List<byte> bytes = [];
        for (var value = Marshal.ReadByte(text); value != 0; value = Marshal.ReadByte(text, bytes.Count))
        {
            bytes.Add(value);
        }

        return Encoding.UTF8.GetString([.. bytes]);
    }

    /// <summary>Gets the address of a callback.</summary>
    /// <param name="module">The module that is asked.</param>
    /// <param name="name">The export name.</param>
    /// <returns>The address, or zero when the module does not have the export.</returns>
    private IntPtr GetExport(SafeCitrixModuleHandle module, string name) =>
        ReferenceEquals(module, Module) && name != MissingExport ? Marshal.GetFunctionPointerForDelegate(_exports[name]) : IntPtr.Zero;

    /// <summary>Records the initialization.</summary>
    /// <param name="connectionName">The UTF-8 connection name.</param>
    /// <returns>The result code.</returns>
    private int Initialize(IntPtr connectionName)
    {
        Calls.Add($"initialize {ReadText(connectionName)}");
        return InitializeResult;
    }

    /// <summary>Records the end of the use.</summary>
    /// <returns>The success code.</returns>
    private int Uninitialize()
    {
        Calls.Add("uninitialize");
        return 0;
    }

    /// <summary>Records a disconnect request.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <returns>The result code.</returns>
    private int Disconnect(int sessionId)
    {
        Calls.Add($"disconnect {sessionId}");
        return DisconnectResult;
    }

    /// <summary>Records a logoff request.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <returns>The result code.</returns>
    private int Logoff(int sessionId)
    {
        Calls.Add($"logoff {sessionId}");
        return LogoffResult;
    }

    /// <summary>Allocates the information of a session.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <param name="session">Receives the session structure.</param>
    /// <returns>The result code.</returns>
    private int GetSession(int sessionId, out IntPtr session)
    {
        Calls.Add($"query {sessionId}");
        session = HasSession ? AllocateSession((uint)sessionId) : IntPtr.Zero;
        return SessionResult;
    }

    /// <summary>Releases one session structure.</summary>
    /// <param name="count">The number of structures.</param>
    /// <param name="session">The structure.</param>
    private void FreeSession(uint count, IntPtr session)
    {
        Calls.Add($"free {count}");
        Marshal.FreeHGlobal(session);
        foreach (var text in _texts)
        {
            Marshal.FreeHGlobal(text);
        }

        _texts.Clear();
        OpenSessions--;
    }

    /// <summary>Allocates the CCM_ICASession structure of a session.</summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <returns>The structure.</returns>
    private IntPtr AllocateSession(uint sessionId)
    {
        var expected = CreateExpectedInformation((int)sessionId);
        var odd = OddFlags ? 1U : 0U;
        var even = 1U - odd;
        var session = Marshal.AllocHGlobal((NumberCount * sizeof(uint)) + (TextCount * IntPtr.Size));
        var position = session;
        WriteNumbers(ref position, sessionId, ConnectionId);
        WriteTexts(ref position, expected.FriendlyName, null);
        WriteNumbers(ref position, odd, even);
        WriteTexts(ref position, expected.EncryptionLevel, expected.EngineVersion, expected.ServerName, expected.UserName, expected.DomainName);
        WriteNumbers(ref position, expected.RxFrameCount, expected.TxFrameCount, expected.RxByteCount, expected.TxByteCount);
        WriteNumbers(ref position, expected.RxFrameErrorCount, expected.TxFrameErrorCount, odd, even, odd, even);
        WriteNumbers(ref position, expected.LastLatency, expected.AverageLatency, expected.RoundTripDeviation);
        WriteNumbers(ref position, expected.HorizontalResolution, expected.VerticalResolution, expected.ColorDepth, odd, even, odd, even);
        OpenSessions++;
        return session;
    }

    /// <summary>Writes string fields and moves behind them.</summary>
    /// <param name="position">The position in the structure.</param>
    /// <param name="values">The strings, or <see langword="null" /> for a field without a string.</param>
    private void WriteTexts(ref IntPtr position, params string[] values)
    {
        foreach (var value in values)
        {
            var text = AllocateText(value);
            _texts.Add(text);
            Marshal.WriteIntPtr(position, text);
            position += IntPtr.Size;
        }
    }
}
