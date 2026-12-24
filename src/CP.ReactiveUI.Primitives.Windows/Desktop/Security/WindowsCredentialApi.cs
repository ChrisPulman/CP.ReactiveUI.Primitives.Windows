// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>Calls the credential functions of Windows.</summary>
internal sealed class WindowsCredentialApi : ICredentialApi
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Write(in CredentialData credential) => CredentialNative.Write(credential);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Read(string targetName, uint type, out CredentialData credential) => CredentialNative.Read(targetName, type, out credential);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Enumerate(string? filter, out CredentialData[] credentials) => CredentialNative.Enumerate(filter, out credentials);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Delete(string targetName, uint type) => CredentialNative.Delete(targetName, type);
}
