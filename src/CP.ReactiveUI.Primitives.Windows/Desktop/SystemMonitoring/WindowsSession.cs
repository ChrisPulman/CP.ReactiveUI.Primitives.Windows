// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Net;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>A Windows session of this computer.</summary>
/// <remarks>
/// A property is null when Windows does not tell the value. This is usual for the details of a session of another user, because they need
/// the Query Information permission.
/// </remarks>
[DebuggerDisplay("{SessionId} {State}: {UserName}")]
public sealed record WindowsSession
{
    /// <summary>Gets the session identifier.</summary>
    public int SessionId { get; internal init; }

    /// <summary>Gets the connection state.</summary>
    public WindowsSessionState State { get; internal init; }

    /// <summary>Gets the session name, for example <c>Console</c> or <c>RDP-Tcp#0</c>, or null.</summary>
    public string? Name { get; internal init; }

    /// <summary>Gets the signed-in user, or null when there is none.</summary>
    public string? UserName { get; internal init; }

    /// <summary>Gets the domain or computer of the user, or null.</summary>
    public string? DomainName { get; internal init; }

    /// <summary>Gets a value indicating whether the session uses a remote protocol, or null.</summary>
    public bool? IsRemote { get; internal init; }

    /// <summary>Gets a value indicating whether the session is locked, or null.</summary>
    public bool? IsLocked { get; internal init; }

    /// <summary>Gets when the user signed in, or null.</summary>
    public DateTimeOffset? LogonTime { get; internal init; }

    /// <summary>Gets when a client last connected, or null.</summary>
    public DateTimeOffset? ConnectTime { get; internal init; }

    /// <summary>Gets when a client last disconnected, or null.</summary>
    public DateTimeOffset? DisconnectTime { get; internal init; }

    /// <summary>Gets when the user last used the keyboard or mouse, or null. A new time alone never causes a value of a stream.</summary>
    public DateTimeOffset? LastInputTime { get; internal init; }

    /// <summary>Gets the computer from which the user connected, or null for the console.</summary>
    public string? ClientName { get; internal init; }

    /// <summary>Gets the address that the client reported, often a private one, or null. Do not use it for authentication.</summary>
    public IPAddress? ClientAddress { get; internal init; }

    /// <summary>Gets the width of the client display in pixels, or null.</summary>
    public int? ClientWidth { get; internal init; }

    /// <summary>Gets the height of the client display in pixels, or null.</summary>
    public int? ClientHeight { get; internal init; }
}
