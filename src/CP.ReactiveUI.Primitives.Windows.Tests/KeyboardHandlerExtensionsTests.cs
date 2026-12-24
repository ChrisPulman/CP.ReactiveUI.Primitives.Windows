// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the fluent configuration and the deferred event processing of keyboard handlers.</summary>
public sealed class KeyboardHandlerExtensionsTests
{
    /// <summary>Checks that the handler sees the event only when the operation runs, and once for each run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandleOperation_ProcessesTheEventOncePerRunAsync()
    {
        var handler = new KeyCombinationHandler(VirtualKeyCode.KeyA);
        var operation = handler.HandleOperation(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyA));
        await Assert.That(handler.HasKeysPressed).IsFalse();

        var first = operation.Capture();
        var repeated = operation.Capture();

        await Assert.That(first).IsTrue();
        await Assert.That(repeated).IsFalse();
        await Assert.That(handler.HasKeysPressed).IsTrue();
    }

    /// <summary>Checks that the combination is replaced on the same handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureFluent_ReplacesTheCombinationAsync()
    {
        var handler = new KeyCombinationHandler(VirtualKeyCode.KeyA);

        var configured = handler.ConfigureFluent([VirtualKeyCode.KeyB, VirtualKeyCode.KeyC]);

        await Assert.That(configured).IsSameReferenceAs(handler);
        await Assert.That(handler.TriggerCombination).IsEquivalentTo([VirtualKeyCode.KeyB, VirtualKeyCode.KeyC]);
        await Assert.That(handler.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyB))).IsFalse();
        await Assert.That(handler.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyC))).IsTrue();
    }

    /// <summary>Checks that the sequence is replaced on the same handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureFluent_ReplacesTheSequenceAsync()
    {
        var handler = new KeySequenceHandler(new KeyCombinationHandler(VirtualKeyCode.KeyA)) { Timeout = null };

        var configured = handler.ConfigureFluent([new KeyCombinationHandler(VirtualKeyCode.KeyB), new KeyCombinationHandler(VirtualKeyCode.KeyC)]);

        await Assert.That(configured).IsSameReferenceAs(handler);
        await Assert.That(handler.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyB))).IsFalse();
        await Assert.That(handler.Handle(KeyboardHookEventArgs.KeyUp(VirtualKeyCode.KeyB))).IsFalse();
        await Assert.That(handler.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyC))).IsTrue();
    }

    /// <summary>Checks that missing handlers, events and configurations are rejected before anything runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_RejectMissingArgumentsAsync()
    {
        IKeyboardHookEventHandler missingHandler = null;
        KeyCombinationHandler missingCombination = null;
        KeySequenceHandler missingSequence = null;
        var combination = new KeyCombinationHandler(VirtualKeyCode.KeyA);
        var sequence = new KeySequenceHandler(combination);
        Action[] calls =
        [
            () => missingHandler.HandleOperation(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyA)),
            () => combination.HandleOperation(null),
            () => missingCombination.ConfigureFluent([VirtualKeyCode.KeyA]),
            () => combination.ConfigureFluent(null),
            () => missingSequence.ConfigureFluent([combination]),
            () => sequence.ConfigureFluent(null),
        ];

        foreach (var call in calls)
        {
            await Assert.That(call).Throws<ArgumentNullException>();
        }

        await Assert.That(combination.TriggerCombination).IsEquivalentTo([VirtualKeyCode.KeyA]);
    }
}
