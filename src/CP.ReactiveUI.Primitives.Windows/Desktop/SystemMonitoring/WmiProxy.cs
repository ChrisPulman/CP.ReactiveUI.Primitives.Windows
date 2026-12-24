// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Secures the proxies through which WMI is called.</summary>
internal static class WmiProxy
{
    /// <summary>The Windows authentication service.</summary>
    private const uint WindowsAuthentication = 10;

    /// <summary>Selects no authorization service.</summary>
    private const uint NoAuthorization = 0;

    /// <summary>The status for an object that is not a proxy and so has no security blanket.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>Lets providers act as the caller and encrypts calls. Releases the proxy when that fails.</summary>
    /// <param name="proxy">The owned proxy.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static unsafe void Secure(IUnknown* proxy) =>
        ReleaseUnlessSecured(
            proxy,
            PInvoke.CoSetProxyBlanket(
                proxy,
                WindowsAuthentication,
                NoAuthorization,
                default,
                RPC_C_AUTHN_LEVEL.RPC_C_AUTHN_LEVEL_PKT_PRIVACY,
                RPC_C_IMP_LEVEL.RPC_C_IMP_LEVEL_IMPERSONATE,
                null,
                EOLE_AUTHENTICATION_CAPABILITIES.EOAC_NONE));

    /// <summary>Releases a proxy whose security could not be set, so that it is never called without it.</summary>
    /// <param name="proxy">The owned proxy.</param>
    /// <param name="status">The security status.</param>
    /// <exception cref="WindowsManagementException">The proxy could not be secured.</exception>
    internal static unsafe void ReleaseUnlessSecured(IUnknown* proxy, HRESULT status)
    {
        if (status.Succeeded || status.Value == NoInterface)
        {
            return;
        }

        _ = proxy->Release();
        throw WmiError.ToException(status);
    }
}
