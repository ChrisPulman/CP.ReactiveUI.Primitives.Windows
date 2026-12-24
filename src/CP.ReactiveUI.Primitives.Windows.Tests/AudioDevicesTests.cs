// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the list of audio devices and its changes.</summary>
public sealed class AudioDevicesTests
{
    /// <summary>The identifier of a device.</summary>
    private const string DeviceId = "{0.0.0.00000000}.{device}";

    /// <summary>An identifier that no computer has.</summary>
    private const string UnknownId = "{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}";

    /// <summary>Gets the change that every test of a stream reports. A field with a structure of the library would load the library before the coverage tool prepares it.</summary>
    private static AudioDeviceChange Change => new(AudioDeviceChangeKind.StateChanged, DeviceId, AudioDeviceStates.Unplugged, null, null);

    /// <summary>Verifies the devices of this computer have an identifier, a name and the requested state. A computer without audio has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetDevices_ThisComputer_ReadsEveryDeviceAsync()
    {
        var (all, error) = HardwareCall.Try(static () => AudioDevices.GetDevices());
        var (outputs, _) = HardwareCall.Try(static () => AudioDevices.GetDevices(AudioDeviceKind.Output));
        var (known, _) = HardwareCall.Try(static () => AudioDevices.GetDevices(AudioDeviceKind.Input, AudioDeviceStates.All));

        await Assert.That((all is null) == (error is not null)).IsTrue();
        AudioDevice[] active = [.. all ?? []];
        AudioDevice[] played = [.. outputs ?? []];
        AudioDevice[] recorded = [.. known ?? []];
        foreach (var device in (AudioDevice[])[.. active, .. played, .. recorded])
        {
            await Assert.That(device.Id).IsNotEmpty();
            await Assert.That(AudioDevices.Find(device.Id)).IsEqualTo(device);
        }

        await Assert.That(Array.TrueForAll(active, static device => device.State == AudioDeviceStates.Active)).IsTrue();
        await Assert.That(Array.TrueForAll(played, static device => device.Kind == AudioDeviceKind.Output)).IsTrue();
        await Assert.That(Array.TrueForAll(recorded, static device => device.Kind == AudioDeviceKind.Input)).IsTrue();
    }

    /// <summary>Verifies an identifier that Windows does not know, or that has not the form of one, finds no device.</summary>
    /// <param name="deviceId">The identifier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(UnknownId)]
    [Arguments("not an identifier")]
    public async Task Find_UnknownDevice_IsNullAsync(string deviceId)
    {
        var (device, _) = HardwareCall.Try(() => AudioDevices.Find(deviceId));

        await Assert.That(device).IsNull();
    }

    /// <summary>Verifies Windows accepts a registration for changes, which has no first value, or the stream fails with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_ThisComputer_RegistersOrFailsAsync()
    {
        var observer = new WaitingObserver<AudioDeviceChange>();
        AudioDevices.ObserveChanges().Subscribe(observer).Dispose();

        await Assert.That(observer.Values.Length).IsEqualTo(0);
        await Assert.That(observer.Error is null or NativeWin32Exception).IsTrue();
    }

    /// <summary>Verifies the lists start with the current devices, or the stream fails with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDevices_ThisComputer_StartsWithCurrentListAsync()
    {
        var all = new WaitingObserver<IReadOnlyList<AudioDevice>>();
        var inputs = new WaitingObserver<IReadOnlyList<AudioDevice>>();
        using (AudioDevices.ObserveDevices().Subscribe(all))
        {
            using (AudioDevices.ObserveDevices(AudioDeviceKind.Input).Subscribe(inputs))
            {
                await Assert.That(all.Values.Length == 1 || all.WaitForError() is NativeWin32Exception).IsTrue();
                await Assert.That(inputs.Values.Length == 1 || inputs.WaitForError() is NativeWin32Exception).IsTrue();
            }
        }
    }

