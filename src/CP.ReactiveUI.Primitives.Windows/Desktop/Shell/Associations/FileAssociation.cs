// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>
/// Describes the application that opens a file type or a URI scheme for the current user. A value that Windows does not know is
/// <see langword="null"/>.
/// </summary>
[DebuggerDisplay("{Name}: {ApplicationName}")]
public sealed record FileAssociation
{
    /// <summary>Initializes a new instance of the <see cref="FileAssociation"/> class.</summary>
    internal FileAssociation()
    {
    }

    /// <summary>Gets the file name extension with its period, or the URI scheme.</summary>
    public string Name { get; internal init; } = string.Empty;

    /// <summary>Gets the programmatic identifier, for example <c>txtfilelegacy</c>. It is always <see langword="null"/> before Windows 10.</summary>
    public string? ProgramId { get; internal init; }

    /// <summary>Gets the name of the file type in the language of the user, for example <c>Text Document</c>.</summary>
    public string? TypeName { get; internal init; }

    /// <summary>Gets the name of the application.</summary>
    public string? ApplicationName { get; internal init; }

    /// <summary>Gets the path of the program. It can be <see langword="null"/> for an application of the Microsoft Store.</summary>
    public string? ExecutablePath { get; internal init; }

    /// <summary>Gets the command line with its placeholders. It can be <see langword="null"/> for an application of the Microsoft Store.</summary>
    public string? Command { get; internal init; }

    /// <summary>Gets the MIME type.</summary>
    public string? ContentType { get; internal init; }

    /// <summary>Gets the location of the icon: a path, and an index after a comma. An application of the Microsoft Store has a resource name here.</summary>
    public string? IconLocation { get; internal init; }

    /// <summary>
    /// Gets the Application User Model ID of the application, which applications of the Microsoft Store always have. It is always
    /// <see langword="null"/> before Windows 10.
    /// </summary>
    public string? ApplicationUserModelId { get; internal init; }
}
