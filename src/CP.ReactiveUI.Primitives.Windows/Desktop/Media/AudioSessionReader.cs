// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;
using NativeSessionState = Windows.Win32.Media.Audio.AudioSessionState;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Reads and changes the sessions of an audio device.</summary>
internal static unsafe class AudioSessionReader
{
    /// <summary>Reads all sessions. A session that ends meanwhile is left out.</summary>
    /// <param name="manager">The session manager of the device. The caller keeps its reference.</param>
    /// <param name="deviceId">The device identifier.</param>
    /// <returns>The sessions.</returns>
    internal static List<AudioSession> Read(IAudioSessionManager2* manager, string deviceId)
    {
        List<AudioSession> result = [];
        using var sessions = new AudioSessionList(manager);
        var count = sessions.Count();
        for (var index = 0; index < count; index++)
        {
            var session = sessions.Open(index);
            if (session is not null && ReadAndRelease(session, deviceId) is { } item)
            {
                result.Add(item);
            }
        }

        return result;
    }

    /// <summary>Changes the volume of one session.</summary>
    /// <param name="manager">The session manager of the device. The caller keeps its reference.</param>
    /// <param name="sessionId">The session identifier.</param>
    /// <param name="change">The command, which is never a step.</param>
    /// <returns><see langword="false"/> when the session is gone; otherwise, <see langword="true"/>.</returns>
    internal static bool Change(IAudioSessionManager2* manager, string sessionId, AudioVolumeChange change)
    {
        using var sessions = new AudioSessionList(manager);
        var count = sessions.Count();
        for (var index = 0; index < count; index++)
        {
            var session = sessions.Open(index);
            if (session is not null && ChangeAndRelease(session, sessionId, change) is { } isChanged)
            {
                return isChanged;
            }
        }

        return false;
    }

    /// <summary>Changes a session when it is the searched one, and releases it.</summary>
    /// <param name="session">The session.</param>
    /// <param name="sessionId">The identifier of the searched session.</param>
    /// <param name="change">The command, which is never a step.</param>
    /// <returns>Whether the session was changed, or null when it is another session.</returns>
    private static bool? ChangeAndRelease(IAudioSessionControl2* session, string sessionId, AudioVolumeChange change)
    {
        ISimpleAudioVolume* volume = null;
        try
        {
            if (ReadId(session) != sessionId)
            {
                return null;
            }

            volume = OpenVolume(session);
            return AudioError.TryCheck(change.Level is { } level ? volume->SetMasterVolume(level, null) : volume->SetMute(change.IsMuted == true, null));
        }
        finally
        {
            AudioReference.Release((IUnknown*)volume);
            _ = session->Release();
        }
    }

    /// <summary>Reads and releases a session.</summary>
    /// <param name="session">The session.</param>
    /// <param name="deviceId">The device identifier.</param>
    /// <returns>The session description, or null when the session is gone.</returns>
    private static AudioSession? ReadAndRelease(IAudioSessionControl2* session, string deviceId)
    {
        ISimpleAudioVolume* volume = null;
        try
        {
            volume = OpenVolume(session);
            NativeSessionState state = default;
            uint processId = default;
            PWSTR name = default;
            float level = default;
            BOOL isMuted = default;

            // A session of several processes succeeds with another status than S_OK, and reports the process that created it.
            var isRead = AudioError.TryCheck(session->GetState(&state))
                && AudioError.TryCheck(session->GetProcessId(&processId))
                && AudioError.TryCheck(volume->GetMasterVolume(&level))
                && AudioError.TryCheck(volume->GetMute(&isMuted));
            if (!isRead || ReadId(session) is not { } id || !AudioError.TryCheck(session->GetDisplayName(&name)))
            {
                return null;
            }

            var isSystemSounds = session->IsSystemSoundsSession() == HRESULT.S_OK;
            return new(id, deviceId, unchecked((int)processId), AudioReference.Take(name), (AudioSessionState)state, level, isMuted, isSystemSounds);
        }
        finally
        {
            AudioReference.Release((IUnknown*)volume);
            _ = session->Release();
        }
    }

    /// <summary>Reads the identifier of a session.</summary>
    /// <param name="session">The session.</param>
    /// <returns>The identifier, or null when the session is gone.</returns>
    private static string? ReadId(IAudioSessionControl2* session)
    {
        PWSTR id;
        return AudioError.TryCheck(session->GetSessionInstanceIdentifier(&id)) ? AudioReference.Take(id) : null;
    }

    /// <summary>Gets the volume of a session.</summary>
    /// <param name="session">The session.</param>
    /// <returns>The reference.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ISimpleAudioVolume* OpenVolume(IAudioSessionControl2* session) =>
        (ISimpleAudioVolume*)AudioReference.Query((IUnknown*)session, ISimpleAudioVolume.IID_Guid);
}
