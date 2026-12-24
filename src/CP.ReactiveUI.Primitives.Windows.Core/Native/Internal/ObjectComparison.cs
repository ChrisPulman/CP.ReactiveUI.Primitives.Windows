// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Internal;

/// <summary>Compares values with objects of an unknown type.</summary>
internal static class ObjectComparison
{
    /// <summary>Compares a value with an object.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="other">The object, or null, which comes before every value.</param>
    /// <returns>The order of the value and the object.</returns>
    /// <exception cref="ArgumentException">The object has another type.</exception>
    internal static int Compare<T>(T value, object other)
        where T : struct, IComparable<T> =>
        other switch
        {
            null => 1,
            T sameType => value.CompareTo(sameType),
            _ => throw new ArgumentException($"The object must be of type {typeof(T).Name}.", nameof(other)),
        };
}
