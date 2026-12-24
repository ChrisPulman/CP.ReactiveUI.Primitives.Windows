// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the checks of arguments that work on every target framework.</summary>
public sealed class ThrowTests
{
    /// <summary>Verifies a missing text and an empty text have different exceptions on every target framework.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IfNullOrEmpty_EachText_AcceptsTextAsync()
    {
        await Assert.That(static () => Throw.IfNullOrEmpty(" ", "name")).ThrowsNothing();
        var missing = await Assert.That(static () => Throw.IfNullOrEmpty(null, "name")).ThrowsExactly<ArgumentNullException>();
        var empty = await Assert.That(static () => Throw.IfNullOrEmpty(string.Empty, "name")).ThrowsExactly<ArgumentException>();

        await Assert.That(missing!.ParamName).IsEqualTo("name");
        await Assert.That(empty!.ParamName).IsEqualTo("name");
    }

    /// <summary>Verifies a missing text and a text without visible characters have different exceptions on every target framework.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IfNullOrWhiteSpace_EachText_AcceptsVisibleTextAsync()
    {
        await Assert.That(static () => Throw.IfNullOrWhiteSpace("a", "name")).ThrowsNothing();
        var missing = await Assert.That(static () => Throw.IfNullOrWhiteSpace(null, "name")).ThrowsExactly<ArgumentNullException>();
        var empty = await Assert.That(static () => Throw.IfNullOrWhiteSpace(string.Empty, "name")).ThrowsExactly<ArgumentException>();
        var blank = await Assert.That(static () => Throw.IfNullOrWhiteSpace(" \t", "name")).ThrowsExactly<ArgumentException>();

        await Assert.That(missing!.ParamName).IsEqualTo("name");
        await Assert.That(empty!.ParamName).IsEqualTo("name");
        await Assert.That(blank!.ParamName).IsEqualTo("name");
    }

    /// <summary>Verifies only a positive number is accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IfNegativeOrZero_EachSign_AcceptsPositiveAsync()
    {
        await Assert.That(static () => Throw.IfNegativeOrZero(1, "size")).ThrowsNothing();
        var zero = await Assert.That(static () => Throw.IfNegativeOrZero(0, "size")).Throws<ArgumentOutOfRangeException>();
        var negative = await Assert.That(static () => Throw.IfNegativeOrZero(-1, "size")).Throws<ArgumentOutOfRangeException>();

        await Assert.That(zero!.ParamName).IsEqualTo("size");
        await Assert.That(negative!.ActualValue).IsEqualTo(-1);
    }
}
