// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Security.Credentials;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the credential functions of Windows. Every function returns the Windows error, or zero.</summary>
internal static class CredentialNative
{
    /// <summary>The number of bits of the lower part of a FILETIME.</summary>
    private const int LowPartBits = 32;

    /// <summary>Stores a credential, and replaces one with the same name and type.</summary>
    /// <param name="credential">The credential.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Write(in CredentialData credential)
    {
        fixed (char* target = credential.TargetName.AsSpan())
        {
            fixed (char* comment = credential.Comment.AsSpan())
            {
                fixed (char* user = credential.UserName.AsSpan())
                {
                    fixed (byte* secret = credential.Secret.AsSpan())
                    {
                        CREDENTIALW native = new()
                        {
                            Type = (CRED_TYPE)credential.Type,
                            TargetName = target,
                            Comment = comment,
                            CredentialBlobSize = (uint)credential.Secret.Length,
                            CredentialBlob = secret,
                            Persist = (CRED_PERSIST)credential.Persist,
                            UserName = user,
                        };
                        return ToError(PInvoke.CredWrite(&native, 0));
                    }
                }
            }
        }
    }

    /// <summary>Reads a credential.</summary>
    /// <param name="targetName">The unique name.</param>
    /// <param name="type">The CRED_TYPE value.</param>
    /// <param name="credential">Receives the credential.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Read(string targetName, uint type, out CredentialData credential)
    {
        CREDENTIALW* native;
        fixed (char* target = targetName.AsSpan())
        {
            if (!PInvoke.CredRead(target, (CRED_TYPE)type, 0, &native))
            {
                credential = default;
                return Marshal.GetLastWin32Error();
            }
        }

        credential = Take(native);
        PInvoke.CredFree(native);
        return 0;
    }

    /// <summary>Reads all credentials that match a filter.</summary>
    /// <param name="filter">A name prefix followed by an asterisk, or null for all credentials.</param>
    /// <param name="credentials">Receives the credentials.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Enumerate(string? filter, out CredentialData[] credentials)
    {
        uint count;
        CREDENTIALW** native;
        fixed (char* pattern = filter.AsSpan())
        {
            if (!PInvoke.CredEnumerate(pattern, default, &count, &native))
            {
                credentials = [];
                return Marshal.GetLastWin32Error();
            }
        }

        credentials = new CredentialData[count];
        for (var index = 0; index < credentials.Length; index++)
        {
            credentials[index] = Take(native[index]);
        }

        PInvoke.CredFree(native);
        return 0;
    }

    /// <summary>Deletes a credential.</summary>
    /// <param name="targetName">The unique name.</param>
    /// <param name="type">The CRED_TYPE value.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Delete(string targetName, uint type)
    {
        fixed (char* target = targetName.AsSpan())
        {
            return ToError(PInvoke.CredDelete(target, (CRED_TYPE)type, 0));
        }
    }

    /// <summary>Gets the error of a call.</summary>
    /// <param name="succeeded">Whether the call succeeded.</param>
    /// <returns>The Windows error, or zero.</returns>
    private static int ToError(bool succeeded) => succeeded ? 0 : Marshal.GetLastWin32Error();

    /// <summary>Copies a native credential, and clears its secret, because Windows does not clear the memory that it frees.</summary>
    /// <param name="native">The native credential.</param>
    /// <returns>The managed fields.</returns>
    private static unsafe CredentialData Take(CREDENTIALW* native)
    {
        Span<byte> secret = new(native->CredentialBlob, checked((int)native->CredentialBlobSize));
        CredentialData credential = new(
            (uint)native->Type,
            native->TargetName.ToString(),
            native->Comment.ToString(),
            ((long)native->LastWritten.dwHighDateTime << LowPartBits) | unchecked((uint)native->LastWritten.dwLowDateTime),
            secret.ToArray(),
            (uint)native->Persist,
            native->UserName.ToString());
        secret.Clear();
        return credential;
    }
}
