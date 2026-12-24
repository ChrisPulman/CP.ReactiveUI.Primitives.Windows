// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the structured WinFrame queries and the event functions against replaced native functions.</summary>
public sealed class WinFrameQueryTests
{
    /// <summary>The expected display width.</summary>
    private const int DisplayWidth = 1920;

    /// <summary>The expected display height.</summary>
    private const int DisplayHeight = 1080;

    /// <summary>The native code of a display with 15 bits per pixel.</summary>
    private const int FifteenBitCode = 16;

    /// <summary>The number of bytes of the address field in WF_CLIENT_ADDRESS.</summary>
    private const int AddressFieldLength = 20;

    /// <summary>The number of bytes in front of the address, which hold the port.</summary>
    private const int PortLength = 2;

    /// <summary>The number of characters of the service pack name in OSVERSIONINFOW.</summary>
    private const int ServicePackLength = 128;

    /// <summary>The service pack name used by the tests.</summary>
    private const string ServicePack = "Service Pack 1";

    /// <summary>The WF_EVENT_FLUSH mask.</summary>
    private const uint FlushMask = 0x80000000U;

#if !NETFRAMEWORK
    /// <summary>The ERROR_ACCESS_DENIED code.</summary>
    private const int AccessDeniedError = 5;

#endif

    /// <summary>Verifies that the client display is read and its memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClientDisplayIsReadAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.ClientDisplay, ToBytes(DisplayWidth, DisplayHeight, FifteenBitCode));

        var display = WinFrame.QueryClientDisplay();

        await Assert.That(display.Value.ClientSize.Width).IsEqualTo(DisplayWidth);
        await Assert.That(display.Value.ClientSize.Height).IsEqualTo(DisplayHeight);
        await Assert.That(display.Value.ColorDepth).IsEqualTo((uint)Fifteen);
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the IPv4 or IPv6 address of a client is read behind the two bytes of the port, and its memory released.</summary>
    /// <param name="family">The native address family.</param>
    /// <param name="expectedFamily">The expected address family.</param>
    /// <param name="text">The address of the client.</param>
    /// <param name="ipv4Text">The expected IPv4 text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(2, AddressFamily.InterNetwork, "10.20.30.40", "10.20.30.40")]
    [Arguments(23, AddressFamily.InterNetworkV6, "2001:db8:1:2:3:4:5:6", null)]
    [Arguments(23, AddressFamily.InterNetworkV6, "fe80::1", null)]
    public async Task ClientAddressIsReadAsync(int family, AddressFamily expectedFamily, string text, string ipv4Text)
    {
        var expected = IPAddress.Parse(text);
        using var api = new FakeWinFrameApi(InfoClasses.ClientAddress, [.. ToBytes(family), .. ToAddressField(expected.GetAddressBytes())]);

        var address = WinFrame.QueryClientAddress();
        var clientIpAddress = WinFrame.GetClientIpAddress();

        await Assert.That(address.Value.AddressFamily).IsEqualTo(expectedFamily);
        await Assert.That(address.Value.ToIPAddress()).IsEqualTo(expected);
        await Assert.That(address.Value.IpAddress).IsEqualTo(ipv4Text);
        await Assert.That(address.Value.ToString()).IsEqualTo($"{expectedFamily}|{text}");
        await Assert.That(clientIpAddress).IsEqualTo(ipv4Text);
        await Assert.That(api.FreeCount).IsEqualTo(Two);
    }

    /// <summary>Verifies that the native bytes of an IPv6 address keep their order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IPv6AddressKeepsTheOrderOfItsBytesAsync()
    {
        byte[] address = [0, 0, 0x20, 0x01, 0x0D, 0xB8, 0, 1, 0, 2, 0, 3, 0, 4, 0, 5, 0, 6, 0, 0];

        await Assert.That(new ClientAddress(AddressFamily.InterNetworkV6, address).ToIPAddress().ToString()).IsEqualTo("2001:db8:1:2:3:4:5:6");
    }

