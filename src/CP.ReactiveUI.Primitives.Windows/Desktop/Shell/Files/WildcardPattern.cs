// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Compares names with patterns in which <c>*</c> stands for any characters and <c>?</c> for one character.</summary>
internal static class WildcardPattern
{
    /// <summary>The pattern that matches every name in Windows, also one without a period.</summary>
    private const string EveryName = "*.*";

    /// <summary>Decides whether a name matches a pattern. Case is ignored.</summary>
    /// <param name="name">The name.</param>
    /// <param name="pattern">The pattern.</param>
    /// <returns><see langword="true"/> when the complete name matches.</returns>
    internal static bool IsMatch(ReadOnlySpan<char> name, string pattern)
    {
        var position = 0;
        var next = string.Equals(pattern, EveryName, StringComparison.Ordinal) ? pattern.Length - 1 : 0;

        // After a star the rest of the pattern is tried at each position of the name. Only the last star needs another try.
        var star = -1;
        var starPosition = 0;
        while (position < name.Length)
        {
            var expected = next < pattern.Length ? pattern[next] : default;
            if (expected == '*')
            {
                star = next;
                starPosition = position;
                next++;
            }
            else if (IsSame(name[position], expected))
            {
                position++;
                next++;
            }
            else if (star < 0)
            {
                return false;
            }
            else
            {
                starPosition++;
                position = starPosition;
                next = star + 1;
            }
        }

        return pattern.AsSpan(next).TrimStart('*').IsEmpty;
    }

    /// <summary>Compares one character.</summary>
    /// <param name="actual">The character of the name.</param>
    /// <param name="expected">The character of the pattern, or the null character after its end, which no name contains.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsSame(char actual, char expected) => expected == '?' || char.ToUpperInvariant(actual) == char.ToUpperInvariant(expected);
}