    /// <summary>Verifies the arguments of each read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Directory_Reads_PassArgumentsAsync()
    {
        var device = FakeAudioApi.CreateDevice(DeviceId);
        var api = new FakeAudioApi { Devices = [device] };
        var directory = new AudioDeviceDirectory(api);

        await Assert.That(directory.GetDevices()).IsEquivalentTo([device]);
        await Assert.That(directory.GetDevices(AudioDeviceKind.Input, AudioDeviceStates.All)).IsEquivalentTo([device]);
        await Assert.That(directory.Find(DeviceId)).IsEqualTo(device);
        await Assert.That(api.Calls).IsEquivalentTo(
            [
                "GetDevices  Active",
                "GetDevices Input All",
                $"FindDevice {new AudioSelection(DeviceId, default, default)}",
            ],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies wrong directions, states and identifiers are refused before Windows is asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Directory_WrongArguments_ThrowAsync()
    {
        const AudioDeviceKind Below = AudioDeviceKind.Output - 1;
        const AudioDeviceKind Above = AudioDeviceKind.Input + 1;
        var api = new FakeAudioApi();
        var directory = new AudioDeviceDirectory(api);

        await Assert.That(() => directory.GetDevices(Below, AudioDeviceStates.Active)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => directory.GetDevices(Above, AudioDeviceStates.Active)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => directory.GetDevices(AudioDeviceKind.Output, AudioDeviceStates.None)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => directory.GetDevices(AudioDeviceKind.Output, AudioDeviceStates.All + 1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => directory.ObserveDevices(Above)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => directory.Find(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => directory.Find(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(api.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the list is read again after each change and published when it differs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Directory_Changes_PublishNewListsAsync()
    {
        var api = new FakeAudioApi();
        var directory = new AudioDeviceDirectory(api);
        var lists = new WaitingObserver<IReadOnlyList<AudioDevice>>();
        var changes = new WaitingObserver<AudioDeviceChange>();
        using (directory.ObserveDevices(AudioDeviceKind.Output).Subscribe(lists))
        {
            await Assert.That(lists.Values.Length).IsEqualTo(1);
            using (directory.Changes.Subscribe(changes))
            {
                api.DeviceEvents.Post(Change);
                await Assert.That(changes.WaitForValues(1)).IsEquivalentTo([Change]);
                api.Devices = [FakeAudioApi.CreateDevice(DeviceId)];
                api.DeviceEvents.Post(Change);
                await Assert.That(lists.WaitForValues(Two).Length).IsEqualTo(Two);
            }

            await Assert.That(api.DeviceEvents.Registrations).IsEqualTo(1);
        }

        await Assert.That(api.DeviceEvents.WaitForReleases(1)).IsTrue();
        await Assert.That(lists.Values[0].Count).IsEqualTo(0);
        await Assert.That(lists.Values[1].Count).IsEqualTo(1);
        await Assert.That(api.Calls).Contains("GetDevices Output Active");
    }

    /// <summary>Verifies a failed registration is an error of the stream, and the next subscription registers again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Directory_RegistrationFails_ReportsErrorAsync()
    {
        var failure = new NativeWin32Exception(Five);
        var api = new FakeAudioApi();
        api.DeviceEvents.Failure = failure;
        var directory = new AudioDeviceDirectory(api);
        var failed = new WaitingObserver<IReadOnlyList<AudioDevice>>();
        using (directory.ObserveDevices().Subscribe(failed))
        {
            await Assert.That(failed.WaitForError()).IsSameReferenceAs(failure);
        }

        api.DeviceEvents.Failure = null;
        var observer = new WaitingObserver<IReadOnlyList<AudioDevice>>();
        using (directory.ObserveDevices().Subscribe(observer))
        {
            await Assert.That(observer.Values.Length).IsEqualTo(1);
            await Assert.That(observer.Error).IsNull();
        }

        await Assert.That(api.DeviceEvents.Registrations).IsEqualTo(Two);
    }

    /// <summary>Verifies the values describe the device and the change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Values_ExposeTheirPartsAsync()
    {
        var device = FakeAudioApi.CreateDevice(DeviceId);
        var change = new AudioDeviceChange(AudioDeviceChangeKind.DefaultChanged, null, null, AudioDeviceKind.Input, AudioRole.Communications);

        await Assert.That($"{device.Id} {device.Name} {device.Description} {device.AdapterName} {device.Kind} {device.State} {device.FormFactor}")
            .IsEqualTo($"{DeviceId} Speakers (Card) Speakers Card Output Active Speakers");
        await Assert.That($"{change.Kind} {change.DeviceId} {change.State} {change.DefaultKind} {change.DefaultRole}")
            .IsEqualTo("DefaultChanged   Input Communications");
        await Assert.That(Change.State).IsEqualTo(AudioDeviceStates.Unplugged);
    }
}
