// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Net;
using System.Text;
using CP.ReactiveUI.Primitives.Windows.Native;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the sessions of the computer, the conversion of the native values, and the session streams.</summary>
public sealed class SessionMonitoringTests
{
    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>A session that no computer has.</summary>
    private const int MissingSession = 0x7FFFFFFF;

    /// <summary>The size of WTSINFOEXW.</summary>
    private const int DetailsSize = 232;

    /// <summary>The offset of SessionFlags in WTSINFOEXW.</summary>
    private const int FlagsOffset = 16;

    /// <summary>The offset of LogonTime in WTSINFOEXW.</summary>
    private const int LogonOffset = 168;

    /// <summary>The size of WTS_CLIENT_ADDRESS.</summary>
    private const int AddressSize = 24;

    /// <summary>The address family AF_INET.</summary>
    private const byte FamilyInternet = 2;

    /// <summary>The address family AF_INET6.</summary>
    private const byte FamilyInternet6 = 23;

    /// <summary>The user of the fake session.</summary>
    private const string User = "user";

    /// <summary>The name of the fake session.</summary>
    private const string ConsoleName = "console";

    /// <summary>A valid native time.</summary>
    private const long FileTime = 133_000_000_000_000_000;

    /// <summary>The entry of the fake session.</summary>
    private static readonly SessionListEntry Entry = new(Three, Four, ConsoleName, User, string.Empty);

    /// <summary>Verifies the properties describe this process and this computer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_Computer_DescribeThisProcessAsync()
    {
        using var process = Process.GetCurrentProcess();
        await Assert.That(SessionMonitoring.CurrentSessionId).IsEqualTo(process.SessionId);
        await Assert.That(SessionMonitoring.ConsoleSessionId is null or >= 0).IsTrue();
        await Assert.That(SessionMonitoring.IsRemoteSession).IsEqualTo(WindowsSessionReader.IsRemote(new WindowsSessionApi()));
        await Assert.That(new WindowsSessionApi().HasReversedLockFlags).IsEqualTo(Environment.OSVersion.Version is { Major: Six, Minor: One });
    }

    /// <summary>Verifies the native functions report a missing session and a missing process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeQuery_MissingSession_FailsAsync()
    {
        await Assert.That(SessionNative.Query(MissingSession, WindowsSessionReader.SessionInfoEx)).IsNull();
        await Assert.That(static () => SessionNative.GetProcessSession(uint.MaxValue)).ThrowsExactly<Win32Exception>();
    }

    /// <summary>Verifies the list contains the session of this process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSessions_Computer_ContainsCurrentSessionAsync()
    {
        using var process = Process.GetCurrentProcess();
        var sessions = SessionMonitoring.GetSessions();
        var current = SessionMonitoring.GetCurrentSession();

        await Assert.That(current).IsNotNull();
        await Assert.That(current!.SessionId).IsEqualTo(process.SessionId);
        await Assert.That(CountSessions(sessions, process.SessionId)).IsEqualTo(One);
    }

    /// <summary>Verifies a failed list has an error and no entries.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeList_UnknownLevel_FailsAsync()
    {
        await Assert.That(SessionNative.Enumerate(0, out var sessions)).IsNotEqualTo(0);
        await Assert.That(sessions.Length).IsEqualTo(0);
    }

    /// <summary>Verifies both streams start with the current state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_Sessions_StartWithCurrentStateAsync()
    {
        var current = new SnapshotRecorder<WindowsSession>();
        var all = new SnapshotRecorder<IReadOnlyList<WindowsSession>>();
        using (SessionMonitoring.ObserveCurrentSession().Subscribe(current))
        {
            using (SessionMonitoring.ObserveSessions().Subscribe(all))
            {
                var first = await current.WaitForValuesAsync(One);
                var list = await all.WaitForValuesAsync(One);
                await Assert.That(first[0].SessionId).IsEqualTo(SessionMonitoring.CurrentSessionId);
                await Assert.That(CountSessions(list[0], first[0].SessionId)).IsEqualTo(One);
                await Assert.That(current.IsThreadPoolThread).IsTrue();
            }
        }

        await Assert.That(current.Error).IsNull();
        await Assert.That(all.Error).IsNull();
    }

