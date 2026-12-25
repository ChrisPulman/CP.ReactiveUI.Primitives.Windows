// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Converts Wi-Fi error codes.</summary>
internal static class WirelessError
{
    /// <summary>Throws when a call failed.</summary>
    /// <param name="error">The Win32 error code.</param>
    /// <exception cref="NotSupportedException">The Wi-Fi service does not run.</exception>
    /// <exception cref="NativeWin32Exception">The call failed for any other reason.</exception>
    internal static void Check(uint error)
    {
        if (error == 0)
        {
            return;
        }

        var native = new NativeWin32Exception(unchecked((int)error));
        throw (WIN32_ERROR)error == WIN32_ERROR.ERROR_SERVICE_NOT_ACTIVE ? new NotSupportedException(native.Message, native) : native;
    }
}
