// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32.Media.Audio;
#if REACTIVE_TEST_SHIM
using AudioSessionState = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.AudioSessionState;
#else
using AudioSessionState = CP.ReactiveUI.Primitives.Windows.Desktop.Media.AudioSessionState;
#endif
using NativeSessionState = Windows.Win32.Media.Audio.AudioSessionState;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the sound of single applications.</summary>
public sealed class AudioSessionTests
{
    /// <summary>The identifier of the device.</summary>
    private const string DeviceId = "device";

    /// <summary>The identifier of the first session.</summary>
    private const string FirstId = "first";

    /// <summary>The identifier of the second session.</summary>
    private const string SecondId = "second";

    /// <summary>The level of the sessions.</summary>
    private const float Level = 0.25F;

    /// <summary>The status for a denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The status for a device or a session that disappeared.</summary>
    private const int DeviceInvalidated = unchecked((int)0x88890004);

    /// <summary>Gets the default playback device.</summary>
    private static AudioSelection DefaultOutput => new(null, AudioDeviceKind.Output, AudioRole.Console);

    /// <summary>Verifies the sessions of this computer can be read, and a session that does not exist is not changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSessions_ThisComputer_AreReadAsync()
    {
        const string UnknownId = "unknown session";
        var (sessions, error) = HardwareCall.Try(AudioTarget.DefaultOutput.GetSessions);

        await Assert.That(sessions is null).IsEqualTo(error is not null);
        await Assert.That(Array.TrueForAll<AudioSession>([.. sessions ?? []], static session => session.Id.Length > 0 && session.DeviceId.Length > 0)).IsTrue();
        await Assert.That(HardwareCall.Try(static () => AudioTarget.DefaultOutput.TrySetSessionVolume(UnknownId, Level)).Value).IsFalse();
        await Assert.That(HardwareCall.Try(static () => AudioTarget.DefaultOutput.TrySetSessionMuted(UnknownId, true)).Value).IsFalse();
    }

    /// <summary>Verifies every property of the sessions, and that all references are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSessions_TwoSessions_ReadsPropertiesAsync()
    {
        using var manager = new AudioSessionManagerStub(
            new AudioSessionStub(FirstId) { ProcessId = Thirty, Level = Level, IsMuted = true },
            new AudioSessionStub(SecondId) { Name = "Sounds", IsSystemSounds = true });
        using var enumerator = CreateEnumerator(manager);

        var sessions = new WindowsAudioApi(enumerator.Create).GetSessions(DefaultOutput);

        await Assert.That(sessions).IsEquivalentTo(
            [
                new AudioSession(FirstId, DeviceId, Thirty, string.Empty, AudioSessionState.Active, Level, true, false),
                new AudioSession(SecondId, DeviceId, 0, "Sounds", AudioSessionState.Active, 0F, false, true),
            ],
            CollectionOrdering.Matching);
        await Assert.That(enumerator.IsReleased).IsTrue();
        await Assert.That(manager.IsReleased).IsTrue();
    }

    /// <summary>Verifies a session that ends while it is read is left out, and the other one stays in the list.</summary>
    /// <param name="method">The method that reports the missing session.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IAudioSessionEnumerator.GetSession))]
    [Arguments(nameof(IAudioSessionControl2.GetState))]
    [Arguments(nameof(IAudioSessionControl2.GetProcessId))]
    [Arguments(nameof(ISimpleAudioVolume.GetMasterVolume))]
    [Arguments(nameof(ISimpleAudioVolume.GetMute))]
    [Arguments(nameof(IAudioSessionControl2.GetSessionInstanceIdentifier))]
    [Arguments(nameof(IAudioSessionControl2.GetDisplayName))]
    public async Task GetSessions_SessionEnds_IsLeftOutAsync(string method)
    {
        var ended = new AudioSessionStub(FirstId);
        ended.Failures[method] = DeviceInvalidated;
        using var manager = new AudioSessionManagerStub(ended, new(SecondId));
        manager.Failures[method] = DeviceInvalidated;
        using var enumerator = CreateEnumerator(manager);
        var api = new WindowsAudioApi(enumerator.Create);

        var sessions = api.GetSessions(DefaultOutput);

        await Assert.That(sessions.Count).IsEqualTo(1);
        await Assert.That(sessions[0].Id).IsEqualTo(SecondId);
        await Assert.That(api.ChangeSession(DefaultOutput, SecondId, AudioVolumeChange.ToMuted(true))).IsTrue();
        await Assert.That(enumerator.IsReleased).IsTrue();
        await Assert.That(manager.IsReleased).IsTrue();
    }

