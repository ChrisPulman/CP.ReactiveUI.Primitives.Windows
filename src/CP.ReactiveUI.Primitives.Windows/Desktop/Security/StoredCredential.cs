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

/// <summary>A credential of Windows Credential Manager. The text form never contains the secret.</summary>
/// <remarks>
/// The object keeps its own copy of the secret in managed memory, without encryption, until the garbage collector frees the object. It
/// does not clear this copy, and the memory can keep its content for some time after that. So create and read a credential only when it is
/// needed, and do not store the object. <see cref="GetSecret"/> returns a copy that the caller can clear after use. A <see cref="string"/>,
/// also the one from <see cref="GetPassword"/>, cannot be cleared.
/// </remarks>
[DebuggerDisplay("{TargetName}: {UserName}")]
public sealed class StoredCredential
{
    /// <summary>The secret, which no other object uses.</summary>
    private readonly byte[] _secret;

    /// <summary>Initializes a new instance of the <see cref="StoredCredential"/> class with a password, which is stored as UTF-16.</summary>
    /// <param name="targetName">The unique name, for example <c>Company.Product/server</c>.</param>
    /// <param name="userName">The user name, or null.</param>
    /// <param name="password">The password, up to 1280 characters.</param>
    /// <exception cref="ArgumentException">The name is null, empty or white space, or the password is null.</exception>
    public StoredCredential(string targetName, string? userName, string password)
        : this(targetName, Encoding.Unicode.GetBytes(password ?? throw new ArgumentNullException(nameof(password))), userName) =>
        Throw.IfNullOrWhiteSpace(targetName, nameof(targetName));

    /// <summary>Initializes a new instance of the <see cref="StoredCredential"/> class with secret bytes.</summary>
    /// <param name="targetName">The unique name, for example <c>Company.Product/server</c>.</param>
    /// <param name="userName">The user name, or null.</param>
    /// <param name="secret">The secret, up to 2560 bytes. It is copied.</param>
    /// <exception cref="ArgumentException">The name is null, empty or white space, or the secret is null.</exception>
    public StoredCredential(string targetName, string? userName, byte[] secret)
        : this(targetName, [.. secret ?? throw new ArgumentNullException(nameof(secret))], userName) =>
        Throw.IfNullOrWhiteSpace(targetName, nameof(targetName));

    /// <summary>Initializes a new instance of the <see cref="StoredCredential"/> class that owns its secret. Windows can return names that the public constructors reject.</summary>
    /// <param name="targetName">The unique name.</param>
    /// <param name="ownedSecret">The secret, which is not copied.</param>
    /// <param name="userName">The user name, or null.</param>
    private StoredCredential(string targetName, byte[] ownedSecret, string? userName)
    {
        TargetName = targetName;
        UserName = userName;
        _secret = ownedSecret;
    }

    /// <summary>Gets the unique name. Windows ignores its case.</summary>
    public string TargetName { get; }

    /// <summary>Gets the user name, or null.</summary>
    public string? UserName { get; }

    /// <summary>Gets the kind of credential. Windows can return kinds that this enumeration does not name, for example certificates.</summary>
    public CredentialKind Kind { get; init; } = CredentialKind.Generic;

    /// <summary>Gets how long Windows keeps the credential.</summary>
    public CredentialPersistence Persistence { get; init; } = CredentialPersistence.LocalMachine;

    /// <summary>Gets the comment, up to 256 characters, or null.</summary>
    public string? Comment { get; init; }

    /// <summary>Gets when the credential was last written, or null before it is stored.</summary>
    public DateTimeOffset? LastWritten { get; internal init; }

    /// <summary>Copies the secret. Clear the array after use, for example with <see cref="Array.Clear(Array, int, int)"/>.</summary>
    /// <returns>The secret bytes. The array is empty for a domain password that was read.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte[] GetSecret() => [.. _secret];

    /// <summary>Reads the secret as UTF-16 text. The text stays in memory until the garbage collector frees it.</summary>
    /// <returns>The password.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string GetPassword() => Encoding.Unicode.GetString(_secret);

    /// <inheritdoc />
    public override string ToString() => TargetName;

    /// <summary>Creates a credential from the fields that Windows returned. It takes over their secret, so that no second copy stays in memory.</summary>
    /// <param name="data">The fields.</param>
    /// <returns>The credential.</returns>
    internal static StoredCredential Create(CredentialData data) => new(data.TargetName, data.Secret, data.UserName)
    {
        Kind = (CredentialKind)data.Type,
        Persistence = (CredentialPersistence)data.Persist,
        Comment = data.Comment,
        LastWritten = data.LastWritten > 0 ? DateTimeOffset.FromFileTime(data.LastWritten) : null,
    };
}
