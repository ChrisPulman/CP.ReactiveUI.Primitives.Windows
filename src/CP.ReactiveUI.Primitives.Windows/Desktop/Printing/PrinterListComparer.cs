// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Compares two printer lists item by item.</summary>
internal sealed class PrinterListComparer : IEqualityComparer<IReadOnlyList<PrinterInfo>>
{
    /// <summary>Gets the shared comparer.</summary>
    internal static PrinterListComparer Instance { get; } = new();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(IReadOnlyList<PrinterInfo>? x, IReadOnlyList<PrinterInfo>? y) => AreEqual(x!, y!);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(IReadOnlyList<PrinterInfo> obj) => obj.Count;

    /// <summary>Compares two lists item by item.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="left">The first list.</param>
    /// <param name="right">The second list.</param>
    /// <returns>Whether both lists have equal items in the same order.</returns>
    internal static bool AreEqual<T>(IReadOnlyList<T> left, IReadOnlyList<T> right)
        where T : IEquatable<T>
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (!left[index].Equals(right[index]))
            {
                return false;
            }
        }

        return true;
    }
}
