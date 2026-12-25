// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the selection, the commands and the streams of an audio device.</summary>
public sealed class AudioTargetTests
{
    /// <summary>The identifier of the device.</summary>
    private const string DeviceId = "device";

    /// <summary>An identifier that no computer has, so a command for it changes nothing.</summary>
    private const string UnknownId = "{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}";

    /// <summary>The level that the tests set.</summary>
    private const float Level = 0.25F;

    /// <summary>Gets the selection of the test target.</summary>
    private static AudioSelection Selection => new(DeviceId, default, default);

    /// <summary>Gets a change of a device.</summary>
    private static AudioDeviceChange DeviceChange => new(AudioDeviceChangeKind.Removed, DeviceId, null, null, null);

    /// <summary>Verifies the default devices of this computer can be read, or Windows reports an error. Nothing is changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultTargets_ThisComputer_AreReadAsync()
    {
        foreach (var target in (AudioTarget[])[AudioTarget.DefaultOutput, AudioTarget.DefaultInput, AudioTarget.ForDefault(AudioDeviceKind.Output, AudioRole.Communications)])
        {
            var (volume, error) = HardwareCall.Try(target.GetVolume);

            await Assert.That(volume is null || error is null).IsTrue();
            await Assert.That(volume?.Level ?? 0F).IsBetween(0F, 1F);
        }
    }

    /// <summary>Verifies a device that this computer does not have has no volume, accepts no command, and can be observed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForDevice_UnknownDevice_HasNoVolumeAsync()
    {
        var target = AudioTarget.ForDevice(UnknownId);
        var devices = new WaitingObserver<AudioDevice?>();
        var volumes = new WaitingObserver<AudioVolume?>();
        using var deviceSubscription = target.ObserveDevice().Subscribe(devices);
        using var volumeSubscription = target.ObserveVolume().Subscribe(volumes);
        var peaks = new WaitingObserver<float?>();
        using var peakSubscription = target.ObservePeak(TimeSpan.FromMilliseconds(1)).Subscribe(peaks);

        await Assert.That(HardwareCall.Try(target.GetDevice).Value).IsNull();
        await Assert.That(HardwareCall.Try(target.GetVolume).Value).IsNull();
        await Assert.That(HardwareCall.Try(() => target.TrySetVolume(Level)).Value).IsFalse();
        await Assert.That(HardwareCall.Try(() => target.TrySetMuted(true)).Value).IsFalse();
        await Assert.That(HardwareCall.Try(target.TryStepUp).Value).IsFalse();
        await Assert.That(HardwareCall.Try(target.TryStepDown).Value).IsFalse();
        await Assert.That((devices.Values.Length == 1 && devices.Values[0] is null) || devices.WaitForError() is NativeWin32Exception).IsTrue();
        await Assert.That((volumes.Values.Length == 1 && volumes.Values[0] is null) || volumes.WaitForError() is NativeWin32Exception).IsTrue();
        await Assert.That(SpinWait.SpinUntil(() => peaks.Values.Length > 0 || peaks.Error is NativeWin32Exception, TimeSpan.FromSeconds(Thirty))).IsTrue();
        await Assert.That(Array.TrueForAll(peaks.Values, static peak => peak is null)).IsTrue();
    }

