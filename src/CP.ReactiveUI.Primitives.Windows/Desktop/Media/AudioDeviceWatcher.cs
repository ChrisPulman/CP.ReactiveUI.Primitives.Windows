// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using Windows.Win32.Media.Audio;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Owns one registration for device notifications.</summary>
internal sealed unsafe class AudioDeviceWatcher : INativeEventSource<AudioDeviceChange>
{
    /// <summary>The device enumerator that holds the registration.</summary>
    private readonly IMMDeviceEnumerator* _enumerator;

    /// <summary>The callback, which Windows does not reference itself.</summary>
    private readonly ComSink _sink;

    /// <summary>Initializes a new instance of the <see cref="AudioDeviceWatcher"/> class.</summary>
    /// <param name="enumerator">The device enumerator, which this object releases.</param>
    /// <param name="post">Stores a change.</param>
    internal AudioDeviceWatcher(IMMDeviceEnumerator* enumerator, Action<AudioDeviceChange> post)
    {
        _enumerator = enumerator;
        _sink = new(new AudioDeviceNotifications(post), new(IAudioDeviceNotifications.InterfaceId));
        var status = enumerator->RegisterEndpointNotificationCallback((IMMNotificationClient*)_sink.Pointer);
        if (status.Failed)
        {
            Release();
        }

        NativeError.ThrowIfFailed(status);
    }

    /// <inheritdoc />
    public void Prepare(AudioDeviceChange value)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _ = _enumerator->UnregisterEndpointNotificationCallback((IMMNotificationClient*)_sink.Pointer);
        Release();
    }

    /// <summary>Releases the callback and the enumerator.</summary>
    private void Release()
    {
        _sink.Dispose();
        _ = _enumerator->Release();
    }
}
