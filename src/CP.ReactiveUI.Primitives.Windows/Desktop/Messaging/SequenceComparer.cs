// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Compares two lists by their items and order.</summary>
/// <typeparam name="T">The item type.</typeparam>
internal sealed class SequenceComparer<T> : IEqualityComparer<IReadOnlyList<T>>
{
    /// <summary>Gets the shared comparer.</summary>
    internal static SequenceComparer<T> Instance { get; } = new();

    /// <inheritdoc />
    public bool Equals(IReadOnlyList<T>? x, IReadOnlyList<T>? y) => x is null || y is null ? ReferenceEquals(x, y) : x.SequenceEqual(y);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(IReadOnlyList<T> obj) => obj.Count;
}
