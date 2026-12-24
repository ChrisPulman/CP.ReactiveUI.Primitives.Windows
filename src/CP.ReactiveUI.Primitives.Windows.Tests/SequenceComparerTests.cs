// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the comparison of lists by their items.</summary>
public sealed class SequenceComparerTests
{
    /// <summary>Verifies equal lists have the same items in the same order, and the same hash code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_EachPair_ComparesItemsAsync()
    {
        var comparer = SequenceComparer<int>.Instance;
        IReadOnlyList<int> list = [One, Two];

        await Assert.That(comparer.Equals(null, null)).IsTrue();
        await Assert.That(comparer.Equals([], null)).IsFalse();
        await Assert.That(comparer.Equals(null, [])).IsFalse();
        await Assert.That(comparer.Equals(list, list)).IsTrue();
        await Assert.That(comparer.Equals(list, [One, Two])).IsTrue();
        await Assert.That(comparer.Equals(list, [One])).IsFalse();
        await Assert.That(comparer.Equals(list, [Two, One])).IsFalse();
        await Assert.That(comparer.GetHashCode(list)).IsEqualTo(comparer.GetHashCode([One, Two]));
        await Assert.That(comparer.GetHashCode([])).IsNotEqualTo(comparer.GetHashCode(list));
    }
}
