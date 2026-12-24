// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the message that Explorer sends when it created the taskbar.</summary>
public sealed class TaskbarCreatedMessageTests
{
    /// <summary>The first message number that Windows assigns to registered messages.</summary>
    private const uint FirstRegisteredMessage = 0xC000;

    /// <summary>Verifies the number belongs to the registered messages and does not change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetIdentifier_Twice_ReturnsSameRegisteredMessageAsync()
    {
        var identifier = TaskbarCreatedMessage.GetIdentifier();

        await Assert.That(identifier).IsGreaterThanOrEqualTo(FirstRegisteredMessage);
        await Assert.That(TaskbarCreatedMessage.GetIdentifier()).IsEqualTo(identifier);
    }

    /// <summary>Verifies Windows changes the filter of a window, and refuses a window that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Allow_Window_ChangesFilterAsync()
    {
        using var form = new Form();
        var handle = form.Handle;
        var isAllowed = TaskbarCreatedMessage.Allow(handle, TaskbarCreatedMessage.GetIdentifier());
        var isMissingAllowed = TaskbarCreatedMessage.Allow(IntPtr.Zero, TaskbarCreatedMessage.GetIdentifier());
        Action<long> setup = TaskbarCreatedMessage.Allow;
        setup((long)handle);
        setup(0);

        await Assert.That(isAllowed).IsTrue();
        await Assert.That(isMissingAllowed).IsFalse();
    }
}
