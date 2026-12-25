// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32;
using Windows.Win32.Media.Audio;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the audio devices are read through COM.</summary>
public sealed class WindowsAudioApiDeviceTests
{
    /// <summary>The identifier of the first device.</summary>
    private const string FirstId = "first";

    /// <summary>The identifier of the second device.</summary>
    private const string SecondId = "second";

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The status for a value that Windows does not accept.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>The status for a device that disappeared.</summary>
    private const int DeviceInvalidated = unchecked((int)0x88890004);

    /// <summary>The status for a stopped audio service.</summary>
    private const int ServiceNotRunning = unchecked((int)0x88890010);

    /// <summary>The status for a missing interface.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>Gets the default playback device. A field with a structure of the library would load the library before the coverage tool prepares it.</summary>
    private static AudioSelection DefaultOutput => new(null, AudioDeviceKind.Output, AudioRole.Console);

    /// <summary>Verifies the real device enumerator answers for the default device, or reports a Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindDevice_ThisComputer_AnswersAsync()
    {
        var (device, error) = HardwareCall.Try(static () => WindowsAudioApi.Instance.FindDevice(DefaultOutput));

        await Assert.That(device is null || error is null).IsTrue();
        await Assert.That(device?.Kind ?? AudioDeviceKind.Output).IsEqualTo(AudioDeviceKind.Output);
    }

