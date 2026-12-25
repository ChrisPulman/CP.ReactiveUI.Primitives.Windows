// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.SecurityCenter;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the Windows Security Center functions. Windows Server can be without their library.</summary>
internal static class SecurityCenterNative
{
    /// <summary>Gets the health of security categories.</summary>
    /// <param name="providers">The WSC_SECURITY_PROVIDER values.</param>
    /// <param name="health">Receives the health, which is the worst one of several categories.</param>
    /// <returns>The HRESULT. Only S_OK means that the health is known.</returns>
    internal static unsafe int GetHealth(uint providers, out int health)
    {
        health = 0;
        fixed (int* target = &health)
        {
            return PInvoke.WscGetSecurityProviderHealth(providers, (WSC_SECURITY_PROVIDER_HEALTH*)target).Value;
        }
    }

    /// <summary>Registers a callback for changes.</summary>
    /// <param name="callback">The address of the callback, which has the signature of a thread procedure.</param>
    /// <param name="context">The value that the callback receives.</param>
    /// <param name="registration">Receives the registration.</param>
    /// <returns>The HRESULT.</returns>
    internal static unsafe int Register(nint callback, nint context, out nint registration)
    {
        registration = 0;
        fixed (nint* target = &registration)
        {
            return PInvoke.WscRegisterForChanges(null, (HANDLE*)target, (delegate* unmanaged[Stdcall]<void*, uint>)callback, (void*)context).Value;
        }
    }

    /// <summary>Releases a registration.</summary>
    /// <param name="registration">The registration.</param>
    /// <returns>The HRESULT.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Unregister(nint registration) => PInvoke.WscUnRegisterChanges(new HANDLE(registration)).Value;
}
