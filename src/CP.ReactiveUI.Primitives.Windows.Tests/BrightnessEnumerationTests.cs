// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that one unreadable monitor does not end a brightness capture.</summary>
public sealed class BrightnessEnumerationTests
{
    /// <summary>The number of physical monitors behind the readable logical monitor.</summary>
    private const int DisplayCount = 2;

    /// <summary>The logical monitor that opens.</summary>
    private static readonly IntPtr ReadableMonitor = new(7);

    /// <summary>Verifies documented native failures are recorded and later monitors are still captured and closed.</summary>
    /// <param name="failureType">The failure of the first monitor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(Win32Exception))]
    [Arguments(typeof(DllNotFoundException))]
    [Arguments(typeof(EntryPointNotFoundException))]
    public async Task Capture_UnreadableMonitor_RecordsErrorAndContinuesAsync(Type failureType)
    {
        var failure = (Exception)Activator.CreateInstance(failureType)!;
        FakeDisplay[] displays = [new(), new()];
        var samples = new List<BrightnessSample>();
        var errors = new List<string>();

        BrightnessNativeMethods.Capture(
            [new(1), ReadableMonitor],
            monitor => monitor == ReadableMonitor ? displays : throw failure,
            samples,
            errors);

        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0]).IsEqualTo(failure.Message);
        await Assert.That(samples.Count).IsEqualTo(DisplayCount);
        await Assert.That(samples[0].Id).IsEqualTo("7:0");
        await Assert.That(samples[1].Id).IsEqualTo("7:1");
        await Assert.That(displays[0].IsClosed).IsTrue();
        await Assert.That(displays[1].IsClosed).IsTrue();
    }

    /// <summary>Verifies an incomplete monitor list is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Enumerate_FailedList_RecordsErrorAsync()
    {
        var samples = new List<BrightnessSample>();
        var errors = new List<string>();
        BrightnessNativeMethods.Enumerate(static _ => 0, samples, errors);

        await Assert.That(samples).IsEmpty();
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0]).IsNotEmpty();
    }

    /// <summary>Verifies the native enumeration returns samples and errors without failing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Enumerate_NativeMonitors_DoesNotThrowAsync()
    {
        var samples = new List<BrightnessSample>();
        var errors = new List<string>();
        BrightnessNativeMethods.Enumerate(samples, errors);

        foreach (var sample in samples)
        {
            await Assert.That(sample.Id).Contains(":");
            await Assert.That(sample.Transport).IsEqualTo(BrightnessTransport.DdcCi);
        }

        foreach (var error in errors)
        {
            await Assert.That(error).IsNotEmpty();
        }
    }

    /// <summary>Provides one brightness sample and records its disposal.</summary>
    private sealed class FakeDisplay : ISystemSampler<BrightnessSample>
    {
        /// <summary>Gets a value indicating whether the monitor is closed.</summary>
        internal bool IsClosed { get; private set; }

        /// <inheritdoc />
        public BrightnessSample Capture() => new() { Transport = BrightnessTransport.DdcCi };

        /// <inheritdoc />
        public void Dispose() => IsClosed = true;
    }
}
