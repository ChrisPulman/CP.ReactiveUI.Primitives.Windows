// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>The credentials that the user entered. The text form never contains the password.</summary>
[DebuggerDisplay("{UserName}")]
public sealed class CredentialPromptResult
{
    /// <summary>Initializes a new instance of the <see cref="CredentialPromptResult"/> class.</summary>
    /// <param name="userName">The user name.</param>
    /// <param name="domainName">The domain, or null.</param>
    /// <param name="password">The password.</param>
    /// <param name="isSaveSelected">Whether the user wants to remember the credentials.</param>
    internal CredentialPromptResult(string userName, string? domainName, string password, bool isSaveSelected)
    {
        UserName = userName;
        DomainName = domainName;
        Password = password;
        IsSaveSelected = isSaveSelected;
    }

    /// <summary>Gets the user name as the user entered it.</summary>
    public string UserName { get; }

    /// <summary>Gets the domain when Windows separated it from the user name, or null.</summary>
    public string? DomainName { get; }

    /// <summary>Gets the password. It is a <see cref="string"/>, which cannot be cleared, so it stays in memory until some time after its last use.</summary>
    public string Password { get; }

    /// <summary>Gets a value indicating whether the user wants to remember the credentials. Windows does not store them; use <see cref="CredentialStore"/>.</summary>
    public bool IsSaveSelected { get; }
}
