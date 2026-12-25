// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>
/// Selects an audio device to control and to observe. A target of the default device follows it: when the user selects another
/// default device, the streams continue with that one. A device is usable while its state is <see cref="AudioDeviceStates.Active"/>.
/// Creating a target performs no operation. It needs no special rights, no window and no message loop.
/// </summary>
[DebuggerDisplay("AudioTarget: {_selection}")]
public sealed class AudioTarget
{
    /// <summary>The selected device.</summary>
    private readonly AudioSelection _selection;

    /// <summary>The Windows audio functions.</summary>
    private readonly IAudioApi _api;

    /// <summary>The shared device and volume notifications of this target. Null means that the volume changed.</summary>
    private readonly IObservable<AudioDeviceChange?> _changes;

    /// <summary>Initializes a new instance of the <see cref="AudioTarget"/> class.</summary>
    /// <param name="selection">The device to use.</param>
    /// <param name="api">The functions to call.</param>
    internal AudioTarget(AudioSelection selection, IAudioApi api)
    {
        _selection = selection;
        _api = api;
        _changes = NativeEventSubscription<AudioDeviceChange?>.Share("Audio volume", post => api.WatchVolume(selection, post));
    }

    /// <summary>Gets the target of the default playback device.</summary>
    public static AudioTarget DefaultOutput { get; } = ForDefault(AudioDeviceKind.Output, AudioRole.Console);

    /// <summary>Gets the target of the default recording device.</summary>
    public static AudioTarget DefaultInput { get; } = ForDefault(AudioDeviceKind.Input, AudioRole.Console);

    /// <summary>Selects the default device of a role.</summary>
    /// <param name="kind">Whether to select a playback or a recording device.</param>
    /// <param name="role">The role, for example <see cref="AudioRole.Communications"/> for calls.</param>
    /// <returns>The target. Its subscribers share one registration with Windows.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> or <paramref name="role"/> is not defined.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AudioTarget ForDefault(AudioDeviceKind kind, AudioRole role) =>
        new(new(null, AudioArguments.CheckKind(kind), AudioArguments.CheckRole(role)), WindowsAudioApi.Instance);

    /// <summary>Selects one device by its identifier.</summary>
    /// <param name="deviceId">The value of <see cref="AudioDevice.Id"/>.</param>
    /// <returns>The target, also when the device is currently not present.</returns>
    /// <exception cref="ArgumentException"><paramref name="deviceId"/> is empty.</exception>
    public static AudioTarget ForDevice(string deviceId)
    {
        Throw.IfNullOrWhiteSpace(deviceId, nameof(deviceId));
        return new(new(deviceId, default, default), WindowsAudioApi.Instance);
    }

    /// <summary>Reads the selected device, in any state.</summary>
    /// <returns>The device, or null when there is none.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the device.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AudioDevice? GetDevice() => _api.FindDevice(_selection);

    /// <summary>Reads the volume.</summary>
    /// <returns>The volume, or null when there is no usable device.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the volume.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AudioVolume? GetVolume() => _api.ReadVolume(_selection);

    /// <summary>Moves the volume slider.</summary>
    /// <param name="level">The position from 0 to 1.</param>
    /// <returns><see langword="false"/> when there is no usable device; otherwise, <see langword="true"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is not a number from 0 to 1.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot set the volume.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TrySetVolume(float level) => _api.ChangeVolume(_selection, AudioVolumeChange.ToLevel(AudioArguments.CheckLevel(level)));

    /// <summary>Mutes the device or makes it audible again. The level stays the same.</summary>
    /// <param name="isMuted">Whether to mute the device.</param>
    /// <returns><see langword="false"/> when there is no usable device; otherwise, <see langword="true"/>.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot mute the device.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TrySetMuted(bool isMuted) => _api.ChangeVolume(_selection, AudioVolumeChange.ToMuted(isMuted));

    /// <summary>Increases the volume by one step, like the volume key of a keyboard.</summary>
    /// <returns><see langword="false"/> when there is no usable device; otherwise, <see langword="true"/>.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot increase the volume.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryStepUp() => _api.ChangeVolume(_selection, AudioVolumeChange.StepUp);

