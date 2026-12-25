// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.Media.Audio.Endpoints;
using Windows.Win32.System.Com;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell.PropertiesSystem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Calls the Windows Core Audio functions. Every call runs in the multithreaded apartment.</summary>
/// <param name="createEnumerator">Creates an IMMDeviceEnumerator reference, which the caller releases.</param>
internal sealed unsafe class WindowsAudioApi(Func<IntPtr> createEnumerator) : IAudioApi
{
    /// <summary>The status for a value that the function does not accept.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>Gets the functions for the audio hardware of this computer.</summary>
    internal static WindowsAudioApi Instance { get; } = new(CreateEnumerator);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<AudioDevice> GetDevices(AudioDeviceKind? kind, AudioDeviceStates states) => ComApartment.Run(() =>
    {
        var flow = kind is { } direction ? (EDataFlow)direction : EDataFlow.eAll;
        List<AudioDevice> devices = [];
        var enumerator = (IMMDeviceEnumerator*)createEnumerator();
        IMMDeviceCollection* collection = null;
        try
        {
            uint count = 0;
            if (AudioError.TryCheck(enumerator->EnumAudioEndpoints(flow, (DEVICE_STATE)states, &collection)))
            {
                NativeError.ThrowIfFailed(collection->GetCount(&count));
            }

            for (var index = 0U; index < count; index++)
            {
                IMMDevice* device = null;
                if (AudioError.TryCheck(collection->Item(index, &device)) && ReadAndRelease(device) is { } item)
                {
                    devices.Add(item);
                }
            }
        }
        finally
        {
            AudioReference.Release((IUnknown*)collection);
            AudioReference.Release((IUnknown*)enumerator);
        }

        return devices.AsReadOnly();
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AudioDevice? FindDevice(AudioSelection selection) => ComApartment.Run(() =>
    {
        var device = Resolve(selection);
        return device is null ? null : ReadAndRelease(device);
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public INativeEventSource<AudioDeviceChange> WatchDevices(Action<AudioDeviceChange> post) =>
        new AudioDeviceWatcher((IMMDeviceEnumerator*)createEnumerator(), post);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AudioVolume? ReadVolume(AudioSelection selection) => ComApartment.Run(() =>
    {
        var device = ResolveActive(selection);
        if (device is null)
        {
            return (AudioVolume?)null;
        }

        IAudioEndpointVolume* volume = null;
        try
        {
            volume = (IAudioEndpointVolume*)Activate(device, IAudioEndpointVolume.IID_Guid);
            float level = default;
            BOOL isMuted = default;
            var isRead = volume is not null
                && AudioError.TryCheck(volume->GetMasterVolumeLevelScalar(&level))
                && AudioError.TryCheck(volume->GetMute(&isMuted));
            return isRead && ReadId(device) is { } id ? new AudioVolume(id, level, isMuted) : null;
        }
        finally
        {
            AudioReference.Release((IUnknown*)volume);
            AudioReference.Release((IUnknown*)device);
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ChangeVolume(AudioSelection selection, AudioVolumeChange change) => ComApartment.Run(() =>
    {
        var volume = (IAudioEndpointVolume*)Open(selection, IAudioEndpointVolume.IID_Guid);
        if (volume is null)
        {
            return false;
        }

        try
        {
            return AudioError.TryCheck(change switch
            {
                { Level: { } level } => volume->SetMasterVolumeLevelScalar(level, null),
                { IsMuted: { } isMuted } => volume->SetMute(isMuted, null),
                { Step: > 0 } => volume->VolumeStepUp(null),
                _ => volume->VolumeStepDown(null),
            });
        }
        finally
        {
            _ = volume->Release();
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<AudioSession> GetSessions(AudioSelection selection) => ComApartment.Run(() =>
    {
        var device = ResolveActive(selection);
        if (device is null)
        {
            return (IReadOnlyList<AudioSession>)[];
        }

        IAudioSessionManager2* manager = null;
        try
        {
            manager = (IAudioSessionManager2*)Activate(device, IAudioSessionManager2.IID_Guid);
            return manager is not null && ReadId(device) is { } id ? AudioSessionReader.Read(manager, id).AsReadOnly() : [];
        }
        finally
        {
            AudioReference.Release((IUnknown*)manager);
            _ = device->Release();
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ChangeSession(AudioSelection selection, string sessionId, AudioVolumeChange change) => ComApartment.Run(() =>
    {
        var manager = (IAudioSessionManager2*)Open(selection, IAudioSessionManager2.IID_Guid);
        if (manager is null)
        {
            return false;
        }

        try
        {
            return AudioSessionReader.Change(manager, sessionId, change);
        }
        finally
        {
            _ = manager->Release();
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ISystemSampler<float?> OpenPeakMeter(AudioSelection selection) =>
        new AudioPeakSampler(() => Open(selection, IAudioMeterInformation.IID_Guid), () => ReadDeviceId(selection));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public INativeEventSource<AudioDeviceChange?> WatchVolume(AudioSelection selection, Action<AudioDeviceChange?> post) =>
        new AudioVolumeWatcher((IMMDeviceEnumerator*)createEnumerator(), () => Open(selection, IAudioEndpointVolume.IID_Guid), post);

    /// <summary>Creates the device enumerator of Windows.</summary>
    /// <returns>The reference.</returns>
    private static IntPtr CreateEnumerator()
    {
        NativeError.ThrowIfFailed(MMDeviceEnumerator.CreateInstance<IMMDeviceEnumerator>(out var enumerator));
        return (IntPtr)enumerator;
    }

    /// <summary>Activates an interface of a device.</summary>
    /// <param name="device">The device.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <returns>The reference, or null when the device cannot be used.</returns>
    private static void* Activate(IMMDevice* device, Guid interfaceId)
    {
        void* result = null;
        return AudioError.TryCheck(device->Activate(&interfaceId, CLSCTX.CLSCTX_ALL, null, &result)) ? result : null;
    }

    /// <summary>Reads the identifier of a device.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The identifier, or null when the device is gone.</returns>
    private static string? ReadId(IMMDevice* device)
    {
        PWSTR id;
        return AudioError.TryCheck(device->GetId(&id)) ? AudioReference.Take(id) : null;
    }

    /// <summary>Reads and releases a device.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The device description, or null when the device is gone.</returns>
    private static AudioDevice? ReadAndRelease(IMMDevice* device)
    {
        IPropertyStore* properties = null;
        IMMEndpoint* endpoint = null;
        try
        {
            DEVICE_STATE state = default;
            EDataFlow flow = default;
            endpoint = (IMMEndpoint*)AudioReference.Query((IUnknown*)device, IMMEndpoint.IID_Guid);
            var isRead = AudioError.TryCheck(device->GetState(&state))
                && AudioError.TryCheck(endpoint->GetDataFlow(&flow))
                && AudioError.TryCheck(device->OpenPropertyStore(STGM.STGM_READ, &properties));
            return !isRead || ReadId(device) is not { } id
                ? null
                : new(
                    id,
                    ReadText(properties, PInvoke.PKEY_Device_FriendlyName),
                    ReadText(properties, PInvoke.PKEY_Device_DeviceDesc),
                    ReadText(properties, PInvoke.PKEY_DeviceInterface_FriendlyName),
                    (AudioDeviceKind)flow,
                    (AudioDeviceStates)state,
                    ReadFormFactor(properties, PInvoke.PKEY_AudioEndpoint_FormFactor));
        }
        finally
        {
            AudioReference.Release((IUnknown*)properties);
            AudioReference.Release((IUnknown*)endpoint);
            AudioReference.Release((IUnknown*)device);
        }
    }

    /// <summary>Reads a text property.</summary>
    /// <param name="properties">The device properties.</param>
    /// <param name="key">The property.</param>
    /// <returns>The text, or an empty string when the device has none.</returns>
    private static string ReadText(IPropertyStore* properties, PROPERTYKEY key)
    {
        PROPVARIANT value = default;
        var isRead = properties->GetValue(&key, &value).Succeeded && value.vt == VARENUM.VT_LPWSTR;
        var text = isRead ? value.pwszVal.ToString() : null;
        _ = PInvoke.PropVariantClear(&value);
        return text ?? string.Empty;
    }

    /// <summary>Reads the form factor.</summary>
    /// <param name="properties">The device properties.</param>
    /// <param name="key">The property.</param>
    /// <returns>The form factor, or <see cref="AudioFormFactor.Unknown"/>.</returns>
    private static AudioFormFactor ReadFormFactor(IPropertyStore* properties, PROPERTYKEY key)
    {
        PROPVARIANT value = default;
        var isRead = properties->GetValue(&key, &value).Succeeded && value.vt == VARENUM.VT_UI4 && value.ulVal < (uint)AudioFormFactor.Unknown;
        var formFactor = isRead ? (AudioFormFactor)value.ulVal : AudioFormFactor.Unknown;
        _ = PInvoke.PropVariantClear(&value);
        return formFactor;
    }

    /// <summary>Resolves the selected device.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The reference, or null when there is no such device.</returns>
    private IMMDevice* Resolve(AudioSelection selection)
    {
        var enumerator = (IMMDeviceEnumerator*)createEnumerator();
        try
        {
            IMMDevice* device = null;
            fixed (char* id = selection.DeviceId)
            {
                var status = id is null
                    ? enumerator->GetDefaultAudioEndpoint((EDataFlow)selection.Kind, (ERole)selection.Role, &device)
                    : enumerator->GetDevice(id, &device);

                // The direction and the role are always valid, so only a text that no device can have as its identifier is invalid.
                return status.Value != InvalidArgument && AudioError.TryCheck(status) ? device : null;
            }
        }
        finally
        {
            _ = enumerator->Release();
        }
    }

    /// <summary>Resolves the selected device for a use of its sound.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The reference, or null when there is no such device, or when it is turned off, unplugged or removed.</returns>
    private IMMDevice* ResolveActive(AudioSelection selection)
    {
        var device = Resolve(selection);
        var isActive = false;
        try
        {
            // A device that is not active keeps its identifier, but Windows does not tell what its volume and its level are then.
            DEVICE_STATE state = default;
            isActive = device is not null && AudioError.TryCheck(device->GetState(&state)) && state == DEVICE_STATE.DEVICE_STATE_ACTIVE;
            return isActive ? device : null;
        }
        finally
        {
            if (!isActive)
            {
                AudioReference.Release((IUnknown*)device);
            }
        }
    }

    /// <summary>Opens an interface of the selected device.</summary>
    /// <param name="selection">The selected device.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <returns>The reference, or zero when there is no usable device.</returns>
    private IntPtr Open(AudioSelection selection, Guid interfaceId)
    {
        var device = ResolveActive(selection);
        if (device is null)
        {
            return IntPtr.Zero;
        }

        try
        {
            return (IntPtr)Activate(device, interfaceId);
        }
        finally
        {
            _ = device->Release();
        }
    }

    /// <summary>Reads the identifier of the selected device.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The identifier, or null when there is no usable device.</returns>
    private string? ReadDeviceId(AudioSelection selection)
    {
        var device = ResolveActive(selection);
        if (device is null)
        {
            return null;
        }

        try
        {
            return ReadId(device);
        }
        finally
        {
            _ = device->Release();
        }
    }
}