    /// <summary>Verifies every native value is converted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_CompleteValues_AreConvertedAsync()
    {
        var api = new FakeApi { Entries = [Entry] };
        var details = CreateDetails(0);
        for (var index = 0; index < Four; index++)
        {
            Write(details, LogonOffset + (index * sizeof(long)), BitConverter.GetBytes(FileTime + index));
        }

        api.Values[WindowsSessionReader.SessionInfoEx] = details;
        api.Values[WindowsSessionReader.ClientProtocolType] = [Two, 0];
        api.Values[WindowsSessionReader.ClientName] = Encoding.Unicode.GetBytes("client\0");
        api.Values[WindowsSessionReader.ClientAddress] = CreateAddress(FamilyInternet);
        api.Values[WindowsSessionReader.ClientDisplay] = [.. BitConverter.GetBytes(OneThousandNineHundredTwenty), .. BitConverter.GetBytes(OneThousandEighty), .. BitConverter.GetBytes(Sixteen)];

        var session = WindowsSessionReader.Read(api, Three)!;

        await Assert.That(session).IsEqualTo(new()
        {
            SessionId = Three,
            State = WindowsSessionState.Disconnected,
            Name = ConsoleName,
            UserName = User,
            IsRemote = true,
            IsLocked = true,
            LogonTime = DateTimeOffset.FromFileTime(FileTime),
            ConnectTime = DateTimeOffset.FromFileTime(FileTime + One),
            DisconnectTime = DateTimeOffset.FromFileTime(FileTime + Two),
            LastInputTime = DateTimeOffset.FromFileTime(FileTime + Three),
            ClientName = "client",
            ClientAddress = IPAddress.Parse("6.7.8.9"),
            ClientWidth = OneThousandNineHundredTwenty,
            ClientHeight = OneThousandEighty,
        });
        await Assert.That(WindowsSessionReader.Read(api, Four)).IsNull();
    }

    /// <summary>Verifies missing, short and empty native values give null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_MissingValues_AreNullAsync()
    {
        var api = new FakeApi { Entries = [new(Three, 0, null, null, null)] };
        var expected = new WindowsSession { SessionId = Three };
        await Assert.That(WindowsSessionReader.ReadAll(api)[0]).IsEqualTo(expected);

        int[] classes =
        [
            WindowsSessionReader.SessionInfoEx,
            WindowsSessionReader.ClientProtocolType,
            WindowsSessionReader.ClientName,
            WindowsSessionReader.ClientAddress,
            WindowsSessionReader.ClientDisplay,
        ];
        foreach (var informationClass in classes)
        {
            api.Values[informationClass] = [];
        }

        await Assert.That(WindowsSessionReader.ReadAll(api)[0]).IsEqualTo(expected);

        api.Values[WindowsSessionReader.SessionInfoEx] = CreateDetails(-1);
        api.Values[WindowsSessionReader.ClientProtocolType] = [0, 0];
        api.Values[WindowsSessionReader.ClientDisplay] = new byte[Twelve];
        await Assert.That(WindowsSessionReader.ReadAll(api)[0]).IsEqualTo(expected with { IsRemote = false });
    }

    /// <summary>Verifies the lock flags, also with the opposite meaning of Windows 7.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToLocked_Flags_FollowTheWindowsVersionAsync()
    {
        await Assert.That(WindowsSessionReader.ToLocked(0, false)).IsTrue();
        await Assert.That(WindowsSessionReader.ToLocked(One, false)).IsFalse();
        await Assert.That(WindowsSessionReader.ToLocked(0, true)).IsFalse();
        await Assert.That(WindowsSessionReader.ToLocked(One, true)).IsTrue();
        await Assert.That(WindowsSessionReader.ToLocked(-1, false)).IsNull();
    }

    /// <summary>Verifies the addresses of a client.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToAddress_Families_AreConvertedAsync()
    {
        await Assert.That(WindowsSessionReader.ToAddress(CreateAddress(FamilyInternet))).IsEqualTo(IPAddress.Parse("6.7.8.9"));
        await Assert.That(WindowsSessionReader.ToAddress(CreateAddress(FamilyInternet6))).IsEqualTo(IPAddress.Parse("0405:0607:0809:0a0b:0c0d:0e0f:1011:1213"));
        await Assert.That(WindowsSessionReader.ToAddress(CreateAddress(0))).IsNull();
        await Assert.That(WindowsSessionReader.ToAddress(null)).IsNull();
        await Assert.That(WindowsSessionReader.ToAddress([])).IsNull();
    }

