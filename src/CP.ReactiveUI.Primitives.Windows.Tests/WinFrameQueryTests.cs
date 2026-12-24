// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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

    /// <summary>The WFAPI code of a display with 32 bits per pixel.</summary>
    private const int ThirtyTwoBitCode = 16;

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
        using var api = new FakeWinFrameApi(InfoClasses.ClientDisplay, ToBytes(DisplayWidth, DisplayHeight, ThirtyTwoBitCode));

        var display = WinFrame.QueryClientDisplay();

        await Assert.That(display.Value.ClientSize.Width).IsEqualTo(DisplayWidth);
        await Assert.That(display.Value.ClientSize.Height).IsEqualTo(DisplayHeight);
        await Assert.That(display.Value.ColorDepth).IsEqualTo((uint)ThirtyTwo);
        await Assert.That(api.FreeCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the client latency is read and its memory released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClientLatencyIsReadAsync()
    {
        using var api = new FakeWinFrameApi(InfoClasses.ClientLatency, ToBytes(One, Two, Three));

        var latency = WinFrame.QueryClientLatency();

        await Assert.That(latency.Value.Avarage).IsEqualTo((uint)One);
        await Assert.That(latency.Value.Last).IsEqualTo((uint)Two);
        await Assert.That(latency.Value.Derivation).IsEqualTo((uint)Three);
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

    /// <summary>Verifies that the imports keep the error code that the failures report.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImportsKeepTheLastErrorAsync()
    {
        var methods = NativeImportMetadata.ReadMethodsThatKeepTheLastError(typeof(WinFrame).Assembly);

        await Assert.That(methods).Contains("WFQuerySessionInformation");
        await Assert.That(methods).Contains("WFWaitSystemEvent");
    }

#endif
    /// <summary>Lays numbers out as consecutive 32-bit fields.</summary>
    /// <param name="values">The numbers.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ToBytes(params int[] values)
    {
        var bytes = new byte[values.Length * sizeof(int)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    /// <summary>Answers one information class with fixed data, and rejects all others.</summary>
    private sealed class FakeWinFrameApi : IWinFrameApi, IDisposable
    {
        /// <summary>The information class that is answered.</summary>
        private readonly InfoClasses _infoClass;

        /// <summary>The answer.</summary>
        private readonly byte[] _data;

        /// <summary>The replaced native functions.</summary>
        private readonly IWinFrameApi _previous;

        /// <summary>Initializes a new instance of the <see cref="FakeWinFrameApi" /> class.</summary>
        /// <param name="infoClass">The information class that is answered.</param>
        /// <param name="data">The answer.</param>
        internal FakeWinFrameApi(InfoClasses infoClass, byte[] data)
        {
            _infoClass = infoClass;
            _data = data;
            _previous = WinFrame.ExchangeApi(this);
        }

        /// <summary>Gets the error code of a wait that fails, or zero for a wait that succeeds.</summary>
        internal int WaitError { get; init; }

        /// <summary>Gets the last requested event mask.</summary>
        internal EventMask LastMask { get; private set; }

        /// <summary>Gets the number of released answers.</summary>
        internal int FreeCount { get; private set; }

        /// <inheritdoc />
        public bool QuerySessionInformation(IntPtr serverHandle, int sessionId, InfoClasses infoType, out IntPtr buffer, out int bytesReturned)
        {
            buffer = IntPtr.Zero;
            bytesReturned = 0;
            if (infoType != _infoClass)
            {
                return false;
            }

            buffer = Marshal.AllocHGlobal(_data.Length);
            Marshal.Copy(_data, 0, buffer, _data.Length);
            bytesReturned = _data.Length;
            return true;
        }

        /// <inheritdoc />
        public bool WaitSystemEvent(IntPtr serverHandle, EventMask eventMask, out EventMask eventFlags)
        {
            LastMask = eventMask;
            eventFlags = EventMask.None;
#if !NETFRAMEWORK
            Marshal.SetLastPInvokeError(WaitError);
#endif
            return WaitError == 0;
        }

        /// <inheritdoc />
        public void FreeMemory(IntPtr memory)
        {
            FreeCount++;
            Marshal.FreeHGlobal(memory);
        }

        /// <inheritdoc />
        public void Dispose() => _ = WinFrame.ExchangeApi(_previous);
    }
}
