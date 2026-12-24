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

/// <summary>The credential functions of Windows. Every function returns the Windows error, or zero.</summary>
internal interface ICredentialApi
{
    /// <summary>Stores a credential.</summary>
    /// <param name="credential">The credential.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Write(in CredentialData credential);

    /// <summary>Reads a credential.</summary>
    /// <param name="targetName">The unique name.</param>
    /// <param name="type">The CRED_TYPE value.</param>
    /// <param name="credential">Receives the credential.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Read(string targetName, uint type, out CredentialData credential);

    /// <summary>Reads all credentials that match a filter.</summary>
    /// <param name="filter">A name prefix followed by an asterisk, or null for all credentials.</param>
    /// <param name="credentials">Receives the credentials.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Enumerate(string? filter, out CredentialData[] credentials);

    /// <summary>Deletes a credential.</summary>
    /// <param name="targetName">The unique name.</param>
    /// <param name="type">The CRED_TYPE value.</param>
    /// <returns>The Windows error, or zero.</returns>
    int Delete(string targetName, uint type);
}
