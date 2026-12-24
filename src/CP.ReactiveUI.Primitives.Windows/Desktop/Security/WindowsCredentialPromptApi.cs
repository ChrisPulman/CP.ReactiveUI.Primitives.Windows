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

/// <summary>Calls the credential dialog of Windows.</summary>
internal sealed class WindowsCredentialPromptApi : ICredentialPromptApi
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Prompt(nint owner, in CredentialPromptRequest request, uint flags, ref bool isSaveSelected, out byte[] output) =>
        CredentialPromptNative.Prompt(owner, request, flags, ref isSaveSelected, out output);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Pack(string userName, out byte[] packed) => CredentialPromptNative.Pack(userName, string.Empty, out packed);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Unpack(byte[] packed, out (string UserName, string Domain, string Password) fields) => CredentialPromptNative.Unpack(packed, out fields);
}
