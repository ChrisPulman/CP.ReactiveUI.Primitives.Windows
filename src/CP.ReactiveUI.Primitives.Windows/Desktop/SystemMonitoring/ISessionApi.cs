// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>The functions of Windows that read sessions.</summary>
internal interface ISessionApi
{
    /// <summary>Gets the session of this process.</summary>
    int CurrentSessionId { get; }

    /// <summary>Gets the session at the physical screen, or 0xFFFFFFFF while none is attached.</summary>
    uint ConsoleSessionId { get; }

    /// <summary>Gets a value indicating whether the lock flags have the opposite meaning, as on Windows 7 and Windows Server 2008 R2.</summary>
    bool HasReversedLockFlags { get; }

    /// <summary>Gets a value indicating whether the system metric SM_REMOTESESSION is set.</summary>
    bool HasRemoteMetric { get; }

    /// <summary>Lists the sessions of this computer.</summary>
    /// <param name="sessions">Receives the sessions.</param>
    /// <param name="error">Receives the Windows error, which has a meaning only after a failure.</param>
    /// <returns>Whether the call succeeded.</returns>
    bool Enumerate(out SessionListEntry[] sessions, out int error);

    /// <summary>Copies one value of a session.</summary>
    /// <param name="sessionId">The session, or -1 for the session of this process.</param>
    /// <param name="informationClass">The WTS_INFO_CLASS value.</param>
    /// <returns>The bytes, or null when Windows does not provide the value.</returns>
    byte[]? Query(int sessionId, int informationClass);
}
