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

    /// <summary>Verifies the number belongs to the registered messages, and is the one of the documented name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetIdentifier_EachCall_ReturnsRegisteredMessageAsync()
    {
        var identifier = TaskbarCreatedMessage.GetIdentifier();

        await Assert.That(identifier).IsGreaterThanOrEqualTo(FirstRegisteredMessage);
        await Assert.That(WindowsMessage.RegisterWindowsMessage("TaskbarCreated")).IsEqualTo(identifier);
    }

    /// <summary>Verifies Windows changes the filter of a window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Allow_Window_ChangesFilterAsync()
    {
        using var form = new Form();
        var isAllowed = TaskbarCreatedMessage.Allow(form.Handle, TaskbarCreatedMessage.GetIdentifier());

        await Assert.That(isAllowed).IsTrue();
    }

    /// <summary>Verifies Windows refuses a window that does not exist, and the setup of the shared window ignores that.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Allow_MissingWindow_IsRefusedAsync()
    {
        Action<long> setup = TaskbarCreatedMessage.Allow;

        await Assert.That(() => setup(0)).ThrowsNothing();
        await Assert.That(TaskbarCreatedMessage.Allow(IntPtr.Zero, TaskbarCreatedMessage.GetIdentifier())).IsFalse();
    }
}
