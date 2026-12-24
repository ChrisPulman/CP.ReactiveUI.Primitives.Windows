// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Provides the native calls that change a privilege of the current process.</summary>
internal interface IPrivilegeTokenApi
{
    /// <summary>Opens the access token of the current process.</summary>
    /// <param name="token">Receives the token handle, which the caller closes.</param>
    /// <returns><see langword="true"/> when the token is open.</returns>
    bool TryOpenToken(out IntPtr token);

    /// <summary>Finds the local identifier of a privilege.</summary>
    /// <param name="name">The privilege name.</param>
    /// <param name="identifier">Receives the local identifier.</param>
    /// <returns><see langword="true"/> when the privilege exists.</returns>
    bool TryFindPrivilege(string name, out long identifier);

    /// <summary>Changes a privilege of a token.</summary>
    /// <param name="token">The token handle.</param>
    /// <param name="privilege">The requested privilege state.</param>
    /// <returns>Zero when the token has the requested state, otherwise the Windows error code.</returns>
    int Adjust(IntPtr token, in TokenPrivilege privilege);

    /// <summary>Closes a token handle.</summary>
    /// <param name="token">The token handle.</param>
    void Close(IntPtr token);
}
