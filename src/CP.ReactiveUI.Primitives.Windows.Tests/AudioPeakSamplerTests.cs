// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif
using Windows.Win32.Media.Audio;
using Windows.Win32.Media.Audio.Endpoints;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the level meter of an audio device, which stays open between two readings.</summary>
public sealed class AudioPeakSamplerTests
{
    /// <summary>The identifier of the first device.</summary>
    private const string DeviceId = "first";

    /// <summary>The level of the first device.</summary>
    private const float FirstLevel = 0.25F;

    /// <summary>The level of the second device.</summary>
    private const float SecondLevel = 0.75F;

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The status for a device that disappeared.</summary>
    private const int DeviceInvalidated = unchecked((int)0x88890004);

    /// <summary>Verifies one meter serves all readings of a device, and another default device gets another meter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_DefaultDeviceChanges_OpensNewMeterAsync()
    {
        using var firstMeter = new AudioMeterStub(FirstLevel);
        using var secondMeter = new AudioMeterStub(SecondLevel);
        using var firstDevice = CreateDevice(DeviceId, firstMeter);
        using var secondDevice = CreateDevice("second", secondMeter);
        using var enumerator = new AudioEnumeratorStub();
        var sampler = Open(enumerator);

        await Assert.That(sampler.Capture()).IsNull();
        enumerator.Devices.Add(firstDevice);
        await Assert.That(sampler.Capture()).IsEqualTo(FirstLevel);
        await Assert.That(sampler.Capture()).IsEqualTo(FirstLevel);
        await Assert.That(firstMeter.Object.References).IsEqualTo(Two);
        enumerator.Devices[0] = secondDevice;
        await Assert.That(sampler.Capture()).IsEqualTo(SecondLevel);
        await Assert.That(firstDevice.IsReleased).IsTrue();
        enumerator.Devices.Clear();
        await Assert.That(sampler.Capture()).IsNull();
        await Assert.That(secondDevice.IsReleased).IsTrue();
        sampler.Dispose();
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a device that disappears during a reading has no level, and the next reading opens the meter again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_DeviceDisappears_OpensMeterAgainAsync()
    {
        using var meter = new AudioMeterStub(FirstLevel) { Status = DeviceInvalidated };
        using var enumerator = new AudioEnumeratorStub(CreateDevice(DeviceId, meter));
        var sampler = Open(enumerator);

        await Assert.That(sampler.Capture()).IsNull();
        await Assert.That(enumerator.IsReleased).IsTrue();
        meter.Status = 0;
        await Assert.That(sampler.Capture()).IsEqualTo(FirstLevel);
        sampler.Dispose();
        sampler.Dispose();
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a device whose meter cannot be opened has no level, and another failure is reported with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_Fails_ReportsErrorAsync()
    {
        using var meter = new AudioMeterStub(FirstLevel) { Status = AccessDenied };
        using var enumerator = new AudioEnumeratorStub(CreateDevice(DeviceId, meter));
        var sampler = Open(enumerator);
        enumerator.Devices[0].Failures[nameof(IMMDevice.Activate)] = DeviceInvalidated;

        await Assert.That(sampler.Capture()).IsNull();
        enumerator.Devices[0].Failures.Clear();
        var error = await Assert.That(sampler.Capture).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        sampler.Dispose();
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Opens the meter of the default playback device.</summary>
    /// <param name="enumerator">The device enumerator.</param>
    /// <returns>The meter.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ISystemSampler<float?> Open(AudioEnumeratorStub enumerator) =>
        new WindowsAudioApi(enumerator.Create).OpenPeakMeter(new(null, AudioDeviceKind.Output, AudioRole.Console));

    /// <summary>Creates a device with a meter.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="meter">The meter.</param>
    /// <returns>The device.</returns>
    private static AudioEndpointStub CreateDevice(string id, AudioMeterStub meter)
    {
        var device = new AudioEndpointStub(id);
        device.Services[IAudioMeterInformation.IID_Guid] = meter.Object;
        return device;
    }
}
