// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Prepares paths and texts for the shell functions.</summary>
internal static class ShellPath
{
    /// <summary>The length of a drive without a separator, for example <c>C:</c>.</summary>
    private const int DriveLength = 2;

    /// <summary>Gets the full path of a file or folder.</summary>
    /// <param name="path">The path. A relative path starts at the current directory.</param>
    /// <returns>The full path. It starts with a drive or a share, so Windows never takes it for an address.</returns>
    /// <exception cref="ArgumentException">The path contains a null character.</exception>
    internal static string GetFullPath(string path)
    {
        ThrowIfCut(path, nameof(path));
#if NETFRAMEWORK
        // .NET Framework refuses characters that no file name can have. Newer versions return a path of a file that does not exist.
        try
        {
            return Path.GetFullPath(path);
        }
        catch (ArgumentException)
        {
            return GetMissingPath(path);
        }
        catch (NotSupportedException)
        {
            return GetMissingPath(path);
        }
#else
        return Path.GetFullPath(path);
#endif
    }

    /// <summary>Checks whether a text starts with a drive, a share or a separator. Unlike the .NET method, it accepts every character.</summary>
    /// <param name="target">The text, which is not empty.</param>
    /// <returns><see langword="true"/> for a path. It can still need the current drive or the current directory of a drive.</returns>
    internal static bool IsRooted(string target) => IsSeparator(target[0]) || (target.Length > 1 && target[1] == ':');

    /// <summary>
    /// Checks whether a path starts with a drive and a separator, or with two separators as a network path does. Unlike the .NET methods, it accepts every
    /// character on .NET Framework too.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for a path that needs neither the current drive nor the current directory.</returns>
    internal static bool IsFullPath(string path) =>
        path.Length > DriveLength
        && (IsSeparator(path[0]) ? IsSeparator(path[1]) : path[1] == ':' && IsSeparator(path[DriveLength]) && path[0] is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z'));

    /// <summary>Throws when Windows would read only a part of a text, because it ends at the first null character.</summary>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <exception cref="ArgumentException">The text contains a null character.</exception>
    internal static void ThrowIfCut(string? text, string parameterName)
    {
        if (text.AsSpan().IndexOf('\0') >= 0)
        {
            throw new ArgumentException("The text contains a null character.", parameterName);
        }
    }

    /// <summary>Checks whether a character separates the parts of a path.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a backslash or a slash.</returns>
    private static bool IsSeparator(char character) => character is '\\' or '/';

#if NETFRAMEWORK
    /// <summary>Gets a path that no file can have.</summary>
    /// <param name="path">The refused path.</param>
    /// <returns>The path below the current directory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetMissingPath(string path) => string.Concat(Environment.CurrentDirectory, @"\", path);
#endif
}
