// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Owns the list of the sessions that a device had when the list was opened.</summary>
internal sealed unsafe class AudioSessionList : IDisposable
{
    /// <summary>The sessions, or null when the device is gone.</summary>
    private readonly IAudioSessionEnumerator* _sessions;

    /// <summary>Initializes a new instance of the <see cref="AudioSessionList"/> class.</summary>
    /// <param name="manager">The session manager of the device. The caller keeps its reference.</param>
    internal AudioSessionList(IAudioSessionManager2* manager)
    {
        IAudioSessionEnumerator* sessions = null;
        _ = AudioError.TryCheck(manager->GetSessionEnumerator(&sessions));
        _sessions = sessions;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => AudioReference.Release((IUnknown*)_sessions);

    /// <summary>Counts the sessions.</summary>
    /// <returns>The number of sessions, which is zero when the device is gone.</returns>
    internal int Count()
    {
        var count = 0;
        return _sessions is not null && AudioError.TryCheck(_sessions->GetCount(&count)) ? count : 0;
    }

    /// <summary>Opens a session.</summary>
    /// <param name="index">The position of the session.</param>
    /// <returns>The reference, or null when the session is gone.</returns>
    internal IAudioSessionControl2* Open(int index)
    {
        IAudioSessionControl* session;
        if (!AudioError.TryCheck(_sessions->GetSession(index, &session)))
        {
            return null;
        }

        try
        {
            return (IAudioSessionControl2*)AudioReference.Query((IUnknown*)session, IAudioSessionControl2.IID_Guid);
        }
        finally
        {
            _ = session->Release();
        }
    }
}
