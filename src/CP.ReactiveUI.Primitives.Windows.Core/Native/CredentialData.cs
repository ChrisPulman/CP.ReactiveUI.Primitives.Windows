// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>The managed fields of a credential.</summary>
/// <param name="Type">The CRED_TYPE value.</param>
/// <param name="TargetName">The unique name.</param>
/// <param name="Comment">The comment, or null.</param>
/// <param name="LastWritten">The FILETIME of the last change.</param>
/// <param name="Secret">The secret bytes.</param>
/// <param name="Persist">The CRED_PERSIST value.</param>
/// <param name="UserName">The user name, or null.</param>
internal readonly record struct CredentialData(
    uint Type,
    string TargetName,
    string? Comment,
    long LastWritten,
    byte[] Secret,
    uint Persist,
    string? UserName);
