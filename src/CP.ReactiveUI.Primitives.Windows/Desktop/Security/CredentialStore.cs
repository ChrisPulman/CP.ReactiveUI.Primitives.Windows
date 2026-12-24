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

/// <summary>Stores and reads the credentials of the current user in Windows Credential Manager.</summary>
/// <remarks>
/// Windows encrypts the credentials for the user, and every program of the user can read them. Each Windows account has its own store, so
/// a service sees the credentials of its account. An account without a loaded profile, for example in some network logons, gets the
/// Windows error 1312. The calls run on the calling thread, and need no window and no message loop. Windows does not report changes of
/// credentials, so there is no stream. The class clears its temporary copies of a secret; see <see cref="StoredCredential"/> for the
/// copy that stays in memory.
/// </remarks>
public static class CredentialStore
{
    /// <summary>The code of ERROR_NOT_FOUND.</summary>
    private const int ErrorNotFound = 1168;

    /// <summary>The credential functions of Windows.</summary>
    private static readonly WindowsCredentialApi Api = new();

    /// <summary>Stores a credential. It replaces a credential with the same name and kind.</summary>
    /// <param name="credential">The credential.</param>
    /// <exception cref="ArgumentNullException">The credential is null.</exception>
    /// <exception cref="NativeWin32Exception">Windows did not store it, for example because a value is too long.</exception>
    /// <remarks>
    /// Windows accepts 2560 bytes for the secret, 32767 characters for the name of a generic credential, 337 characters for the name of a
    /// domain password, 513 characters for the user name, and 256 characters for the comment.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Write(StoredCredential credential) => Write(Api, credential);

    /// <summary>Reads a generic credential.</summary>
    /// <param name="targetName">The unique name. Case is ignored.</param>
    /// <returns>The credential, or null when it does not exist.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the credential.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static StoredCredential? Read(string targetName) => Read(Api, targetName, CredentialKind.Generic);

    /// <summary>Reads a credential.</summary>
    /// <param name="targetName">The unique name. Case is ignored.</param>
    /// <param name="kind">The kind of credential.</param>
    /// <returns>The credential, or null when it does not exist. A domain password comes without its secret.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the credential.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static StoredCredential? Read(string targetName, CredentialKind kind) => Read(Api, targetName, kind);

    /// <summary>Lists all credentials of the user with their secrets. The list also contains credentials of other programs.</summary>
    /// <returns>The credentials.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the credentials.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<StoredCredential> GetCredentials() => ReadAll(Api, null);

    /// <summary>Lists the credentials of the user whose names start with a text.</summary>
    /// <param name="filter">A name prefix followed by <c>*</c>.</param>
    /// <returns>The credentials, or an empty list when none matches.</returns>
    /// <exception cref="ArgumentException">The filter is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the credentials, or the filter is not valid.</exception>
    public static IReadOnlyList<StoredCredential> GetCredentials(string filter)
    {
        Throw.IfNullOrWhiteSpace(filter, nameof(filter));
        return ReadAll(Api, filter);
    }

    /// <summary>Deletes a generic credential.</summary>
    /// <param name="targetName">The unique name. Case is ignored.</param>
    /// <returns><see langword="false"/> when it does not exist.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot delete the credential.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Delete(string targetName) => Delete(Api, targetName, CredentialKind.Generic);

    /// <summary>Deletes a credential.</summary>
    /// <param name="targetName">The unique name. Case is ignored.</param>
    /// <param name="kind">The kind of credential.</param>
    /// <returns><see langword="false"/> when it does not exist.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot delete the credential.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Delete(string targetName, CredentialKind kind) => Delete(Api, targetName, kind);

    /// <summary>Stores a credential.</summary>
    /// <param name="api">The credential functions.</param>
    /// <param name="credential">The credential.</param>
    internal static void Write(ICredentialApi api, StoredCredential credential)
    {
        Throw.IfNull(credential, nameof(credential));
        var secret = credential.GetSecret();
        try
        {
            _ = Check(
                api.Write(new((uint)credential.Kind, credential.TargetName, credential.Comment, 0, secret, (uint)credential.Persistence, credential.UserName)),
                false);
        }
        finally
        {
            Array.Clear(secret, 0, secret.Length);
        }
    }

    /// <summary>Reads a credential.</summary>
    /// <param name="api">The credential functions.</param>
    /// <param name="targetName">The unique name.</param>
    /// <param name="kind">The kind of credential.</param>
    /// <returns>The credential, or null when it does not exist.</returns>
    internal static StoredCredential? Read(ICredentialApi api, string targetName, CredentialKind kind)
    {
        Throw.IfNullOrWhiteSpace(targetName, nameof(targetName));
        return Check(api.Read(targetName, (uint)kind, out var data), true) ? Create(data) : null;
    }

    /// <summary>Lists credentials.</summary>
    /// <param name="api">The credential functions.</param>
    /// <param name="filter">A name prefix followed by <c>*</c>, or null for all credentials.</param>
    /// <returns>The credentials.</returns>
    internal static StoredCredential[] ReadAll(ICredentialApi api, string? filter) =>
        Check(api.Enumerate(filter, out var credentials), true) ? Array.ConvertAll(credentials, Create) : [];

    /// <summary>Deletes a credential.</summary>
    /// <param name="api">The credential functions.</param>
    /// <param name="targetName">The unique name.</param>
    /// <param name="kind">The kind of credential.</param>
    /// <returns><see langword="false"/> when it does not exist.</returns>
    internal static bool Delete(ICredentialApi api, string targetName, CredentialKind kind)
    {
        Throw.IfNullOrWhiteSpace(targetName, nameof(targetName));
        return Check(api.Delete(targetName, (uint)kind), true);
    }

    /// <summary>Tells whether a call succeeded.</summary>
    /// <param name="error">The Windows error of the call, or zero.</param>
    /// <param name="allowsNotFound">Whether a missing credential is an expected result.</param>
    /// <returns><see langword="false"/> when the credential does not exist.</returns>
    /// <exception cref="NativeWin32Exception">The call failed.</exception>
    private static bool Check(int error, bool allowsNotFound) => error switch
    {
        0 => true,
        ErrorNotFound when allowsNotFound => false,
        _ => throw new NativeWin32Exception(error),
    };

    /// <summary>Creates a credential, and clears the secret of the native copy.</summary>
    /// <param name="data">The fields that Windows returned.</param>
    /// <returns>The credential.</returns>
    private static StoredCredential Create(CredentialData data)
    {
        StoredCredential credential = new(data.TargetName, data.UserName, data.Secret)
        {
            Kind = (CredentialKind)data.Type,
            Persistence = (CredentialPersistence)data.Persist,
            Comment = data.Comment,
            LastWritten = data.LastWritten > 0 ? DateTimeOffset.FromFileTime(data.LastWritten) : null,
        };
        Array.Clear(data.Secret, 0, data.Secret.Length);
        return credential;
    }
}
