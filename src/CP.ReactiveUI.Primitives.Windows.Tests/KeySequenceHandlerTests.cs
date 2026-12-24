// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies which key presses complete a key sequence, and what happens to modifier keys that stay down between the steps.</summary>
public sealed class KeySequenceHandlerTests
{
    /// <summary>Checks that a sequence completes whether or not the user releases the modifier key between the steps, and can be repeated.</summary>
    /// <param name="releasesModifier">Whether the modifier key is released after each step.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ModifierKey_CanStayDownBetweenTheStepsAsync(bool releasesModifier)
    {
        var sequence = CreateControlSequence(new());
        for (var repetition = 0; repetition < Two; repetition++)
        {
            await Assert.That(PressWithControl(sequence, VirtualKeyCode.KeyK, releasesModifier)).IsFalse();
            await Assert.That(PressWithControl(sequence, VirtualKeyCode.KeyC, releasesModifier)).IsTrue();
        }

        _ = Release(sequence, VirtualKeyCode.LeftControl);

        await Assert.That(sequence.HasKeysPressed).IsFalse();
        await Assert.That(PressWithControl(sequence, VirtualKeyCode.KeyC, true)).IsFalse();
    }

    /// <summary>Checks that the key events of a completed step are hidden from other applications while the modifier key stays down.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeldModifierKey_KeepsTheStepsHandledAsync()
    {
        var sequence = CreateControlSequence(new());
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        _ = Press(sequence, VirtualKeyCode.KeyK);
        var last = KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyC);