    /// <summary>Verifies the remote state comes from the session, and from the system metric when Windows does not tell it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsRemote_Sources_AreUsedInOrderAsync()
    {
        var api = new FakeApi { HasRemoteMetric = true };
        await Assert.That(WindowsSessionReader.IsRemote(api)).IsTrue();
        api.Values[WindowsSessionReader.IsRemoteSession] = [];
        await Assert.That(WindowsSessionReader.IsRemote(api)).IsTrue();
        api.Values[WindowsSessionReader.IsRemoteSession] = [0];
        await Assert.That(WindowsSessionReader.IsRemote(api)).IsFalse();
        api.Values[WindowsSessionReader.IsRemoteSession] = [One];
        await Assert.That(WindowsSessionReader.IsRemote(api)).IsTrue();
    }

    /// <summary>Verifies a missing console session and a failed list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_MissingConsoleAndList_AreReportedAsync()
    {
        await Assert.That(WindowsSessionReader.GetConsoleSession(new FakeApi { ConsoleSessionId = uint.MaxValue })).IsNull();
        await Assert.That(WindowsSessionReader.GetConsoleSession(new FakeApi { ConsoleSessionId = One })).IsEqualTo(One);

        var failure = await Assert.That(static () => WindowsSessionReader.ReadAll(new FakeApi { Error = AccessDenied })).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies two lists are equal when only the last input differs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Comparer_Lists_IgnoreTheLastInputAsync()
    {
        var comparer = WindowsSessionListComparer.Instance;
        var session = new WindowsSession { SessionId = One };
        WindowsSession[] sessions = [session];

        await Assert.That(comparer.Equals(sessions, [session with { LastInputTime = DateTimeOffset.FromFileTime(FileTime) }])).IsTrue();
        await Assert.That(comparer.Equals(sessions, [session with { IsLocked = true }])).IsFalse();
        await Assert.That(comparer.Equals(sessions, [session, session])).IsFalse();
        await Assert.That(comparer.GetHashCode(sessions)).IsEqualTo(One);
        await Assert.That(WindowsSessionComparer.Instance.GetHashCode(session)).IsEqualTo(One);
    }

    /// <summary>Verifies an event and a new window cause a read, and that a missing session completes the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_EventsAndNewWindow_ReadAgainAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var window = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        using var operations = WindowsSessionListener.OverrideOperationsForTesting(
            static (_, _) => SharedMessageWindow.ObserveWindowMessages(),
            static (_, _) => true,
            static _ => true,
            static sessionId => sessionId == Three);
        var value = User;
        var recorder = new SnapshotRecorder<string>();
        using var subscription = SessionMonitoring.Watch(
            recorder,
            SessionListenerScope.CurrentSession,
            (out string result) => SessionMonitoring.TryRead(Volatile.Read(ref value), out result),
            StringComparer.Ordinal);
        _ = await recorder.WaitForValuesAsync(One);

        Volatile.Write(ref value, "window");
        handles.OnNext(0);
        handles.OnNext(One);
        _ = await recorder.WaitForValuesAsync(Two);
        Volatile.Write(ref value, "event");
        messages.OnNext(CreateMessage(Three));
        var values = await recorder.WaitForValuesAsync(Three);
        await Assert.That(string.Join(",", values)).IsEqualTo("user,window,event");

