// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Separates a missing device from a real failure.</summary>
internal static class AudioError
{
    /// <summary>The status for a missing device: ERROR_NOT_FOUND as an HRESULT.</summary>
    private const int NotFound = unchecked((int)0x80070490);

    /// <summary>Checks a call that needs a device.</summary>
    /// <param name="status">The native status.</param>
    /// <returns><see langword="true"/> on success, or <see langword="false"/> when the device is gone or the audio service does not run.</returns>
    internal static bool TryCheck(HRESULT status)
    {
        if (status.Value == NotFound || status == HRESULT.AUDCLNT_E_DEVICE_INVALIDATED || status == HRESULT.AUDCLNT_E_SERVICE_NOT_RUNNING)
        {
            return false;
        }

        NativeError.ThrowIfFailed(status);
        return true;
    }
}
