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

/// <summary>Shows the Windows dialog that asks for a user name and a password.</summary>
/// <remarks>
/// The dialog blocks the calling thread until the user answers, so call it on the thread of the owner window. It needs an interactive
/// session: a service cannot show it. The library does not check the credentials. To ask again after a failed sign-in, set
/// <see cref="CredentialPromptOptions.PreviousError"/>. The dialog offers no smart card and no Windows Hello, because they give no password.
/// The library clears its packed copies of the password before it returns.
/// </remarks>
public static class CredentialPrompt
{
    /// <summary>The code of ERROR_CANCELLED.</summary>
    private const int ErrorCancelled = 1223;

    /// <summary>The flag CREDUIWIN_GENERIC, which returns the user name and the password as plain text.</summary>
    private const uint Generic = 0x1;

    /// <summary>The flag CREDUIWIN_CHECKBOX.</summary>
    private const uint SaveOption = 0x2;

    /// <summary>The dialog functions of Windows.</summary>
    private static readonly WindowsCredentialPromptApi Api = new();

    /// <summary>Shows the dialog without an owner and waits for the user.</summary>
    /// <param name="options">The settings of the dialog.</param>
    /// <returns>The credentials, or null when the user canceled.</returns>
    /// <exception cref="ArgumentNullException">The settings are null.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot show the dialog, for example without a desktop.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CredentialPromptResult? Show(CredentialPromptOptions options) => Show(Api, options, 0);

    /// <summary>Shows the dialog in front of a window and waits for the user.</summary>
    /// <param name="options">The settings of the dialog.</param>
    /// <param name="ownerHandle">The window that owns the dialog, or zero. The user cannot use this window while the dialog is open.</param>
    /// <returns>The credentials, or null when the user canceled.</returns>
    /// <exception cref="ArgumentNullException">The settings are null.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot show the dialog, for example without a desktop.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CredentialPromptResult? Show(CredentialPromptOptions options, IntPtr ownerHandle) => Show(Api, options, ownerHandle);

    /// <summary>Shows the dialog and converts its answer.</summary>
    /// <param name="api">The dialog functions.</param>
    /// <param name="options">The settings of the dialog.</param>
    /// <param name="ownerHandle">The window that owns the dialog, or zero.</param>
    /// <returns>The credentials, or null when the user canceled.</returns>
    internal static CredentialPromptResult? Show(ICredentialPromptApi api, CredentialPromptOptions options, nint ownerHandle)
    {
        Throw.IfNull(options, nameof(options));
        byte[] input = [];
        if (options.UserName is { } userName)
        {
            Check(api.Pack(userName, out input));
        }

        var isSaveSelected = options.IsSaveSelected;
        var request = new CredentialPromptRequest(options.Caption, options.Message, options.PreviousError, input);
        var error = api.Prompt(ownerHandle, request, options.ShowsSaveOption ? Generic | SaveOption : Generic, ref isSaveSelected, out var output);
        if (error == ErrorCancelled)
        {
            return null;
        }

        Check(error);
        error = api.Unpack(output, out var fields);
        Array.Clear(output, 0, output.Length);
        Check(error);
        return new(fields.UserName, fields.Domain.Length == 0 ? null : fields.Domain, fields.Password, options.ShowsSaveOption && isSaveSelected);
    }

    /// <summary>Reports a failed call.</summary>
    /// <param name="error">The Windows error, or zero.</param>
    /// <exception cref="NativeWin32Exception">The call failed.</exception>
    private static void Check(int error)
    {
        if (error != 0)
        {
            throw new NativeWin32Exception(error);
        }
    }
}
