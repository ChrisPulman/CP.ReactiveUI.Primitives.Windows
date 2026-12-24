// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>Provides the functions of the credential dialog. Every function returns the Windows error, or zero.</summary>
internal interface ICredentialPromptApi
{
    /// <summary>Shows the dialog and waits for the user.</summary>
    /// <param name="owner">The window that owns the dialog, or zero.</param>
    /// <param name="request">The content of the dialog.</param>
    /// <param name="flags">The CREDUIWIN values.</param>
    /// <param name="isSaveSelected">The state of the check box. It receives the choice of the user.</param>
    /// <param name="output">Receives the packed credentials.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Prompt(nint owner, in CredentialPromptRequest request, uint flags, ref bool isSaveSelected, out byte[] output);

    /// <summary>Packs a user name without a password.</summary>
    /// <param name="userName">The user name.</param>
    /// <param name="packed">Receives the packed credential.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Pack(string userName, out byte[] packed);

    /// <summary>Unpacks a credential.</summary>
    /// <param name="packed">The packed credential.</param>
    /// <param name="fields">Receives the user name, the domain and the password.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Unpack(byte[] packed, out (string UserName, string Domain, string Password) fields);
}
