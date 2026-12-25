// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the pointer functions of Windows. They have no information without a pointer message.</summary>
public sealed class PointerNativeTests
{
    /// <summary>The identifier of a pointer that does not exist.</summary>
    private const uint UnknownPointer = 0xFFFFU;

    /// <summary>Checks the information that all pointers have.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetInfo_WithoutPointer_IsFalseAsync() =>
        await Assert.That(PointerNative.TryGetInfo(UnknownPointer, out _)).IsFalse();

    /// <summary>Checks the information of a pen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetPenInfo_WithoutPointer_IsFalseAsync() =>
        await Assert.That(PointerNative.TryGetPenInfo(UnknownPointer, out _)).IsFalse();

    /// <summary>Checks the information of a finger.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetTouchInfo_WithoutPointer_IsFalseAsync() =>
        await Assert.That(PointerNative.TryGetTouchInfo(UnknownPointer, out _)).IsFalse();
}
