// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the notifications for audio devices, which Windows sends through a COM callback.</summary>
public sealed class AudioDeviceWatcherTests
{
    /// <summary>The identifier of the device.</summary>
    private const string DeviceId = "device";

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>Verifies every notification of Windows reaches the observers with its arguments, and the callback is removed at the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_NativeCallback_ReportsEveryNotificationAsync()
    {
        const int ExpectedChanges = 8;
        using var enumerator = new AudioEnumeratorStub();
        var observer = new WaitingObserver<AudioDeviceChange>();
        using (new AudioDeviceDirectory(new WindowsAudioApi(enumerator.Create)).Changes.Subscribe(observer))
        {
            enumerator.Notify(SendEveryNotification);
            _ = observer.WaitForValues(ExpectedChanges);
        }

        await Assert.That(SpinWait.SpinUntil(() => enumerator.IsReleased, TimeSpan.FromSeconds(Thirty))).IsTrue();
        await Assert.That(enumerator.HasCallback).IsFalse();
        await Assert.That(observer.Error).IsNull();
        AudioDeviceChange[] expected =
        [
            new(AudioDeviceChangeKind.StateChanged, DeviceId, AudioDeviceStates.Unplugged, null, null),
            new(AudioDeviceChangeKind.Added, DeviceId, null, null, null),
            new(AudioDeviceChangeKind.Removed, DeviceId, null, null, null),
            new(AudioDeviceChangeKind.DefaultChanged, DeviceId, null, AudioDeviceKind.Input, AudioRole.Communications),
            new(AudioDeviceChangeKind.DefaultChanged, null, null, AudioDeviceKind.Output, AudioRole.Multimedia),
            new(AudioDeviceChangeKind.Renamed, DeviceId, null, null, null),
            new(AudioDeviceChangeKind.Renamed, DeviceId, null, null, null),
            new(AudioDeviceChangeKind.Renamed, DeviceId, null, null, null),
        ];
        await Assert.That(observer.Values).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Verifies a rejected registration is reported with the Windows error, and nothing stays referenced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WatchDevices_RegistrationFails_ThrowsAsync()
    {
        using var enumerator = new AudioEnumeratorStub();
        enumerator.Failures[nameof(IMMDeviceEnumerator.RegisterEndpointNotificationCallback)] = AccessDenied;

        var error = await Assert.That(() => new WindowsAudioApi(enumerator.Create).WatchDevices(static _ => { })).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Calls all methods of the callback as Windows does. The properties without a name are not reported.</summary>
    /// <param name="callback">The registered callback.</param>
    private static unsafe void SendEveryNotification(IntPtr callback)
    {
        var client = (IMMNotificationClient*)callback;
        var sameSetOtherNumber = new PROPERTYKEY { fmtid = PInvoke.PKEY_Device_FriendlyName.fmtid, pid = 0 };
        var otherSetSameNumber = new PROPERTYKEY { fmtid = Guid.Empty, pid = PInvoke.PKEY_Device_DeviceDesc.pid };
        fixed (char* id = DeviceId.AsSpan())
        {
            client->OnDeviceStateChanged(id, DEVICE_STATE.DEVICE_STATE_UNPLUGGED);
            client->OnDeviceAdded(id);
            client->OnDeviceRemoved(id);
            client->OnDefaultDeviceChanged(EDataFlow.eCapture, ERole.eCommunications, id);
            client->OnDefaultDeviceChanged(EDataFlow.eRender, ERole.eMultimedia, default(PCWSTR));
            client->OnPropertyValueChanged(id, sameSetOtherNumber);
            client->OnPropertyValueChanged(id, otherSetSameNumber);
            client->OnPropertyValueChanged(id, PInvoke.PKEY_Device_FriendlyName);
            client->OnPropertyValueChanged(id, PInvoke.PKEY_Device_DeviceDesc);
            client->OnPropertyValueChanged(id, PInvoke.PKEY_DeviceInterface_FriendlyName);
        }
    }
}
