// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Builds command lines that Windows programs split into the same arguments again.</summary>
/// <remarks>
/// The rules are those of the Microsoft C runtime, of .NET and of the Windows function <c>CommandLineToArgvW</c>. The command processor
/// <c>cmd.exe</c> and batch files (<c>.bat</c>, <c>.cmd</c>) follow other rules. Do not pass text that you do not trust to them.
/// </remarks>
public static class CommandLineArguments
{
    /// <summary>The characters that split arguments or start a quoted part.</summary>
    private static readonly char[] SpecialCharacters = [' ', '\t', '\n', '\v', '"'];

    /// <summary>Joins arguments to a command line. Arguments with white space or quotes, and empty ones, are quoted.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The command line, which is empty without arguments.</returns>
    /// <exception cref="ArgumentNullException">The list is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is <see langword="null"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Join(params string[] arguments) => Join(arguments, alwaysQuote: false);

    /// <summary>Joins arguments to a command line.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="alwaysQuote">
    /// Whether to quote every argument. A command template needs this, because the text that Windows puts in place of <c>%1</c> can have a space.
    /// </param>
    /// <returns>The command line, which is empty without arguments.</returns>
    /// <exception cref="ArgumentNullException">The list is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is <see langword="null"/>.</exception>
    internal static string Join(IEnumerable<string> arguments, bool alwaysQuote)
    {
        Throw.IfNull(arguments, nameof(arguments));
        var line = new StringBuilder();
        foreach (var argument in arguments)
        {
            if (argument is null)
            {
                throw new ArgumentException("An argument is null.", nameof(arguments));
            }

            if (line.Length > 0)
            {
                _ = line.Append(' ');
            }

            if (alwaysQuote || argument.Length == 0 || argument.IndexOfAny(SpecialCharacters) >= 0)
            {
                AppendQuoted(line, argument);
            }
            else
            {
                _ = line.Append(argument);
            }
        }

        return line.ToString();
    }

    /// <summary>
    /// Appends a quoted argument. A backslash is a normal character, except directly before a quote: there each one is doubled, and
    /// one more marks a quote that belongs to the argument.
    /// </summary>
    /// <param name="line">The command line.</param>
    /// <param name="argument">The argument.</param>
    private static void AppendQuoted(StringBuilder line, string argument)
    {
        _ = line.Append('"');
        var backslashes = 0;
        foreach (var character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
                continue;
            }

            _ = line.Append('\\', character == '"' ? backslashes + backslashes + 1 : backslashes).Append(character);
            backslashes = 0;
        }

        _ = line.Append('\\', backslashes + backslashes).Append('"');
    }
}