        Volatile.Write(ref value, null!);
        messages.OnNext(CreateMessage(Three));
        await recorder.WaitForEndAsync();
        await Assert.That(recorder.IsCompleted).IsTrue();
        await Assert.That(messages.HasObservers).IsFalse();
        await Assert.That(handles.HasObservers).IsFalse();
    }

    /// <summary>Verifies a refused registration and the end of the window reach the observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_RefusedRegistration_EndsWithErrorAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>(One, true);
        using var window = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, One);
        var refused = new SnapshotRecorder<string>();
        using (WindowsSessionListener.OverrideOperationsForTesting(SharedMessageWindow.ObserveWindowMessages, static (_, _) => false, static _ => true))
        {
            using var subscription = SessionMonitoring.Watch(refused, SessionListenerScope.AllSessions, ReadUser, StringComparer.Ordinal);
            await refused.WaitForEndAsync();
        }

        await Assert.That(refused.Error).IsTypeOf<InvalidOperationException>();

        var completed = new SnapshotRecorder<string>();
        using (WindowsSessionListener.OverrideOperationsForTesting(SharedMessageWindow.ObserveWindowMessages, static (_, _) => true, static _ => true))
        {
            using var subscription = SessionMonitoring.Watch(completed, SessionListenerScope.AllSessions, ReadUser, StringComparer.Ordinal);
            messages.Complete();
            await completed.WaitForEndAsync();
        }

        await Assert.That(completed.IsCompleted).IsTrue();
    }

    /// <summary>Verifies a listener gets the events of its scope, also when another listener widened the registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Listener_Scope_FiltersOtherSessionsAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        List<int> scopes = [];
        using var operations = WindowsSessionListener.OverrideOperationsForTesting(
            (setup, _) =>
            {
                setup(One);
                return messages;
            },
            (_, scope) =>
            {
                scopes.Add(scope);
                return true;
            },
            static _ => true,
            static sessionId => sessionId == Three);
        using var currentListener = new WindowsSessionListener();
        using var allListener = new WindowsSessionListener(SessionListenerScope.AllSessions);
        List<int> current = [];
        List<int> all = [];
        using var currentSubscription = currentListener.ObserveSessionChanges().SubscribeOnNext(change => current.Add(change.SessionId));
        using var allSubscription = allListener.ObserveSessionChanges().SubscribeOnNext(change => all.Add(change.SessionId));
        messages.OnNext(CreateMessage(Three));
        messages.OnNext(CreateMessage(Four));

        await Assert.That(string.Join(",", scopes)).IsEqualTo("0,1");
        await Assert.That(string.Join(",", current)).IsEqualTo("3");
        await Assert.That(string.Join(",", all)).IsEqualTo("3,4");
        await Assert.That(static () => new WindowsSessionListener((SessionListenerScope)Two)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => new WindowsSessionListener((SessionListenerScope)(-1))).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Reads a value that never changes.</summary>
    /// <param name="value">Receives the value.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool ReadUser(out string value)
    {
        value = User;
        return true;
    }

    /// <summary>Creates a session message.</summary>
    /// <param name="sessionId">The session.</param>
    /// <returns>The message.</returns>
    private static WindowMessage CreateMessage(int sessionId) =>
        new(One, WindowsMessages.WM_WTSSESSION_CHANGE, (nint)WtsSessionChangeEvents.WTS_SESSION_LOCK, sessionId);

    /// <summary>Counts the entries of a session.</summary>
    /// <param name="sessions">The list.</param>
    /// <param name="sessionId">The session.</param>
    /// <returns>The number of entries.</returns>
    private static int CountSessions(IReadOnlyList<WindowsSession> sessions, int sessionId)
    {
        var count = 0;
        foreach (var session in sessions)
        {
            count += session.SessionId == sessionId ? One : 0;
        }

        return count;
    }

    /// <summary>Creates a WTSINFOEXW structure.</summary>
    /// <param name="flags">The lock flags.</param>
    /// <returns>The bytes.</returns>
    private static byte[] CreateDetails(int flags)
    {
        var details = new byte[DetailsSize];
        Write(details, FlagsOffset, BitConverter.GetBytes(flags));
        return details;
    }

    /// <summary>Creates a WTS_CLIENT_ADDRESS structure whose bytes count up.</summary>
    /// <param name="family">The address family.</param>
    /// <returns>The bytes.</returns>
    private static byte[] CreateAddress(byte family)
    {
        var address = new byte[AddressSize];
        for (var index = sizeof(int); index < address.Length; index++)
        {
            address[index] = (byte)index;
        }

        address[0] = family;
        return address;
    }

    /// <summary>Writes a value into a structure.</summary>
    /// <param name="target">The structure.</param>
    /// <param name="offset">The offset of the value.</param>
    /// <param name="value">The value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Write(byte[] target, int offset, byte[] value) => value.CopyTo(target, offset);

    /// <summary>Provides sessions without Windows.</summary>
    private sealed class FakeApi : ISessionApi
    {
        /// <inheritdoc />
        public int CurrentSessionId => Three;

        /// <inheritdoc />
        public uint ConsoleSessionId { get; init; }

        /// <inheritdoc />
        public bool HasReversedLockFlags => false;

        /// <inheritdoc />
        public bool HasRemoteMetric { get; init; }

        /// <summary>Gets the session list.</summary>
        internal SessionListEntry[] Entries { get; init; } = [];

        /// <summary>Gets the error of the session list.</summary>
        internal int Error { get; init; }

        /// <summary>Gets the values of a session by their WTS_INFO_CLASS value.</summary>
        internal Dictionary<int, byte[]> Values { get; } = [];

        /// <inheritdoc />
        public int Enumerate(out SessionListEntry[] sessions)
        {
            sessions = Entries;
            return Error;
        }

        /// <inheritdoc />
        public byte[]? Query(int sessionId, int informationClass) => Values.TryGetValue(informationClass, out var value) ? value : null;
    }
}
