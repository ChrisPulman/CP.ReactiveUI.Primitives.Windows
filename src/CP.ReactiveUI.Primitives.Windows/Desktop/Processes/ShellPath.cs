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
    /// <returns><see langword="true"/> for a path that does not start at the current directory.</returns>
    internal static bool IsRooted(string target) => target[0] is '\\' or '/' || (target.Length > 1 && target[1] == ':');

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

#if NETFRAMEWORK
    /// <summary>Gets a path that no file can have.</summary>
    /// <param name="path">The refused path.</param>
    /// <returns>The path below the current directory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetMissingPath(string path) => string.Concat(Environment.CurrentDirectory, @"\", path);
#endif
}
