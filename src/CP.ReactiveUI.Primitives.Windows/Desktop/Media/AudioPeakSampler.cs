// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Media.Audio.Endpoints;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Reads a level meter and opens it again after the device changed or disappeared.</summary>
/// <param name="open">Opens the meter of the selected device, or returns zero when there is none.</param>
/// <param name="readDeviceId">Reads the identifier of the selected device, or null when there is none.</param>
internal sealed unsafe class AudioPeakSampler(Func<IntPtr> open, Func<string?> readDeviceId) : ISystemSampler<float?>
{
    /// <summary>The device of the open meter.</summary>
    private string? _deviceId;

    /// <summary>The open meter, or null.</summary>
    private IAudioMeterInformation* _meter;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float? Capture() => ComApartment.Run(Read);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _ = ComApartment.Run(Close);

    /// <summary>Reads the meter.</summary>
    /// <returns>The level, or null when there is no usable device.</returns>
    private float? Read()
    {
        var deviceId = readDeviceId();
        if (deviceId != _deviceId)
        {
            _ = Close();
        }

        if (_meter is null)
        {
            _meter = (IAudioMeterInformation*)open();
            _deviceId = deviceId;
        }

        if (_meter is null)
        {
            return null;
        }

        float level;
        if (AudioError.TryCheck(_meter->GetPeakValue(&level)))
        {
            return level;
        }

        _ = Close();
        return null;
    }

    /// <summary>Releases the meter.</summary>
    /// <returns>Always <see langword="true"/>, because the apartment returns a value.</returns>
    private bool Close()
    {
        if (_meter is not null)
        {
            _ = _meter->Release();
            _meter = null;
        }

        return true;
    }
}