    /// <summary>Verifies there are no sessions without a device, and with one that disappears.</summary>
    /// <param name="method">The method that reports the missing device.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IMMDevice.Activate))]
    [Arguments(nameof(IMMDevice.GetId))]
    [Arguments(nameof(IAudioSessionManager2.GetSessionEnumerator))]
    [Arguments(nameof(IAudioSessionEnumerator.GetCount))]
    public async Task GetSessions_DeviceDisappears_IsEmptyAsync(string method)
    {
        using var manager = new AudioSessionManagerStub(new AudioSessionStub(FirstId));
        manager.Failures[method] = DeviceInvalidated;
        using var enumerator = CreateEnumerator(manager);
        enumerator.Devices[0].Failures[method] = DeviceInvalidated;
        using var none = new AudioEnumeratorStub();

        await Assert.That(new WindowsAudioApi(enumerator.Create).GetSessions(DefaultOutput).Count).IsEqualTo(0);
        await Assert.That(new WindowsAudioApi(none.Create).GetSessions(DefaultOutput).Count).IsEqualTo(0);
        await Assert.That(new WindowsAudioApi(none.Create).ChangeSession(DefaultOutput, FirstId, AudioVolumeChange.ToMuted(true))).IsFalse();
        await Assert.That(enumerator.IsReleased).IsTrue();
        await Assert.That(manager.IsReleased).IsTrue();
    }