    /// <summary>Decreases the volume by one step, like the volume key of a keyboard.</summary>
    /// <returns><see langword="false"/> when there is no usable device; otherwise, <see langword="true"/>.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot decrease the volume.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryStepDown() => _api.ChangeVolume(_selection, AudioVolumeChange.StepDown);

    /// <summary>Observes the selected device.</summary>
    /// <returns>
    /// A stream that starts with the current device and continues after each change. The value is null while there is no device. The first
    /// value arrives while the subscription is created, and later values arrive on a thread that belongs to the stream.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<AudioDevice?> ObserveDevice() =>
        StateSignal.Create(_changes.Where(static change => change is not null), GetDevice, EqualityComparer<AudioDevice?>.Default);

    /// <summary>
    /// Observes the volume, whoever changes it. The stream continues with the new device after a change of the default device. When the
    /// audio service was restarted, subscribe again, because Windows does not document that it keeps a registration.
    /// </summary>
    /// <returns>
    /// A stream that starts with the current volume and continues after each change. The value is null while there is no usable device. The
    /// first value arrives while the subscription is created, and later values arrive on a thread that belongs to the stream.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<AudioVolume?> ObserveVolume() => StateSignal.Create(_changes, GetVolume, EqualityComparer<AudioVolume?>.Default);

    /// <summary>
    /// Observes the loudest sample of the last device period, for a level meter. Windows measures one short period after the other, so a
    /// peak between two readings is not reported. Each subscription has its own meter. A target of the default device follows it after a change.
    /// </summary>
    /// <param name="interval">The time between two readings, for example 50 milliseconds.</param>
    /// <returns>
    /// A stream of levels from 0 to 1, before the device volume is applied, on the thread pool. The value is null while there is no usable
    /// device. A recording device usually reports 0 until an application records from it.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or longer than a Windows timer allows.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<float?> ObservePeak(TimeSpan interval) => SystemPolling.Observe(() => _api.OpenPeakMeter(_selection), interval);

    /// <summary>Lists the applications that use the device. An application can have more than one session, and inactive sessions are included.</summary>
    /// <returns>The sessions, or an empty list when there is no usable device.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the sessions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<AudioSession> GetSessions() => _api.GetSessions(_selection);

    /// <summary>Observes the applications that use the device. Each subscription reads the sessions itself.</summary>
    /// <param name="interval">The time between two readings, for example two seconds.</param>
    /// <returns>
    /// A stream on the thread pool that starts with the current sessions and continues when a session, its state, or its volume changed.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is not a valid period of a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<IReadOnlyList<AudioSession>> ObserveSessions(TimeSpan interval) =>
        SystemPolling.Observe(() => new DelegateSampler<IReadOnlyList<AudioSession>>(GetSessions), interval)
            .DistinctUntilChanged(SequenceComparer<AudioSession>.Instance);

    /// <summary>Sets the volume of one application.</summary>
    /// <param name="sessionId">The value of <see cref="AudioSession.Id"/>.</param>
    /// <param name="level">The volume relative to the volume of the device, from 0 to 1.</param>
    /// <returns><see langword="false"/> when there is no usable device, or when it does not have the session any more; otherwise, <see langword="true"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="sessionId"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is outside of 0 to 1.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot set the volume of the application.</exception>
    public bool TrySetSessionVolume(string sessionId, float level)
    {
        Throw.IfNullOrWhiteSpace(sessionId, nameof(sessionId));
        return _api.ChangeSession(_selection, sessionId, AudioVolumeChange.ToLevel(AudioArguments.CheckLevel(level)));
    }

    /// <summary>Mutes one application or makes it audible again.</summary>
    /// <param name="sessionId">The value of <see cref="AudioSession.Id"/>.</param>
    /// <param name="isMuted">Whether to mute the application.</param>
    /// <returns><see langword="false"/> when there is no usable device, or when it does not have the session any more; otherwise, <see langword="true"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="sessionId"/> is empty.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot mute the application.</exception>
    public bool TrySetSessionMuted(string sessionId, bool isMuted)
    {
        Throw.IfNullOrWhiteSpace(sessionId, nameof(sessionId));
        return _api.ChangeSession(_selection, sessionId, AudioVolumeChange.ToMuted(isMuted));
    }
}