    /// <summary>Verifies that another address family gives no IP address.</summary>
    /// <param name="family">The address family.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AddressFamily.Unspecified)]
    [Arguments(AddressFamily.Ipx)]
    [Arguments(AddressFamily.NetBios)]
    public async Task OtherAddressFamilyGivesNoIPAddressAsync(AddressFamily family)
    {
        var address = new ClientAddress(family, ToAddressField([Ten, Twenty, Thirty, Forty]));

        await Assert.That(address.ToIPAddress()).IsNull();
        await Assert.That(address.IpAddress).IsNull();
        await Assert.That(address.ToString()).IsEqualTo($"{family}|");
    }

    /// <summary>Verifies that the client latency is read and its memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClientLatencyIsReadAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.ClientLatency, ToBytes(One, Two, Three));

        var latency = WinFrame.QueryClientLatency();

        await Assert.That(latency.Value.Average).IsEqualTo((uint)One);
        await Assert.That(latency.Value.Last).IsEqualTo((uint)Two);
        await Assert.That(latency.Value.Deviation).IsEqualTo((uint)Three);
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the operating system version is read and its memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OsVersionIsReadAsync()
    {
        var numbers = ToBytes(TwoHundredEighty, Ten, One, FourThousandEightHundred, Two);
        var name = Encoding.Unicode.GetBytes(ServicePack.PadRight(ServicePackLength, '\0'));
        using var api = new FakeWinFrameApi(InfoClasses.Version, [.. numbers, .. name]);

        var version = WinFrame.QueryOsVersion();

        await Assert.That(version.Value.MajorVersion).IsEqualTo(Ten);
        await Assert.That(version.Value.MinorVersion).IsEqualTo(One);
        await Assert.That(version.Value.BuildNumber).IsEqualTo(FourThousandEightHundred);
        await Assert.That(version.Value.ServicePackVersion).IsEqualTo(ServicePack);
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a failed query gives no value and releases no memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedQueriesGiveNoValueAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.Reserved, []);

        await Assert.That(WinFrame.QueryClientAddress().HasValue).IsFalse();
        await Assert.That(WinFrame.QueryClientDisplay().HasValue).IsFalse();
        await Assert.That(WinFrame.QueryClientLatency().HasValue).IsFalse();
        await Assert.That(WinFrame.QueryOsVersion().HasValue).IsFalse();
        await Assert.That(WinFrame.GetClientIpAddress()).IsNull();
        await Assert.That(WinFrame.IsAvailable).IsFalse();
        await Assert.That(api.FreeCount).IsEqualTo(0);
    }

    /// <summary>Verifies that only an IPv4 address is formatted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyAnIPv4AddressIsFormattedAsync()
    {
        byte[] address = [0, 0, 10, 20, 30, 40, .. new byte[Fourteen]];

        await Assert.That(new ClientAddress(AddressFamily.InterNetwork, address).IpAddress).IsEqualTo("10.20.30.40");
        await Assert.That(new ClientAddress(AddressFamily.InterNetworkV6, address).IpAddress).IsNull();
    }

    /// <summary>Verifies that the waits in progress are released with the flush mask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FlushUsesTheFlushMaskAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.Reserved, []);

        WinFrame.FlushSystemEvents();

        await Assert.That(unchecked((uint)api.LastMask)).IsEqualTo(FlushMask);
    }

#if !NETFRAMEWORK
    /// <summary>Verifies that a failed wait reports the error of the native call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedWaitReportsTheNativeErrorAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.Reserved, []) { WaitError = AccessDeniedError };
        Win32Exception error = null;
        try
        {
            _ = WinFrame.WaitSystemEvent(EventMask.All);
        }
        catch (Win32Exception exception)
        {
            error = exception;
        }

        await Assert.That(error.NativeErrorCode).IsEqualTo(AccessDeniedError);
    }

#endif
    /// <summary>Lays an address out in the native field: two bytes for the port, the address, and unused bytes that are not zero.</summary>
    /// <param name="address">The bytes of the address.</param>
    /// <returns>The bytes of the field.</returns>
    private static byte[] ToAddressField(byte[] address) =>
        [byte.MaxValue, byte.MaxValue, .. address, .. Enumerable.Repeat(byte.MaxValue, AddressFieldLength - PortLength - address.Length)];

    /// <summary>Lays numbers out as consecutive 32-bit fields.</summary>
    /// <param name="values">The numbers.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ToBytes(params int[] values)
    {
        var bytes = new byte[values.Length * sizeof(int)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }
}
