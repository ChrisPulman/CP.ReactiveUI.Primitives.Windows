// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>The settings of the credential dialog.</summary>
[DebuggerDisplay("{Caption}: {UserName}")]
public sealed class CredentialPromptOptions
{
    /// <summary>Gets the title, up to 128 characters, or null for the title of Windows.</summary>
    public string? Caption { get; init; }

    /// <summary>Gets the text above the fields, up to 1024 characters, or null.</summary>
    public string? Message { get; init; }

    /// <summary>Gets the user name to show at the start, or null.</summary>
    public string? UserName { get; init; }

    /// <summary>Gets the Windows error of the last sign-in, whose text the dialog shows, or zero. For example, 1326 is a wrong user name or password.</summary>
    public int PreviousError { get; init; }

    /// <summary>Gets a value indicating whether the dialog shows the check box to remember the credentials.</summary>
    public bool ShowsSaveOption { get; init; }

    /// <summary>Gets a value indicating whether the check box is selected at the start.</summary>
    public bool IsSaveSelected { get; init; }
}
