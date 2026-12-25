// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security.Credentials;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the credential dialog of Windows.</summary>
internal static class CredentialPromptNative
{
    /// <summary>Shows the dialog and waits for the user.</summary>
    /// <param name="owner">The window that owns the dialog, or zero.</param>
    /// <param name="request">The content of the dialog.</param>
    /// <param name="flags">The CREDUIWIN values.</param>
    /// <param name="isSaveSelected">The state of the check box. It receives the choice of the user.</param>
    /// <param name="output">Receives the packed credentials, which are empty after a failure.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Prompt(nint owner, in CredentialPromptRequest request, uint flags, ref bool isSaveSelected, out byte[] output)
    {
        fixed (char* caption = request.Caption.AsSpan())
        {
            fixed (char* message = request.Message.AsSpan())
            {
                fixed (byte* input = request.Input.AsSpan())
                {
                    CREDUI_INFOW info = new() { cbSize = (uint)sizeof(CREDUI_INFOW), hwndParent = new(owner), pszCaptionText = caption, pszMessageText = message };
                    uint package = 0;
                    void* buffer = null;
                    uint size = 0;
                    BOOL isChecked = isSaveSelected;
                    var error = PInvoke.CredUIPromptForWindowsCredentials(
                        &info,
                        unchecked((uint)request.PreviousError),
                        &package,
                        input,
                        (uint)request.Input.Length,
                        &buffer,
                        &size,
                        &isChecked,
                        (CREDUIWIN_FLAGS)flags);
                    output = NativeSecret.Move(new(buffer, checked((int)size)));
                    Marshal.FreeCoTaskMem((nint)buffer);
                    isSaveSelected = isChecked;
                    return unchecked((int)error);
                }
            }
        }
    }

    /// <summary>Packs a user name and a password in the form that the dialog reads.</summary>
    /// <param name="userName">The user name.</param>
    /// <param name="password">The password.</param>
    /// <param name="packed">Receives the packed credential, which is empty after a failure.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Pack(string userName, string password, out byte[] packed)
    {
        // The function needs a pointer for each text. A pinned span of an empty text would give null, but the reference to its start is never null.
        fixed (char* user = &MemoryMarshal.GetReference(userName.AsSpan()))
        {
            fixed (char* secret = &MemoryMarshal.GetReference(password.AsSpan()))
            {
                // The first call always fails, because there is no buffer. It returns the size, or zero when the name is not valid.
                uint size = 0;
                _ = PInvoke.CredPackAuthenticationBuffer(default, user, secret, null, &size);
                packed = new byte[size];
                fixed (byte* buffer = packed.AsSpan())
                {
                    return ToError(PInvoke.CredPackAuthenticationBuffer(default, user, secret, buffer, &size));
                }
            }
        }
    }

    /// <summary>Unpacks a credential of the dialog.</summary>
    /// <param name="packed">The packed credential.</param>
    /// <param name="fields">Receives the user name, the domain and the password, which are empty after a failure.</param>
    /// <returns>The Windows error, or zero.</returns>
    internal static unsafe int Unpack(byte[] packed, out (string UserName, string Domain, string Password) fields)
    {
        fixed (byte* buffer = packed.AsSpan())
        {
            // The first call always fails, because there are no buffers. It returns the lengths. One character more keeps every text terminated.
            uint userLength = 0;
            uint domainLength = 0;
            uint passwordLength = 0;
            var size = (uint)packed.Length;
            _ = PInvoke.CredUnPackAuthenticationBuffer(default, buffer, size, default, &userLength, default, &domainLength, default, &passwordLength);
            userLength++;
            domainLength++;
            passwordLength++;
            var user = new char[userLength];
            var domain = new char[domainLength];
            var password = new char[passwordLength];
            fixed (char* userText = user.AsSpan())
            {
                fixed (char* domainText = domain.AsSpan())
                {
                    fixed (char* passwordText = password.AsSpan())
                    {
                        var error = ToError(PInvoke.CredUnPackAuthenticationBuffer(
                            default,
                            buffer,
                            size,
                            userText,
                            &userLength,
                            domainText,
                            &domainLength,
                            passwordText,
                            &passwordLength));
                        fields = (new(userText), new(domainText), new(passwordText));
                        Array.Clear(password, 0, password.Length);
                        return error;
                    }
                }
            }
        }
    }

    /// <summary>Gets the error of a call. A failure without an error must not look like a success, so it becomes ERROR_INVALID_FUNCTION.</summary>
    /// <param name="succeeded">Whether the call succeeded.</param>
    /// <returns>The Windows error, or zero.</returns>
    private static int ToError(bool succeeded) => succeeded ? 0 : Math.Max(Marshal.GetLastWin32Error(), 1);
}
