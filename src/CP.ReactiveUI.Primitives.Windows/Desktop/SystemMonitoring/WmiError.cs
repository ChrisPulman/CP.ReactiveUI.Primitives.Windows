// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.System.Wmi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Converts WMI status codes to exceptions and query availability.</summary>
internal static class WmiError
{
    /// <summary>The Win32 access failure reported as an HRESULT.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>Throws when a native call failed.</summary>
    /// <param name="status">The native status.</param>
    /// <returns>The success status, which can carry information such as a timeout.</returns>
    /// <exception cref="UnauthorizedAccessException">The provider denied access.</exception>
    /// <exception cref="WindowsManagementException">The native call failed for any other reason.</exception>
    internal static HRESULT Check(HRESULT status) => status.Failed ? throw ToException(status) : status;

    /// <summary>Creates the exception for a native failure.</summary>
    /// <param name="status">The failure status.</param>
    /// <returns>The exception.</returns>
    internal static Exception ToException(HRESULT status) =>
        MapStatus(status.Value) == WmiQueryStatus.AccessDenied
            ? new UnauthorizedAccessException(Describe(status))
            : new WindowsManagementException(Describe(status), status.Value);

    /// <summary>Creates the exception for a failure with a documented WMI name.</summary>
    /// <param name="status">The failure status.</param>
    /// <returns>The exception.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Exception ToException(WBEMSTATUS status) => ToException(new HRESULT((int)status));

    /// <summary>Gets whether an exception reports a provider failure rather than a programming error.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> for a provider failure; otherwise, <see langword="false"/>.</returns>
    internal static bool IsProviderFailure(Exception exception) => exception is WindowsManagementException or UnauthorizedAccessException;

    /// <summary>Maps a failure to the availability reported by query results.</summary>
    /// <param name="status">The native failure status.</param>
    /// <returns>The query availability.</returns>
    internal static WmiQueryStatus MapStatus(int status) => status switch
    {
        AccessDenied or (int)WBEMSTATUS.WBEM_E_ACCESS_DENIED => WmiQueryStatus.AccessDenied,
        (int)WBEMSTATUS.WBEM_E_INVALID_CLASS
            or (int)WBEMSTATUS.WBEM_E_INVALID_NAMESPACE
            or (int)WBEMSTATUS.WBEM_E_NOT_FOUND
            or (int)WBEMSTATUS.WBEM_E_PROVIDER_NOT_FOUND => WmiQueryStatus.Unavailable,
        (int)WBEMSTATUS.WBEM_E_TIMED_OUT or (int)WBEMSTATUS.WBEM_E_PROVIDER_TIMED_OUT => WmiQueryStatus.TimedOut,
        _ => WmiQueryStatus.Failed,
    };

    /// <summary>Describes a failure by its documented WMI name, or by the system message for any other code.</summary>
    /// <param name="status">The failure status.</param>
    /// <returns>The description, including the hexadecimal code.</returns>
    private static string Describe(HRESULT status)
    {
        var name = ((WBEMSTATUS)status.Value).ToString();
        return char.IsLetter(name[0]) ? $"{name} ({status})" : $"{new NativeWin32Exception(status.Value).Message} ({status})";
    }
}
