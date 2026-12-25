// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Selects files and folders by their name.</summary>
/// <param name="patterns">The patterns. An empty list matches every name.</param>
internal sealed class NameFilter(IReadOnlyList<string> patterns)
{
    /// <summary>The characters that separate folders.</summary>
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    /// <summary>Decides whether a name or a pattern contains a folder. No name on a drive does, so such a pattern would never match.</summary>
    /// <param name="name">The name or the pattern.</param>
    /// <returns><see langword="true"/> with a folder.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool ContainsFolder(string name) => name.IndexOfAny(Separators) >= 0;

    /// <summary>Decides whether the name at the end of a path matches one of the patterns.</summary>
    /// <param name="path">The path, or null or an empty text when Windows did not report it.</param>
    /// <returns><see langword="true"/> when the path has a name that matches.</returns>
    internal bool IsMatch(string? path)
    {
        if (path is not { Length: > 0 })
        {
            return false;
        }

        var name = path.AsSpan(path.LastIndexOf('\\') + 1);
        foreach (var pattern in patterns)
        {
            if (WildcardPattern.IsMatch(name, pattern))
            {
                return true;
            }
        }

        return patterns.Count == 0;
    }
}
