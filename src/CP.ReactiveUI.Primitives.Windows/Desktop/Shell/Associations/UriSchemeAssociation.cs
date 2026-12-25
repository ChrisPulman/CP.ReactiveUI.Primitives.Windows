// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Describes a URI scheme that an application opens.</summary>
/// <param name="scheme">The scheme without the colon, for example <c>contoso</c>.</param>
/// <param name="programId">
/// The programmatic identifier of the scheme, for example <c>Contoso.Link.1</c>. It must be unique on every computer, because Windows uses it as
/// the name of a registry key. So it cannot be the scheme itself.
/// </param>
/// <param name="description">The name that Windows shows, for example <c>Contoso Link</c>.</param>
/// <exception cref="ArgumentNullException">A value is <see langword="null"/>.</exception>
/// <exception cref="ArgumentException">
/// The scheme does not start with a letter, the identifier has no period between two names, the description is empty, or a value has a character
/// that is not allowed.
/// </exception>
/// <remarks>Every web page and every program can open an address of the scheme. So treat the address as text that you do not trust.</remarks>
[DebuggerDisplay("{Scheme}: {ProgramId}")]
public sealed class UriSchemeAssociation(string scheme, string programId, string description)
{
    /// <summary>Gets the scheme without the colon.</summary>
    public string Scheme { get; } = AssociationName.ValidateScheme(scheme, nameof(scheme));

    /// <summary>Gets the programmatic identifier of the scheme.</summary>
    public string ProgramId { get; } = AssociationName.ValidateProgramId(programId, nameof(programId));

    /// <summary>Gets the name that Windows shows.</summary>
    public string Description { get; } = AssociationName.ValidateText(description, nameof(description));

    /// <summary>
    /// Gets the icon as a path, and an index after a comma, for example <c>C:\Contoso\Editor.exe,1</c>. <see langword="null"/> means the first
    /// icon of the program.
    /// </summary>
    /// <exception cref="ArgumentException">The value is empty, has only white space, or contains a null character.</exception>
    public string? IconLocation
    {
        get;
        init => field = value is null ? null : AssociationName.ValidateText(value, nameof(value));
    }

    /// <summary>
    /// Gets the arguments of the program. Windows replaces <c>%1</c> with the address and does not change quotation marks in it, so a hostile
    /// address can add arguments. The default is <c>%1</c> alone. Each argument is written in quotation marks.
    /// </summary>
    /// <exception cref="ArgumentNullException">The list is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is <see langword="null"/> or contains a null character.</exception>
    public IReadOnlyList<string> Arguments
    {
        get;
        init
        {
            _ = AssociationName.JoinArguments(value, nameof(value));
            field = [.. value];
        }
    }
    = ["%1"];
}
