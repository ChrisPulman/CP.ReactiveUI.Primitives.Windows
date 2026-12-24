// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the session queries with buffers that are built from the documented layout of the WFAPI structures.</summary>
public sealed class WinFrameSessionQueryTests
{
    /// <summary>The native value of January 1, 1970 in UTC.</summary>
    private const long UnixEpoch = 116_444_736_000_000_000L;

    /// <summary>The number of bytes of an address.</summary>
    private const int AddressLength = 20;

    /// <summary>Verifies that the programs of a session are read and their memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AppInfoIsReadAsync()
    {
        using var texts = new NativeTexts();
        using var api = new FakeWinFrameApi(InfoClasses.AppInfo, [.. texts.Add("notepad.exe"), .. texts.Add(@"C:\Work"), .. texts.Add("Editor")]);

        var info = WinFrame.QueryAppInfo();

        await Assert.That(info.Value.InitialProgram).IsEqualTo("notepad.exe");
        await Assert.That(info.Value.WorkingDirectory).IsEqualTo(@"C:\Work");
        await Assert.That(info.Value.ApplicationName).IsEqualTo("Editor");
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the client of a session is read and its memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClientInfoIsReadAsync()
    {
        using var texts = new NativeTexts();
        byte[] numbers = [.. BitConverter.GetBytes(Hundred), .. BitConverter.GetBytes(TwoHundred), .. BitConverter.GetBytes(ThreeHundred)];
        byte[] address = [.. BitConverter.GetBytes((int)AddressFamily.InterNetwork), 0, 0, 10, 20, 30, 40, .. new byte[Fourteen]];
        var padding = new byte[IntPtr.Size - sizeof(int)];
        using var api = new FakeWinFrameApi(
            InfoClasses.ClientInfo,
            [.. texts.Add("client-\u00E9"), .. texts.Add(@"C:\ICA"), .. numbers, .. address, .. padding]);

        var info = WinFrame.QueryClientInfo();

        await Assert.That(info.Value.Name).IsEqualTo("client-\u00E9");
        await Assert.That(info.Value.Directory).IsEqualTo(@"C:\ICA");
        await Assert.That(info.Value.BuildNumber).IsEqualTo(Hundred);
        await Assert.That(info.Value.ProductId).IsEqualTo(TwoHundred);
        await Assert.That(info.Value.HardwareId).IsEqualTo(ThreeHundred);
        await Assert.That(info.Value.Address.AddressFamily).IsEqualTo(AddressFamily.InterNetwork);
        await Assert.That(info.Value.Address.IpAddress).IsEqualTo("10.20.30.40");
        await Assert.That(info.Value.Address.ToIPAddress()).IsEqualTo(IPAddress.Parse("10.20.30.40"));
        await Assert.That(address.Length).IsEqualTo(sizeof(int) + AddressLength);
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the user of a session is read and its memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UserInfoIsReadAsync()
    {
        using var texts = new NativeTexts();
        using var api = new FakeWinFrameApi(InfoClasses.UserInfo, [.. texts.Add("user"), .. texts.Add(null), .. texts.Add("ica-tcp#1")]);

        var info = WinFrame.QueryUserInfo();

        await Assert.That(info.Value.Username).IsEqualTo("user");
        await Assert.That(info.Value.Domain).IsEqualTo(string.Empty);
        await Assert.That(info.Value.ConnectionName).IsEqualTo("ica-tcp#1");
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the times of a session are read and their memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SessionTimeIsReadAsync()
    {
        var epoch = DateTimeOffset.FromUnixTimeSeconds(0);
        long[] times =
        [
            UnixEpoch + TimeSpan.TicksPerSecond,
            0,
            UnixEpoch + TimeSpan.TicksPerMinute,
            UnixEpoch + TimeSpan.TicksPerHour,
            UnixEpoch + TimeSpan.TicksPerDay,
        ];
        var data = new byte[times.Length * sizeof(long)];
        Buffer.BlockCopy(times, 0, data, 0, data.Length);
        using var api = new FakeWinFrameApi(InfoClasses.SessionTime, data);

        var info = WinFrame.QuerySessionTime();

        await Assert.That(info.Value.ConnectTime).IsEqualTo(epoch.AddSeconds(1));
        await Assert.That(info.Value.DisconnectTime).IsNull();
        await Assert.That(info.Value.LastInputTime).IsEqualTo(epoch.AddMinutes(1));
        await Assert.That(info.Value.LogonTime).IsEqualTo(epoch.AddHours(1));
        await Assert.That(info.Value.CurrentTime).IsEqualTo(epoch.AddDays(1));
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a missing text is an empty string, and that it equals one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingTextIsEmptyAsync()
    {
        AppInfo app = default;
        ClientInfo client = default;
        UserInfo user = default;

        await Assert.That(app.InitialProgram + app.WorkingDirectory + app.ApplicationName).IsEqualTo(string.Empty);
        await Assert.That(client.Name + client.Directory).IsEqualTo(string.Empty);
        await Assert.That(user.Username + user.Domain + user.ConnectionName).IsEqualTo(string.Empty);
        await Assert.That(app.InitialProgram).IsNotNull();
        await Assert.That(client.Name).IsNotNull();
        await Assert.That(user.Username).IsNotNull();
        await Assert.That(app).IsEqualTo(new(string.Empty, string.Empty, string.Empty));
        await Assert.That(client).IsEqualTo(new(string.Empty, string.Empty, 0, 0, 0, default));
        await Assert.That(user).IsEqualTo(new(string.Empty, string.Empty, string.Empty));
        await Assert.That(client.GetHashCode()).IsEqualTo(new ClientInfo(string.Empty, string.Empty, 0, 0, 0, default).GetHashCode());
    }

    /// <summary>Verifies that failed queries give no value and release no memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedQueriesGiveNoValueAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.Reserved, []);

        await Assert.That(WinFrame.QueryAppInfo().HasValue).IsFalse();
        await Assert.That(WinFrame.QueryClientInfo().HasValue).IsFalse();
        await Assert.That(WinFrame.QueryUserInfo().HasValue).IsFalse();
        await Assert.That(WinFrame.QuerySessionTime().HasValue).IsFalse();
        await Assert.That(api.FreeCount).IsEqualTo(0);
    }

    /// <summary>Verifies that an answer with less data than the structure gives no value, and that its memory is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShortAnswerGivesNoValueAsync()
    {
        using var state = new FakeWinFrameApi(InfoClasses.ConnectState, new byte[sizeof(int) - 1]);
        var connectState = WinFrame.QuerySessionConnectState();
        using var time = new FakeWinFrameApi(InfoClasses.SessionTime, new byte[Marshal.SizeOf<SessionTime>() - 1]);
        var sessionTime = WinFrame.QuerySessionTime();
        using var missing = new FakeWinFrameApi(InfoClasses.UserInfo, null);
        var userInfo = WinFrame.QueryUserInfo();

        await Assert.That(connectState).IsNull();
        await Assert.That(sessionTime.HasValue).IsFalse();
        await Assert.That(userInfo.HasValue).IsFalse();
        await Assert.That(state.FreeCount).IsEqualTo(1);
        await Assert.That(time.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a text ends at its first null character or at the end of the answer, whichever comes first.</summary>
    /// <param name="data">The characters in memory.</param>
    /// <param name="length">The number of bytes that belong to the answer.</param>
    /// <param name="expected">The expected text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("user\0", 10, "user")]
    [Arguments("user\0rest", 18, "user")]
    [Arguments("user", 8, "user")]
    [Arguments("user", 4, "us")]
    [Arguments("user", 5, "us")]
    [Arguments("user", 0, "")]
    public async Task TextEndsWithItsAnswerAsync(string data, int length, string expected)
    {
        using var api = new FakeWinFrameApi(InfoClasses.UserName, System.Text.Encoding.Unicode.GetBytes(data)) { ReportedLength = length };

        await Assert.That(WinFrame.QuerySessionInformation(InfoClasses.UserName)).IsEqualTo(expected);
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that an answer without a buffer gives no text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnswerWithoutABufferGivesNoTextAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.UserName, null);

        await Assert.That(WinFrame.QuerySessionInformation(InfoClasses.UserName)).IsNull();
    }

    /// <summary>Owns the native strings that the structures point to.</summary>
    private sealed class NativeTexts : IDisposable
    {
        /// <summary>The strings.</summary>
        private readonly List<IntPtr> _texts = [];

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var text in _texts)
            {
                Marshal.FreeHGlobal(text);
            }
        }

        /// <summary>Allocates a string.</summary>
        /// <param name="value">The string, or <see langword="null" /> for a null pointer.</param>
        /// <returns>The bytes of the pointer to the string.</returns>
        internal byte[] Add(string value)
        {
            var text = Marshal.StringToHGlobalUni(value);
            _texts.Add(text);
            return IntPtr.Size == sizeof(long) ? BitConverter.GetBytes(text.ToInt64()) : BitConverter.GetBytes(text.ToInt32());
        }
    }
}
