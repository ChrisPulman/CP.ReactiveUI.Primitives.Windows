// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Moves secrets out of native memory, because Windows does not clear the memory that it frees.</summary>
internal static class NativeSecret
{
    /// <summary>Copies a secret and clears its source.</summary>
    /// <param name="source">The native memory, which the caller frees afterwards. It can be empty.</param>
    /// <returns>The copy.</returns>
    internal static byte[] Move(Span<byte> source)
    {
        var copy = source.ToArray();
        source.Clear();
        return copy;
    }
}
