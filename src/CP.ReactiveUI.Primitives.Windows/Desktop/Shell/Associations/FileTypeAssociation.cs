// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Describes a file type that an application opens.</summary>
/// <param name="extension">
/// The file name extension with its period, for example <c>.contoso</c>. It has no second period, because Windows uses only the part of a file
/// name after the last one.
/// </param>
/// <param name="programId">
/// The programmatic identifier of the file type, for example <c>Contoso.Document.1</c>. It must be unique on every computer, because Windows
/// uses it as the name of a registry key.
/// </param>
/// <param name="description">The name of the file type that Explorer shows, for example <c>Contoso Document</c>.</param>
/// <exception cref="ArgumentNullException">A value is <see langword="null"/>.</exception>
/// <exception cref="ArgumentException">
/// The extension does not start with its only period, the identifier has no period between two names, the description is empty, or a value has a
/// character that is not allowed.
/// </exception>
[DebuggerDisplay("{Extension}: {ProgramId}")]
public sealed class FileTypeAssociation(string extension, string programId, string description)
{
    /// <summary>Gets the file name extension with its period.</summary>
    public string Extension { get; } = AssociationName.ValidateExtension(extension, nameof(extension));

    /// <summary>Gets the programmatic identifier of the file type.</summary>
    public string ProgramId { get; } = AssociationName.ValidateProgramId(programId, nameof(programId));

    /// <summary>Gets the name of the file type.</summary>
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
    /// Gets the arguments of the program. Windows replaces <c>%1</c> with the path of the file. The default is <c>%1</c> alone. Each argument is
    /// written in quotation marks.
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