    /// <summary>Verifies wrong directions, roles, identifiers and levels are refused before Windows is asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WrongArguments_ThrowAsync()
    {
        const AudioDeviceKind UnknownKind = AudioDeviceKind.Input + 1;
        const AudioRole BelowRoles = AudioRole.Console - 1;
        const AudioRole AboveRoles = AudioRole.Communications + 1;
        const float Below = -0.01F;
        const float Above = 1.01F;
        var api = new FakeAudioApi();
        var target = new AudioTarget(Selection, api);

        await Assert.That(static () => AudioTarget.ForDefault(UnknownKind, AudioRole.Console)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => AudioTarget.ForDefault(AudioDeviceKind.Output, BelowRoles)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => AudioTarget.ForDefault(AudioDeviceKind.Output, AboveRoles)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => AudioTarget.ForDevice(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => AudioTarget.ForDevice(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => target.TrySetVolume(Below)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => target.TrySetVolume(Above)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => target.TrySetVolume(float.NaN)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(api.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the arguments and the results of the reads and the commands.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Commands_PassArgumentsAsync()
    {
        var volume = new AudioVolume(DeviceId, Level, true);
        var device = FakeAudioApi.CreateDevice(DeviceId);
        var api = new FakeAudioApi { Volume = volume, Devices = [device] };
        var target = new AudioTarget(Selection, api);

        await Assert.That(target.GetDevice()).IsEqualTo(device);
        await Assert.That(target.GetVolume()).IsEqualTo(volume);
        await Assert.That(target.TrySetVolume(Level)).IsTrue();
        await Assert.That(target.TrySetMuted(false)).IsTrue();
        await Assert.That(target.TryStepUp()).IsTrue();
        await Assert.That(target.TryStepDown()).IsTrue();
        api.Volume = null;
        await Assert.That(target.TrySetVolume(1F)).IsFalse();
        await Assert.That(api.Calls).IsEquivalentTo(
            [
                $"FindDevice {Selection}",
                $"ReadVolume {Selection}",
                $"ChangeVolume {Selection} {new AudioVolumeChange(Level, null, 0)}",
                $"ChangeVolume {Selection} {new AudioVolumeChange(null, false, 0)}",
                $"ChangeVolume {Selection} {new AudioVolumeChange(null, null, 1)}",
                $"ChangeVolume {Selection} {new AudioVolumeChange(null, null, -1)}",
                $"ChangeVolume {Selection} {new AudioVolumeChange(1F, null, 0)}",
            ],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the volume is published after each change, also when there is no device, and equal volumes are published once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveVolume_Changes_PublishVolumeAsync()
    {
        AudioVolume?[] expected = [new(DeviceId, Level, false), null, new(DeviceId, 1F, true)];
        var api = new FakeAudioApi { Volume = expected[0] };
        var target = new AudioTarget(Selection, api);
        var observer = new WaitingObserver<AudioVolume?>();
        using (target.ObserveVolume().Subscribe(observer))
        {
            api.VolumeEvents.Post(null);
            api.Volume = null;
            api.VolumeEvents.Post(DeviceChange);
            _ = observer.WaitForValues(Two);
            api.Volume = expected[Two];
            api.VolumeEvents.Post(null);
            _ = observer.WaitForValues(Three);
        }

        await Assert.That(api.VolumeEvents.WaitForReleases(1)).IsTrue();
        await Assert.That(observer.Values).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies the device is read again after a device change and not after a volume change, and both streams share one registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDevice_VolumeChange_IsIgnoredAsync()
    {
        var api = new FakeAudioApi { Devices = [FakeAudioApi.CreateDevice(DeviceId)], Volume = new AudioVolume(DeviceId, Level, false) };
        var target = new AudioTarget(Selection, api);
        var devices = new WaitingObserver<AudioDevice?>();
        var volumes = new WaitingObserver<AudioVolume?>();
        using (target.ObserveDevice().Subscribe(devices))
        {
            using (target.ObserveVolume().Subscribe(volumes))
            {
                api.Devices = [];
                api.Volume = new AudioVolume(DeviceId, 1F, false);
                api.VolumeEvents.Post(null);
                _ = volumes.WaitForValues(Two);
                await Assert.That(devices.Values.Length).IsEqualTo(1);
                api.VolumeEvents.Post(DeviceChange);
                await Assert.That(devices.WaitForValues(Two)[1]).IsNull();
            }
        }

        await Assert.That(api.VolumeEvents.Registrations).IsEqualTo(1);
        await Assert.That(devices.Values[0]!.Id).IsEqualTo(DeviceId);
    }

    /// <summary>Verifies every subscription reads its own meter, and a wrong interval is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePeak_ReadsMeterAsync()
    {
        var api = new FakeAudioApi { Volume = new AudioVolume(DeviceId, Level, false) };
        var target = new AudioTarget(Selection, api);
        var observer = new WaitingObserver<float?>();
        float?[] values;
        using (target.ObservePeak(TimeSpan.FromMilliseconds(1)).Subscribe(observer))
        {
            values = observer.WaitForValues(Two);
        }

        await Assert.That(values[1]).IsEqualTo(Level);
        await Assert.That(api.Calls).IsEquivalentTo([$"OpenPeakMeter {Selection}"]);
        await Assert.That(() => target.ObservePeak(TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the percentage is rounded like the one that Windows shows.</summary>
    /// <param name="level">The level.</param>
    /// <param name="percent">The expected percentage.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0F, 0)]
    [Arguments(0.125F, 13)]
    [Arguments(0.375F, 38)]
    [Arguments(0.5F, 50)]
    [Arguments(1F, 100)]
    public async Task Percent_IsRoundedAsync(float level, int percent)
    {
        var volume = new AudioVolume(DeviceId, level, false);

        await Assert.That(volume.Percent).IsEqualTo(percent);
        await Assert.That($"{volume.DeviceId} {volume.IsMuted}").IsEqualTo("device False");
    }
}
