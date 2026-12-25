// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Checks the names of file types and URI schemes.</summary>
internal static class AssociationName
{
    /// <summary>The characters that no extension can have. Control characters are among them.</summary>
    private static readonly char[] ForbiddenCharacters = [.. Path.GetInvalidFileNameChars(), ' '];

    /// <summary>Checks whether a name is meant as an extension.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> for an extension, and <see langword="false"/> for a URI scheme.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsExtension(string name) => name.Length > 0 && name[0] == '.';

    /// <summary>Checks an extension.</summary>
    /// <param name="extension">The extension with its period.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The same extension.</returns>
    /// <exception cref="ArgumentNullException">The extension is null.</exception>
    /// <exception cref="ArgumentException">
    /// The extension does not start with its only period, has no other character, or has a character that is not allowed.
    /// </exception>
    internal static string ValidateExtension(string extension, string parameterName)
    {
        Throw.IfNullOrWhiteSpace(extension, parameterName);
        if (extension.LastIndexOf('.') != 0 || extension.Length == 1)
        {
            throw new ArgumentException("An extension is one period and a name. Windows uses only the part of a file name after the last period.", parameterName);
        }

        return extension.IndexOfAny(ForbiddenCharacters) < 0
            ? extension
            : throw new ArgumentException("An extension has no space and no character that a file name cannot have.", parameterName);
    }

    /// <summary>Checks a URI scheme.</summary>
    /// <param name="scheme">The scheme without the colon.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The same scheme.</returns>
    /// <exception cref="ArgumentNullException">The scheme is null.</exception>
    /// <exception cref="ArgumentException">The scheme does not start with a letter, or has a character that is not allowed.</exception>
    internal static string ValidateScheme(string scheme, string parameterName)
    {
        Throw.IfNullOrWhiteSpace(scheme, parameterName);
        return Uri.CheckSchemeName(scheme)
            ? scheme
            : throw new ArgumentException("A URI scheme starts with a letter and has only letters, digits, plus signs, hyphens and periods.", parameterName);
    }

    /// <summary>Checks a programmatic identifier. The period inside keeps it apart from the keys of extensions and of URI schemes without a period.</summary>
    /// <param name="programId">The identifier.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The same identifier.</returns>
    /// <exception cref="ArgumentNullException">The identifier is null.</exception>
    /// <exception cref="ArgumentException">The identifier has no period inside, white space, or a character that is not allowed.</exception>
    internal static string ValidateProgramId(string programId, string parameterName)
    {
        Throw.IfNullOrWhiteSpace(programId, parameterName);
        var period = programId.IndexOf('.');
        return period > 0 && period < programId.Length - 1 && programId.IndexOfAny(ForbiddenCharacters) < 0
            ? programId
            : throw new ArgumentException("A programmatic identifier has a period between two names and no space, for example Contoso.Document.1.", parameterName);
    }

    /// <summary>Checks a text that Windows shows or reads.</summary>
    /// <param name="text">The text.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The same text.</returns>
    /// <exception cref="ArgumentNullException">The text is null.</exception>
    /// <exception cref="ArgumentException">The text is empty, has only white space, or contains a null character.</exception>
    internal static string ValidateText(string text, string parameterName)
    {
        Throw.IfNullOrWhiteSpace(text, parameterName);
        ShellPath.ThrowIfCut(text, parameterName);
        return text;
    }

    /// <summary>Joins the arguments of a command.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The arguments, each in quotation marks.</returns>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    /// <exception cref="ArgumentException">An argument is null or contains a null character.</exception>
    internal static string JoinArguments(IReadOnlyList<string> arguments, string parameterName)
    {
        Throw.IfNull(arguments, parameterName);
        var line = CommandLineArguments.Join(arguments, alwaysQuote: true);
        ShellPath.ThrowIfCut(line, parameterName);
        return line;
    }
}