    /// <summary>Verifies a failure is reported with the Windows error, and all references are released.</summary>
    /// <param name="method">The method that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(IAudioSessionManager2.GetSessionEnumerator))]
    [Arguments(nameof(IAudioSessionEnumerator.GetCount))]
    [Arguments(nameof(IAudioSessionEnumerator.GetSession))]
    public async Task GetSessions_Fails_ThrowsAsync(string method)
    {
        using var manager = new AudioSessionManagerStub(new AudioSessionStub(FirstId));
        manager.Failures[method] = AccessDenied;
        using var enumerator = CreateEnumerator(manager);
        var api = new WindowsAudioApi(enumerator.Create);

        var error = await Assert.That(() => api.GetSessions(DefaultOutput)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(() => api.ChangeSession(DefaultOutput, FirstId, AudioVolumeChange.ToMuted(true))).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(enumerator.IsReleased).IsTrue();
        await Assert.That(manager.IsReleased).IsTrue();
    }

    /// <summary>Verifies only the session with the identifier is changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangeSession_ChangesOneSessionAsync()
    {
        using var manager = new AudioSessionManagerStub(new(FirstId), new(SecondId));
        using var enumerator = CreateEnumerator(manager);
        var api = new WindowsAudioApi(enumerator.Create);

        await Assert.That(api.ChangeSession(DefaultOutput, SecondId, AudioVolumeChange.ToLevel(Level))).IsTrue();
        await Assert.That(api.ChangeSession(DefaultOutput, SecondId, AudioVolumeChange.ToMuted(true))).IsTrue();
        await Assert.That($"{manager.Sessions[0].Level} {manager.Sessions[0].IsMuted}").IsEqualTo("0 False");
        await Assert.That(manager.Sessions[1].Level).IsEqualTo(Level);
        await Assert.That(manager.Sessions[1].IsMuted).IsTrue();
        await Assert.That(api.ChangeSession(DefaultOutput, SecondId, AudioVolumeChange.ToMuted(false))).IsTrue();
        await Assert.That(manager.Sessions[1].IsMuted).IsFalse();
        await Assert.That(api.ChangeSession(DefaultOutput, "third", AudioVolumeChange.ToMuted(true))).IsFalse();
        manager.Sessions[0].Failures[nameof(ISimpleAudioVolume.SetMasterVolume)] = DeviceInvalidated;
        await Assert.That(api.ChangeSession(DefaultOutput, FirstId, AudioVolumeChange.ToLevel(1F))).IsFalse();
        await Assert.That(enumerator.IsReleased).IsTrue();
        await Assert.That(manager.IsReleased).IsTrue();
    }

    /// <summary>Verifies the arguments of the public commands and their checks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TrySetSession_ChecksAndPassesArgumentsAsync()
    {
        var api = new FakeAudioApi { Sessions = [Create(FirstId, false)] };
        var target = new AudioTarget(DefaultOutput, api);

        await Assert.That(target.TrySetSessionVolume(FirstId, Level)).IsTrue();
        await Assert.That(target.TrySetSessionMuted(SecondId, true)).IsFalse();
        await Assert.That(() => target.TrySetSessionVolume(string.Empty, Level)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => target.TrySetSessionVolume(FirstId, Two)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => target.TrySetSessionMuted(null!, true)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(api.Calls).IsEquivalentTo(
            [
                $"ChangeSession {DefaultOutput} {FirstId} {AudioVolumeChange.ToLevel(Level)}",
                $"ChangeSession {DefaultOutput} {SecondId} {AudioVolumeChange.ToMuted(true)}",
            ],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the sessions are published when they differ from the last ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveSessions_Changes_PublishNewListsAsync()
    {
        var api = new FakeAudioApi { Sessions = [Create(FirstId, false)] };
        var target = new AudioTarget(DefaultOutput, api);
        var observer = new WaitingObserver<IReadOnlyList<AudioSession>>();
        using (target.ObserveSessions(TimeSpan.FromMilliseconds(1)).Subscribe(observer))
        {
            _ = observer.WaitForValues(1);
            var reads = api.SessionReads;
            await Assert.That(SpinWait.SpinUntil(() => api.SessionReads > reads + 1, TimeSpan.FromSeconds(Thirty))).IsTrue();
            await Assert.That(observer.Values.Length).IsEqualTo(1);
            api.Sessions = [Create(FirstId, true)];
            _ = observer.WaitForValues(Two);
        }

        await Assert.That(observer.Values[1][0].IsMuted).IsTrue();
        await Assert.That(() => target.ObserveSessions(TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the public states are those of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task State_HasNativeValuesAsync()
    {
        NativeSessionState[] states = [NativeSessionState.AudioSessionStateInactive, NativeSessionState.AudioSessionStateActive, NativeSessionState.AudioSessionStateExpired];

        await Assert.That(Array.ConvertAll(states, static state => (AudioSessionState)state))
            .IsEquivalentTo([AudioSessionState.Inactive, AudioSessionState.Active, AudioSessionState.Expired], CollectionOrdering.Matching);
    }

    /// <summary>Creates a session.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="isMuted">Whether the session is muted.</param>
    /// <returns>The session.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static AudioSession Create(string id, bool isMuted) => new(id, DeviceId, 1, string.Empty, AudioSessionState.Active, Level, isMuted, false);

    /// <summary>Creates the native enumerator with one device.</summary>
    /// <param name="manager">The session manager of the device.</param>
    /// <returns>The enumerator.</returns>
    private static AudioEnumeratorStub CreateEnumerator(AudioSessionManagerStub manager)
    {
        var device = new AudioEndpointStub(DeviceId);
        device.Services[IAudioSessionManager2.IID_Guid] = manager.Object;
        return new(device);
    }
}