        await Assert.That(sequence.Handle(last)).IsTrue();
        await Assert.That(last.Handled).IsTrue();
    }

    /// <summary>Checks that a wrong key starts the sequence again while the modifier key stays down.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WrongKeyWithHeldModifierKey_StartsAgainAsync()
    {
        var sequence = CreateControlSequence(new());
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        _ = Press(sequence, VirtualKeyCode.KeyK);
        _ = Press(sequence, VirtualKeyCode.KeyX);

        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsFalse();
        await Assert.That(Press(sequence, VirtualKeyCode.KeyK)).IsFalse();
        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsTrue();
    }

    /// <summary>Checks that the timeout also ends a sequence whose modifier key stays down, and that the next key starts it again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeldModifierKey_DoesNotStopTheTimeoutAsync()
    {
        var clock = new ManualClock();
        var sequence = CreateControlSequence(clock);
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        _ = Press(sequence, VirtualKeyCode.KeyK);
        ExceedTimeout(sequence, clock);

        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsFalse();

        _ = Press(sequence, VirtualKeyCode.KeyK);
        ExceedTimeout(sequence, clock);

        await Assert.That(Press(sequence, VirtualKeyCode.KeyK)).IsFalse();
        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsTrue();
    }

    /// <summary>Checks that the time for the next step starts when the last modifier key of the previous step is released.</summary>
    /// <param name="isTooLate">Whether the user waits too long after the release.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReleasedModifierKeys_StartTheTimeoutAsync(bool isTooLate)
    {
        var clock = new ManualClock();
        var sequence = new KeySequenceHandler(
            new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.Shift, VirtualKeyCode.KeyK),
            new KeyCombinationHandler(VirtualKeyCode.KeyC))
        { Clock = clock };
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        _ = Push(sequence, VirtualKeyCode.LeftShift);
        _ = Press(sequence, VirtualKeyCode.KeyK);
        ExceedTimeout(sequence, clock);
        _ = Release(sequence, VirtualKeyCode.LeftShift);
        ExceedTimeout(sequence, clock);
        _ = Release(sequence, VirtualKeyCode.LeftControl);
        if (isTooLate)
        {
            ExceedTimeout(sequence, clock);
        }

        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsEqualTo(!isTooLate);
    }

    /// <summary>Checks that a sequence without a timeout waits, with and without a held modifier key.</summary>
    /// <param name="releasesModifier">Whether the modifier key is released after each step.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SequenceWithoutTimeout_WaitsAsync(bool releasesModifier)
    {
        var clock = new ManualClock();
        var sequence = CreateControlSequence(clock);
        sequence.Timeout = null;
        _ = PressWithControl(sequence, VirtualKeyCode.KeyK, releasesModifier);
        clock.Advance(TimeSpan.FromDays(One));

        await Assert.That(PressWithControl(sequence, VirtualKeyCode.KeyC, releasesModifier)).IsTrue();
    }

    /// <summary>Checks that a held modifier key that another process injected counts only for steps that accept injected keys.</summary>
    /// <param name="ignoreInjected">Whether the last step ignores injected keys.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InjectedModifierKey_StaysInjectedForTheNextStepAsync(bool ignoreInjected)
    {
        var sequence = new KeySequenceHandler(
            new KeyCombinationHandler(VirtualKeyCode.KeyK),
            new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyC) { IgnoreInjected = ignoreInjected })
        { Clock = new ManualClock() };
        var control = KeyboardHookEventArgs.KeyDown(VirtualKeyCode.LeftControl);
        control.Flags = ExtendedKeyFlags.Injected;
        _ = sequence.Handle(control);
        _ = Press(sequence, VirtualKeyCode.KeyK);

        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsEqualTo(!ignoreInjected);
    }

    /// <summary>Checks that a step that triggers on release takes part in a sequence with a held modifier key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StepsThatTriggerOnRelease_CompleteTheSequenceAsync()
    {
        var sequence = new KeySequenceHandler(
            new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyK) { TriggerOnKeyUp = true },
            new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyC) { TriggerOnKeyUp = true })
        { Clock = new ManualClock() };
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        _ = Press(sequence, VirtualKeyCode.KeyK);

        await Assert.That(Push(sequence, VirtualKeyCode.KeyC)).IsFalse();
        await Assert.That(Release(sequence, VirtualKeyCode.KeyC)).IsTrue();
        await Assert.That(Release(sequence, VirtualKeyCode.LeftControl)).IsFalse();
    }

    /// <summary>Checks that a sequence of three plain keys needs all of them in their order.</summary>
    /// <param name="second">The second key that the user presses.</param>
    /// <param name="isComplete">Whether the third key completes the sequence.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VirtualKeyCode.KeyB, true)]
    [Arguments(VirtualKeyCode.KeyX, false)]
    [Arguments(VirtualKeyCode.KeyA, false)]
    public async Task ThreeSteps_NeedTheirOrderAsync(VirtualKeyCode second, bool isComplete)
    {
        var sequence = new KeySequenceHandler(
            new KeyCombinationHandler(VirtualKeyCode.KeyA),
            new KeyCombinationHandler(VirtualKeyCode.KeyB),
            new KeyCombinationHandler(VirtualKeyCode.KeyC))
        { Clock = new ManualClock() };
        _ = Press(sequence, VirtualKeyCode.KeyA);

        await Assert.That(Press(sequence, second)).IsFalse();
        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsEqualTo(isComplete);
    }

    /// <summary>Checks that a sequence can be a step of another sequence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NestedSequence_IsOneStepAsync()
    {
        var clock = new ManualClock();
        var sequence = new KeySequenceHandler(
            new KeyCombinationHandler(VirtualKeyCode.KeyA),
            new KeySequenceHandler(new KeyCombinationHandler(VirtualKeyCode.KeyB), new KeyCombinationHandler(VirtualKeyCode.KeyC)) { Clock = clock })
        { Clock = clock };
        _ = Press(sequence, VirtualKeyCode.KeyA);
        _ = Press(sequence, VirtualKeyCode.KeyB);
        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsTrue();

        _ = Press(sequence, VirtualKeyCode.KeyA);
        _ = Press(sequence, VirtualKeyCode.KeyX);
        _ = Press(sequence, VirtualKeyCode.KeyB);
        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsFalse();
    }

    /// <summary>Checks that new steps start without the keys that were down before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Configure_ForgetsTheHeldKeysAsync()
    {
        var sequence = CreateControlSequence(new());
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        _ = Press(sequence, VirtualKeyCode.KeyK);
        _ = Push(sequence, VirtualKeyCode.KeyX);

        sequence.Configure([new KeyCombinationHandler(VirtualKeyCode.KeyA), new KeyCombinationHandler(VirtualKeyCode.KeyB)]);

        await Assert.That(sequence.HasKeysPressed).IsFalse();
        _ = Press(sequence, VirtualKeyCode.KeyA);
        await Assert.That(Press(sequence, VirtualKeyCode.KeyB)).IsTrue();
    }

    /// <summary>Creates the sequence Ctrl+K, Ctrl+C.</summary>
    /// <param name="clock">The clock that measures the timeout.</param>
    /// <returns>The sequence.</returns>
    private static KeySequenceHandler CreateControlSequence(ManualClock clock) =>
        new(
            new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyK),
            new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyC))
        { Clock = clock };

    /// <summary>Moves the clock past the timeout of a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="clock">The clock of the sequence.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ExceedTimeout(KeySequenceHandler sequence, ManualClock clock) =>
        clock.Advance(sequence.Timeout.Value + sequence.Timeout.Value);

    /// <summary>Presses and releases a key while the left Ctrl key is down.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="key">The key.</param>
    /// <param name="releasesModifier">Whether Ctrl is released after the key. Otherwise it stays down.</param>
    /// <returns><see langword="true" /> when the key press completed the sequence.</returns>
    private static bool PressWithControl(KeySequenceHandler sequence, VirtualKeyCode key, bool releasesModifier)
    {
        _ = Push(sequence, VirtualKeyCode.LeftControl);
        var isComplete = Press(sequence, key);
        if (releasesModifier)
        {
            _ = Release(sequence, VirtualKeyCode.LeftControl);
        }

        return isComplete;
    }

    /// <summary>Presses and releases a key.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> when the key press completed the sequence.</returns>
    private static bool Press(KeySequenceHandler sequence, VirtualKeyCode key)
    {
        var isComplete = Push(sequence, key);
        _ = Release(sequence, key);
        return isComplete;
    }

    /// <summary>Sends the event of a key that goes down.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> when the event completed the sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Push(KeySequenceHandler sequence, VirtualKeyCode key) => sequence.Handle(KeyboardHookEventArgs.KeyDown(key));

    /// <summary>Sends the event of a key that goes up.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> when the event completed the sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Release(KeySequenceHandler sequence, VirtualKeyCode key) => sequence.Handle(KeyboardHookEventArgs.KeyUp(key));
}