    /// <summary>Verifies every property of the devices, the request, and that all references are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetDevices_TwoDevices_ReadsPropertiesAsync()
    {
        using var enumerator = new AudioEnumeratorStub(CreateSpeakers(), new(SecondId) { Kind = AudioDeviceKind.Input, State = AudioDeviceStates.Unplugged });
        var api = new WindowsAudioApi(enumerator.Create);

        var devices = api.GetDevices(null, AudioDeviceStates.All);
        _ = api.GetDevices(AudioDeviceKind.Input, AudioDeviceStates.Active);

        await Assert.That(devices).IsEquivalentTo(
            [
                new AudioDevice(FirstId, "Speakers (Card)", "Speakers", "Card", AudioDeviceKind.Output, AudioDeviceStates.Active, AudioFormFactor.Headset),
                new AudioDevice(SecondId, string.Empty, string.Empty, string.Empty, AudioDeviceKind.Input, AudioDeviceStates.Unplugged, AudioFormFactor.Unknown),
            ],
            CollectionOrdering.Matching);
        await Assert.That(enumerator.Requests).IsEquivalentTo(["eAll All", "eCapture Active"], CollectionOrdering.Matching);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a stopped audio service means that there are no devices.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetDevices_ServiceStopped_IsEmptyAsync()
    {
        using var enumerator = new AudioEnumeratorStub(new AudioEndpointStub(FirstId));
        enumerator.Failures[nameof(IMMDeviceEnumerator.EnumAudioEndpoints)] = ServiceNotRunning;

        await Assert.That(new WindowsAudioApi(enumerator.Create).GetDevices(null, AudioDeviceStates.All).Count).IsEqualTo(0);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies other failures of the list are reported with the Windows error, and all references are released.</summary>
    /// <param name="method">The method that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IMMDeviceEnumerator.EnumAudioEndpoints))]
    [Arguments(nameof(IMMDeviceCollection.GetCount))]
    [Arguments(nameof(IMMDeviceCollection.Item))]
    public async Task GetDevices_ListFails_ThrowsAsync(string method)
    {
        using var enumerator = new AudioEnumeratorStub(new AudioEndpointStub(FirstId));
        enumerator.Failures[method] = AccessDenied;

        var error = await Assert.That(() => new WindowsAudioApi(enumerator.Create).GetDevices(null, AudioDeviceStates.All)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a device that disappears while it is read is left out, and the others stay in the list.</summary>
    /// <param name="method">The method that reports the missing device.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IMMDevice.GetState))]
    [Arguments(nameof(IMMEndpoint.GetDataFlow))]
    [Arguments(nameof(IMMDevice.OpenPropertyStore))]
    [Arguments(nameof(IMMDevice.GetId))]
    public async Task GetDevices_DeviceDisappears_IsLeftOutAsync(string method)
    {
        var missing = new AudioEndpointStub(FirstId);
        missing.Failures[method] = DeviceInvalidated;
        using var enumerator = new AudioEnumeratorStub(missing, new(SecondId));

        var devices = new WindowsAudioApi(enumerator.Create).GetDevices(null, AudioDeviceStates.All);

        await Assert.That(devices.Count).IsEqualTo(1);
        await Assert.That(devices[0].Id).IsEqualTo(SecondId);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a list that no longer has its device returns the devices that it has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetDevices_ItemDisappears_IsLeftOutAsync()
    {
        using var enumerator = new AudioEnumeratorStub(new AudioEndpointStub(FirstId));
        enumerator.Failures[nameof(IMMDeviceCollection.Item)] = DeviceInvalidated;

        await Assert.That(new WindowsAudioApi(enumerator.Create).GetDevices(null, AudioDeviceStates.All).Count).IsEqualTo(0);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies values of an unexpected type, without memory or with an unknown number are replaced, and a failed read too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindDevice_UnusableProperties_AreReplacedAsync()
    {
        const uint UnknownForm = 11;
        using var enumerator = new AudioEnumeratorStub(
            new AudioEndpointStub(FirstId)
                .With(PInvoke.PKEY_Device_FriendlyName, null)
                .With(PInvoke.PKEY_Device_DeviceDesc, UnknownForm)
                .With(PInvoke.PKEY_AudioEndpoint_FormFactor, UnknownForm));
        var api = new WindowsAudioApi(enumerator.Create);
        var unknown = api.FindDevice(DefaultOutput);
        _ = enumerator.Devices[0].With(PInvoke.PKEY_AudioEndpoint_FormFactor, "text");
        var text = api.FindDevice(DefaultOutput);
        enumerator.Devices[0].Failures[nameof(IPropertyStore.GetValue)] = DeviceInvalidated;
        var failed = api.FindDevice(DefaultOutput);

        await Assert.That(unknown!.Name + unknown.Description + unknown.AdapterName).IsEqualTo(string.Empty);
        await Assert.That(unknown.FormFactor).IsEqualTo(AudioFormFactor.Unknown);
        await Assert.That(text).IsEqualTo(unknown);
        await Assert.That(failed).IsEqualTo(unknown);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies the default device and a device with an identifier are found, and unknown identifiers are not an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindDevice_Selections_AreResolvedAsync()
    {
        using var enumerator = new AudioEnumeratorStub(new AudioEndpointStub(FirstId), new AudioEndpointStub(SecondId));
        var api = new WindowsAudioApi(enumerator.Create);

        await Assert.That(api.FindDevice(new(null, AudioDeviceKind.Input, AudioRole.Communications))?.Id).IsEqualTo(FirstId);
        await Assert.That(api.FindDevice(new(SecondId, default, default))?.Id).IsEqualTo(SecondId);
        await Assert.That(api.FindDevice(new("third", default, default))).IsNull();
        enumerator.Failures[nameof(IMMDeviceEnumerator.GetDevice)] = InvalidArgument;
        await Assert.That(api.FindDevice(new(SecondId, default, default))).IsNull();
        await Assert.That(enumerator.Requests).IsEquivalentTo(["eCapture eCommunications", SecondId, "third", SecondId], CollectionOrdering.Matching);
        await Assert.That(enumerator.IsReleased).IsTrue();
    }

    /// <summary>Verifies a denied access and an object without the endpoint interface are reported, and all references are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindDevice_Fails_ThrowsAsync()
    {
        using var denied = new AudioEnumeratorStub(new AudioEndpointStub(FirstId));
        denied.Failures[nameof(IMMDeviceEnumerator.GetDefaultAudioEndpoint)] = AccessDenied;
        using var incomplete = new AudioEnumeratorStub(new AudioEndpointStub(FirstId, hasEndpoint: false));

        var deniedError = await Assert.That(() => new WindowsAudioApi(denied.Create).FindDevice(DefaultOutput)).ThrowsExactly<NativeWin32Exception>();
        var incompleteError = await Assert.That(() => new WindowsAudioApi(incomplete.Create).FindDevice(DefaultOutput)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(deniedError!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(incompleteError!.NativeErrorCode).IsEqualTo(NoInterface);
        await Assert.That(denied.IsReleased).IsTrue();
        await Assert.That(incomplete.IsReleased).IsTrue();
    }

    /// <summary>Verifies the public values are those of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enumerations_HaveNativeValuesAsync()
    {
        EDataFlow[] flows = [EDataFlow.eRender, EDataFlow.eCapture];
        ERole[] roles = [ERole.eConsole, ERole.eMultimedia, ERole.eCommunications];
        DEVICE_STATE[] states =
        [
            DEVICE_STATE.DEVICE_STATE_ACTIVE, DEVICE_STATE.DEVICE_STATE_DISABLED, DEVICE_STATE.DEVICE_STATE_NOTPRESENT, DEVICE_STATE.DEVICE_STATE_UNPLUGGED,
        ];

        await Assert.That(Array.ConvertAll(flows, static flow => (AudioDeviceKind)flow))
            .IsEquivalentTo([AudioDeviceKind.Output, AudioDeviceKind.Input], CollectionOrdering.Matching);
        await Assert.That(Array.ConvertAll(roles, static role => (AudioRole)role))
            .IsEquivalentTo([AudioRole.Console, AudioRole.Multimedia, AudioRole.Communications], CollectionOrdering.Matching);
        await Assert.That(Array.ConvertAll(states, static state => (AudioDeviceStates)state))
            .IsEquivalentTo([AudioDeviceStates.Active, AudioDeviceStates.Disabled, AudioDeviceStates.NotPresent, AudioDeviceStates.Unplugged], CollectionOrdering.Matching);
    }

    /// <summary>Creates a device with all properties.</summary>
    /// <returns>The device.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static AudioEndpointStub CreateSpeakers() => new AudioEndpointStub(FirstId)
        .With(PInvoke.PKEY_Device_FriendlyName, "Speakers (Card)")
        .With(PInvoke.PKEY_Device_DeviceDesc, "Speakers")
        .With(PInvoke.PKEY_DeviceInterface_FriendlyName, "Card")
        .With(PInvoke.PKEY_AudioEndpoint_FormFactor, (uint)AudioFormFactor.Headset);
}
