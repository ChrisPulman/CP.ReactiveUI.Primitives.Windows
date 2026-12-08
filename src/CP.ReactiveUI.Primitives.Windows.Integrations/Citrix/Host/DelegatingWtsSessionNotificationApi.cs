// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;

/// <summary>Delegate-backed WTS session-notification adapter.</summary>
[System.Diagnostics.DebuggerDisplay("Registration: {_registerSessionNotification.Method.Name,nq}")]
public sealed class DelegatingWtsSessionNotificationApi : IWtsSessionNotificationApi
{
    /// <summary>The WTSRegisterSessionNotification delegate.</summary>
    private readonly Func<IntPtr, WtsSessionNotificationScope, bool> _registerSessionNotification;

    /// <summary>The WTSUnRegisterSessionNotification delegate.</summary>
    private readonly Func<IntPtr, bool> _unregisterSessionNotification;

    /// <summary>The last-error provider.</summary>
    private readonly Func<int> _getLastError;

    /// <summary>Initializes a new instance of the <see cref="DelegatingWtsSessionNotificationApi"/> class.</summary>
    /// <param name="registerSessionNotification">The WTSRegisterSessionNotification delegate.</param>
    /// <param name="unregisterSessionNotification">The WTSUnRegisterSessionNotification delegate.</param>
    /// <param name="getLastError">The last-error provider.</param>
    public DelegatingWtsSessionNotificationApi(
        Func<IntPtr, WtsSessionNotificationScope, bool> registerSessionNotification,
        Func<IntPtr, bool> unregisterSessionNotification,
        Func<int> getLastError)
    {
        Throw.IfNull(registerSessionNotification);
        Throw.IfNull(unregisterSessionNotification);
        Throw.IfNull(getLastError);
        _registerSessionNotification = registerSessionNotification;
        _unregisterSessionNotification = unregisterSessionNotification;
        _getLastError = getLastError;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool WTSRegisterSessionNotification(
        IntPtr windowHandle,
        WtsSessionNotificationScope scope) =>
        _registerSessionNotification(
            windowHandle,
            scope);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool WTSUnRegisterSessionNotification(
        IntPtr windowHandle) =>
        _unregisterSessionNotification(windowHandle);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetLastError() => _getLastError();
}
