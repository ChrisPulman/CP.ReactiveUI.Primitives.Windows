// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using Windows.Win32.Media.Audio;
using Windows.Win32.Media.Audio.Endpoints;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Owns the device registration of a target and the volume registration of its current device.</summary>
internal sealed unsafe class AudioVolumeWatcher : INativeEventSource<AudioDeviceChange?>
{
    /// <summary>Opens the volume of the selected device, or returns zero when there is none.</summary>
    private readonly Func<IntPtr> _open;

    /// <summary>The registration for device changes.</summary>
    private readonly AudioDeviceWatcher _devices;

    /// <summary>The volume callback.</summary>
    private readonly ComSink _sink;

    /// <summary>The volume that holds the registration, or null when there is no usable device.</summary>
    private IAudioEndpointVolume* _volume;

    /// <summary>Initializes a new instance of the <see cref="AudioVolumeWatcher"/> class.</summary>
    /// <param name="enumerator">The device enumerator, which this object releases.</param>
    /// <param name="open">Opens the volume of the selected device, or returns zero when there is none.</param>
    /// <param name="post">Stores a device change, or null for a volume change.</param>
    internal AudioVolumeWatcher(IMMDeviceEnumerator* enumerator, Func<IntPtr> open, Action<AudioDeviceChange?> post)
    {
        _open = open;
        _devices = new(enumerator, change => post(change));
        _sink = new(new AudioVolumeNotifications(post), new(IAudioVolumeNotifications.InterfaceId));
        try
        {
            Attach();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public void Prepare(AudioDeviceChange? value)
    {
        if (value is null)
        {
            return;
        }

        Detach();
        Attach();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Detach();
        _sink.Dispose();
        _devices.Dispose();
    }

    /// <summary>Registers with the current device. Without one, the next device change tries again.</summary>
    private void Attach()
    {
        var volume = (IAudioEndpointVolume*)_open();
        if (volume is null)
        {
            return;
        }

        try
        {
            if (AudioError.TryCheck(volume->RegisterControlChangeNotify((IAudioEndpointVolumeCallback*)_sink.Pointer)))
            {
                _volume = volume;
            }
        }
        finally
        {
            if (_volume is null)
            {
                _ = volume->Release();
            }
        }
    }

    /// <summary>Ends the registration with the current device.</summary>
    private void Detach()
    {
        if (_volume is null)
        {
            return;
        }

        _ = _volume->UnregisterControlChangeNotify((IAudioEndpointVolumeCallback*)_sink.Pointer);
        _ = _volume->Release();
        _volume = null;
    }
}
