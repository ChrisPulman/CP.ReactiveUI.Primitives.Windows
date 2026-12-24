// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how DDC/CI sessions are opened, read, controlled, and closed.</summary>
public sealed class BrightnessDisplayTests
{
    /// <summary>The fixture monitor description.</summary>
    private const string DisplayName = "Generic PnP Monitor";

    /// <summary>A brightness inside the fixture range.</summary>
    private const uint ValidBrightness = 75U;

    /// <summary>A physical monitor handle that no process owns.</summary>
    private const int UnknownHandle = int.MaxValue;

    /// <summary>The fixture logical monitor.</summary>
    private static readonly IntPtr LogicalMonitor = new(7);

    /// <summary>Verifies every packed entry is read, and that the handle zero is closed like the others.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenForMonitor_PackedEntries_OpensAndClosesEveryMonitorAsync()
    {
        const int lastHandle = 2;
        var longName = new string('n', FakeBrightnessMonitorApi.DescriptionLength);
        var api = new FakeBrightnessMonitorApi((0, DisplayName), (1, longName), (lastHandle, string.Empty));

        var displays = BrightnessDisplay.OpenForMonitor(LogicalMonitor, api);
        await Assert.That(Array.ConvertAll(displays, static display => display.Description)).IsEquivalentTo([DisplayName, longName, string.Empty], CollectionOrdering.Matching);
        await Assert.That(api.ClosedHandles).IsEmpty();

        foreach (var display in displays)
        {
            display.Dispose();
            display.Dispose();
        }

        await Assert.That(api.ClosedHandles).IsEquivalentTo([0, 1, lastHandle], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a logical monitor without physical monitors opens no session.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenForMonitor_NoPhysicalMonitor_ReturnsNothingAsync() =>
        await Assert.That(BrightnessDisplay.OpenForMonitor(LogicalMonitor, new FakeBrightnessMonitorApi())).IsEmpty();

    /// <summary>Verifies a failed native call ends the opening with its Windows error.</summary>
    /// <param name="failedCall">The native call that fails.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(IBrightnessMonitorApi.TryCount))]
    [Arguments(nameof(IBrightnessMonitorApi.TryOpen))]
    public async Task OpenForMonitor_FailedCall_ThrowsAsync(string failedCall)
    {
        var api = new FakeBrightnessMonitorApi((0, DisplayName)) { FailedCall = failedCall };
        await Assert.That(() => BrightnessDisplay.OpenForMonitor(LogicalMonitor, api)).Throws<NativeWin32Exception>();
    }

    /// <summary>Verifies a sample holds the native range of a supported monitor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_SupportedMonitor_ReturnsRangeAsync()
    {
        var api = new FakeBrightnessMonitorApi();
        using var display = new BrightnessDisplay(IntPtr.Zero, DisplayName, api);
        var sample = display.Capture();

        await Assert.That(sample.Description).IsEqualTo(DisplayName);
        await Assert.That(sample.Transport).IsEqualTo(BrightnessTransport.DdcCi);
        await Assert.That(sample.IsSupported).IsTrue();
        await Assert.That(sample.Minimum).IsEqualTo(api.Minimum);
        await Assert.That(sample.Current).IsEqualTo(api.Current);
        await Assert.That(sample.Maximum).IsEqualTo(api.Maximum);
        await Assert.That(sample.Error).IsNull();
    }

    /// <summary>Verifies a monitor without brightness data reports the reason and whether it supports brightness.</summary>
    /// <param name="failedCall">The native call that fails, or null when every call succeeds.</param>
    /// <param name="capabilities">The reported capability flags.</param>
    /// <param name="isSupported">Whether the monitor supports brightness.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(IBrightnessMonitorApi.TryReadCapabilities), 2U, false)]
    [Arguments(null, 4U, false)]
    [Arguments(nameof(IBrightnessMonitorApi.TryRead), 2U, true)]
    public async Task Capture_UnavailableBrightness_ExplainsReasonAsync(string? failedCall, uint capabilities, bool isSupported)
    {
        using var display = new BrightnessDisplay(IntPtr.Zero, DisplayName, new FakeBrightnessMonitorApi { FailedCall = failedCall, Capabilities = capabilities });
        var sample = display.Capture();

        await Assert.That(sample.Description).IsEqualTo(DisplayName);
        await Assert.That(sample.Transport).IsEqualTo(BrightnessTransport.DdcCi);
        await Assert.That(sample.IsSupported).IsEqualTo(isSupported);
        await Assert.That(sample.Error).IsNotNullOrEmpty();
        await Assert.That(sample.Current).IsNull();
    }

    /// <summary>Verifies a brightness within the native range reaches the monitor, including both limits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetBrightness_WithinRange_ChangesMonitorAsync()
    {
        var api = new FakeBrightnessMonitorApi();
        using var display = new BrightnessDisplay(IntPtr.Zero, DisplayName, api);
        foreach (var value in new[] { api.Minimum, ValidBrightness, api.Maximum })
        {
            await Assert.That(display.SetBrightness(value)).IsSameReferenceAs(display);
            await Assert.That(api.Current).IsEqualTo(value);
        }
    }

    /// <summary>Verifies a brightness outside the native range is rejected before the monitor changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetBrightness_OutsideRange_ThrowsAsync()
    {
        var api = new FakeBrightnessMonitorApi();
        var original = api.Current;
        using var display = new BrightnessDisplay(IntPtr.Zero, DisplayName, api);

        await Assert.That(() => display.SetBrightness(api.Minimum - 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => display.SetBrightness(api.Maximum + 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(api.Current).IsEqualTo(original);
    }

    /// <summary>Verifies a failed read or write reports its Windows error.</summary>
    /// <param name="failedCall">The native call that fails.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(IBrightnessMonitorApi.TryRead))]
    [Arguments(nameof(IBrightnessMonitorApi.TryWrite))]
    public async Task SetBrightness_FailedCall_ThrowsAsync(string failedCall)
    {
        using var display = new BrightnessDisplay(IntPtr.Zero, DisplayName, new FakeBrightnessMonitorApi { FailedCall = failedCall });
        await Assert.That(() => display.SetBrightness(ValidBrightness)).Throws<NativeWin32Exception>();
    }

    /// <summary>Verifies a closed session does not reach the monitor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_ClosedSession_RejectsRequestsAsync()
    {
        var api = new FakeBrightnessMonitorApi();
        var original = api.Current;
        var display = new BrightnessDisplay(IntPtr.Zero, DisplayName, api);
        display.Dispose();

        await Assert.That(display.Capture).Throws<ObjectDisposedException>();
        await Assert.That(() => display.SetBrightness(ValidBrightness)).Throws<ObjectDisposedException>();
        await Assert.That(api.Current).IsEqualTo(original);
    }

    /// <summary>Verifies Windows rejects a logical monitor that does not exist.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenForMonitor_UnknownLogicalMonitor_ThrowsAsync() =>
        await Assert.That(static () => BrightnessDisplay.OpenForMonitor(new(-1))).Throws<NativeWin32Exception>();

    /// <summary>Verifies Windows rejects every request for a physical monitor that does not exist.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsApi_UnknownPhysicalMonitor_FailsAsync()
    {
        var api = BrightnessNativeMethods.Windows;
        using var handle = new BrightnessMonitorHandle(new(UnknownHandle), new FakeBrightnessMonitorApi());
        using var display = new BrightnessDisplay(new(UnknownHandle), DisplayName, api);

        await Assert.That(display.Capture().IsSupported).IsFalse();
        await Assert.That(display.Capture().Error).IsNotNullOrEmpty();
        await Assert.That(() => display.SetBrightness(ValidBrightness)).Throws<NativeWin32Exception>();
        await Assert.That(api.TryRead(handle, out _, out _, out _)).IsFalse();
        await Assert.That(api.TryWrite(handle, ValidBrightness)).IsFalse();
        await Assert.That(api.TryClose(new(UnknownHandle))).IsFalse();
    }
}
