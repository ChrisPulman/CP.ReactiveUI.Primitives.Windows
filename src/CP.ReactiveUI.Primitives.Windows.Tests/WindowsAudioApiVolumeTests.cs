// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32.Media.Audio;
using Windows.Win32.Media.Audio.Endpoints;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the volume of an audio device is read, changed and observed through COM.</summary>
public sealed class WindowsAudioApiVolumeTests
{
    /// <summary>The identifier of the first device.</summary>
    private const string FirstId = "first";

    /// <summary>The identifier of the second device.</summary>
    private const string SecondId = "second";

    /// <summary>The level of the first device.</summary>
    private const float Level = 0.25F;

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The status for a device that disappeared.</summary>
    private const int DeviceInvalidated = unchecked((int)0x88890004);

    /// <summary>Gets the default playback device.</summary>
    private static AudioSelection DefaultOutput => new(null, AudioDeviceKind.Output, AudioRole.Console);

    /// <summary>Verifies the volume is read from the device and every command reaches it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Volume_Device_IsReadAndChangedAsync()
    {
        using var volume = new AudioVolumeStub { Level = Level, IsMuted = true };
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        var api = new WindowsAudioApi(enumerator.Create);

        await Assert.That(api.ReadVolume(DefaultOutput)).IsEqualTo(new AudioVolume(FirstId, Level, true));
        await Assert.That(api.ChangeVolume(DefaultOutput, AudioVolumeChange.ToLevel(1F))).IsTrue();
        await Assert.That(api.ChangeVolume(DefaultOutput, AudioVolumeChange.ToMuted(false))).IsTrue();
        await Assert.That(api.ReadVolume(DefaultOutput)).IsEqualTo(new AudioVolume(FirstId, 1F, false));
        await Assert.That(api.ChangeVolume(DefaultOutput, AudioVolumeChange.ToMuted(false))).IsTrue();
        await Assert.That(api.ChangeVolume(DefaultOutput, AudioVolumeChange.StepUp)).IsTrue();
        await Assert.That(api.ChangeVolume(DefaultOutput, AudioVolumeChange.StepDown)).IsTrue();
        await Assert.That(volume.Steps).IsEquivalentTo([1, -1], CollectionOrdering.Matching);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a device that disappears before or while it is used is not an error.</summary>
    /// <param name="method">The method that reports the missing device.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IMMDevice.GetState))]
    [Arguments(nameof(IMMDevice.Activate))]
    [Arguments(nameof(IMMDevice.GetId))]
    [Arguments(nameof(IAudioEndpointVolume.GetMasterVolumeLevelScalar))]
    [Arguments(nameof(IAudioEndpointVolume.GetMute))]
    public async Task ReadVolume_DeviceDisappears_IsNullAsync(string method)
    {
        using var volume = new AudioVolumeStub();
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        enumerator.Devices[0].Failures[method] = DeviceInvalidated;
        volume.Failures[method] = DeviceInvalidated;

        await Assert.That(new WindowsAudioApi(enumerator.Create).ReadVolume(DefaultOutput)).IsNull();
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies commands without a device, and with one that disappears, report that nothing was changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangeVolume_NoDevice_IsFalseAsync()
    {
        using var none = new AudioEnumeratorStub();
        using var volume = new AudioVolumeStub();
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        volume.Failures[nameof(IAudioEndpointVolume.SetMasterVolumeLevelScalar)] = DeviceInvalidated;

        await Assert.That(new WindowsAudioApi(none.Create).ReadVolume(DefaultOutput)).IsNull();
        await Assert.That(new WindowsAudioApi(none.Create).ChangeVolume(DefaultOutput, AudioVolumeChange.StepUp)).IsFalse();
        await Assert.That(new WindowsAudioApi(enumerator.Create).ChangeVolume(DefaultOutput, AudioVolumeChange.ToLevel(1F))).IsFalse();
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a device that is turned off, unplugged or removed is found, but it has no volume, no level and no sessions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InactiveDevice_IsNotUsedAsync()
    {
        using var volume = new AudioVolumeStub { Level = Level };
        using var meter = new AudioMeterStub(Level);
        using var manager = new AudioSessionManagerStub(new AudioSessionStub(FirstId));
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        var device = enumerator.Devices[0];
        device.Services[IAudioMeterInformation.IID_Guid] = meter.Object;
        device.Services[IAudioSessionManager2.IID_Guid] = manager.Object;
        var selection = new AudioSelection(FirstId, default, default);
        var api = new WindowsAudioApi(enumerator.Create);
        using var sampler = api.OpenPeakMeter(selection);
        await Assert.That(sampler.Capture()).IsEqualTo(Level);

        foreach (var state in new[] { AudioDeviceStates.Disabled, AudioDeviceStates.NotPresent, AudioDeviceStates.Unplugged })
        {
            device.State = state;
            using var watcher = api.WatchVolume(selection, static _ => { });

            await Assert.That(api.FindDevice(selection)?.State).IsEqualTo(state);
            await Assert.That(api.ReadVolume(selection)).IsNull();
            await Assert.That(api.ChangeVolume(selection, AudioVolumeChange.ToLevel(1F))).IsFalse();
            await Assert.That(api.GetSessions(selection).Count).IsEqualTo(0);
            await Assert.That(api.ChangeSession(selection, FirstId, AudioVolumeChange.ToLevel(1F))).IsFalse();
            await Assert.That(sampler.Capture()).IsNull();
            await Assert.That(volume.HasCallback).IsFalse();
            await Assert.That(device.IsReleased).IsTrue();
        }

        device.State = AudioDeviceStates.Active;
        await Assert.That(sampler.Capture()).IsEqualTo(Level);
        await Assert.That(api.ReadVolume(selection)).IsEqualTo(new AudioVolume(FirstId, Level, false));
    }

    /// <summary>Verifies a selected device that is unplugged has no volume until it is plugged in again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchVolume_DeviceIsUnplugged_ContinuesWhenActiveAsync()
    {
        AudioVolume?[] expected = [new(FirstId, Level, false), null, new(FirstId, Level, false)];
        using var volume = new AudioVolumeStub { Level = Level };
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        var observer = new WaitingObserver<AudioVolume?>();
        using (new AudioTarget(new(FirstId, default, default), new WindowsAudioApi(enumerator.Create)).ObserveVolume().Subscribe(observer))
        {
            SetState(enumerator, AudioDeviceStates.Unplugged);
            _ = observer.WaitForValues(Two);
            await Assert.That(volume.HasCallback).IsFalse();
            SetState(enumerator, AudioDeviceStates.Active);
            _ = observer.WaitForValues(Three);
            await Assert.That(volume.HasCallback).IsTrue();
        }

        await Assert.That(SpinWait.SpinUntil(() => enumerator.IsReleased, TimeSpan.FromSeconds(Thirty))).IsTrue();
        await Assert.That(observer.Values).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Verifies the stream follows the volume of the device, then a second default device, and the time without a device.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchVolume_DefaultDeviceChanges_ContinuesAsync()
    {
        AudioVolume?[] expected = [null, new(FirstId, Level, false), new(FirstId, 1F, false), new(SecondId, 0F, false), null];
        using var first = new AudioVolumeStub { Level = Level };
        using var second = new AudioVolumeStub();
        using var enumerator = new AudioEnumeratorStub();
        using var firstDevice = CreateDevice(FirstId, first);
        using var secondDevice = CreateDevice(SecondId, second);
        var observer = new WaitingObserver<AudioVolume?>();
        using (new AudioTarget(DefaultOutput, new WindowsAudioApi(enumerator.Create)).ObserveVolume().Subscribe(observer))
        {
            SetDefault(enumerator, firstDevice);
            _ = observer.WaitForValues(Two);
            first.ChangeLevel(1F);
            _ = observer.WaitForValues(Three);
            SetDefault(enumerator, secondDevice);
            _ = observer.WaitForValues(Four);
            await Assert.That(first.HasCallback).IsFalse();
            await Assert.That(second.HasCallback).IsTrue();
            SetDefault(enumerator, null);
            _ = observer.WaitForValues(Five);
            await Assert.That(second.HasCallback).IsFalse();
        }

        await Assert.That(SpinWait.SpinUntil(() => enumerator.IsReleased, TimeSpan.FromSeconds(Thirty))).IsTrue();
        await Assert.That(firstDevice.IsReleased).IsTrue();
        await Assert.That(secondDevice.IsReleased).IsTrue();
        await Assert.That(enumerator.HasCallback).IsFalse();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Values).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Verifies the registration with a present device ends with the source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchVolume_Dispose_EndsRegistrationsAsync()
    {
        using var volume = new AudioVolumeStub();
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        List<AudioDeviceChange?> changes = [];

        using (var source = new WindowsAudioApi(enumerator.Create).WatchVolume(DefaultOutput, changes.Add))
        {
            source.Prepare(null);
            volume.ChangeLevel(1F);
            await Assert.That(volume.HasCallback).IsTrue();
        }

        await Assert.That(volume.HasCallback).IsFalse();
        await Assert.That(enumerator.HasCallback).IsFalse();
        await Assert.That(enumerator.IsReleased).IsTrue();
        await Assert.That(changes).IsEquivalentTo([(AudioDeviceChange?)null]);
    }

    /// <summary>Verifies a device that disappears during the registration is waited for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchVolume_DeviceDisappears_WaitsForDeviceAsync()
    {
        using var volume = new AudioVolumeStub();
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        volume.Failures[nameof(IAudioEndpointVolume.RegisterControlChangeNotify)] = DeviceInvalidated;

        using (new WindowsAudioApi(enumerator.Create).WatchVolume(DefaultOutput, static _ => { }))
        {
            await Assert.That(enumerator.HasCallback).IsTrue();
            await Assert.That(enumerator.Devices[0].IsReleased).IsTrue();
        }

        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a rejected volume registration ends the device registration too, and is reported with the Windows error.</summary>
    /// <param name="method">The method that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IMMDevice.GetState))]
    [Arguments(nameof(IMMDevice.Activate))]
    [Arguments(nameof(IAudioEndpointVolume.RegisterControlChangeNotify))]
    public async Task WatchVolume_Fails_ThrowsAsync(string method)
    {
        using var volume = new AudioVolumeStub();
        using var enumerator = new AudioEnumeratorStub(CreateDevice(FirstId, volume));
        enumerator.Devices[0].Failures[method] = AccessDenied;
        volume.Failures[method] = AccessDenied;
        var api = new WindowsAudioApi(enumerator.Create);

        var error = await Assert.That(() => api.WatchVolume(DefaultOutput, static _ => { })).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(enumerator.HasCallback).IsFalse();
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Creates a device with a volume.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="volume">The volume.</param>
    /// <returns>The device.</returns>
    private static AudioEndpointStub CreateDevice(string id, AudioVolumeStub volume)
    {
        var device = new AudioEndpointStub(id);
        device.Services[IAudioEndpointVolume.IID_Guid] = volume.Object;
        return device;
    }

    /// <summary>Changes the state of the first device and reports it as Windows does.</summary>
    /// <param name="enumerator">The device enumerator.</param>
    /// <param name="state">The new state.</param>
    private static unsafe void SetState(AudioEnumeratorStub enumerator, AudioDeviceStates state)
    {
        enumerator.Devices[0].State = state;
        enumerator.Notify(callback =>
        {
            fixed (char* id = FirstId.AsSpan())
            {
                ((IMMNotificationClient*)callback)->OnDeviceStateChanged(id, (DEVICE_STATE)state);
            }
        });
    }

    /// <summary>Selects another default device and reports it as Windows does.</summary>
    /// <param name="enumerator">The device enumerator.</param>
    /// <param name="device">The new default device, or null for none.</param>
    private static unsafe void SetDefault(AudioEnumeratorStub enumerator, AudioEndpointStub? device)
    {
        enumerator.Devices.Clear();
        if (device is not null)
        {
            enumerator.Devices.Add(device);
        }

        enumerator.Notify(static callback => ((IMMNotificationClient*)callback)->OnDefaultDeviceChanged(EDataFlow.eRender, ERole.eConsole, null));
    }
}
