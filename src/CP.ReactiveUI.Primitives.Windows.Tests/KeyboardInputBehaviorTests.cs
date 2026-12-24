// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_TEST_SHIM
using DesktopInput = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.Input;
#else
using DesktopInput = CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs.Input;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies key names, key sequences, event times and argument checks of the keyboard input types.</summary>
[NotInParallel]
public sealed class KeyboardInputBehaviorTests
{
    /// <summary>The parameter for the name of the Print Screen key.</summary>
    private const uint PrintScreenParameter = 0x01370000;

    /// <summary>The parameter for the name of the Pause key.</summary>
    private const uint PauseParameter = 0x00450000;

    /// <summary>A tick count after the native counter restarted at zero.</summary>
    private const uint TickCountAfterRestart = 100;

    /// <summary>The age of the event in the tests, in milliseconds.</summary>
    private const uint EventAge = 250;

    /// <summary>Half of the range of the native tick count.</summary>
    private const uint HalfTickRange = 0x80000000;

    /// <summary>Checks which keys count as the Alt key of a combination.</summary>
    /// <param name="key">The pressed key.</param>
    /// <param name="isAlt">Whether the key completes the combination.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VirtualKeyCode.Menu, true)]
    [Arguments(VirtualKeyCode.LeftMenu, true)]
    [Arguments(VirtualKeyCode.RightMenu, true)]
    [Arguments(VirtualKeyCode.LeftControl, false)]
    public async Task Combination_AcceptsBothAltKeysAsync(VirtualKeyCode key, bool isAlt)
    {
        var handler = new KeyCombinationHandler(VirtualKeyCode.Menu, VirtualKeyCode.KeyA);

        _ = handler.Handle(KeyboardHookEventArgs.KeyDown(key));

        await Assert.That(handler.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyA))).IsEqualTo(isAlt);
    }

    /// <summary>Checks the parameter that selects the name of a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="scanCode">The scan code that Windows maps the key to.</param>
    /// <param name="expected">The expected parameter.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VirtualKeyCode.RightControl, 0xE01DU, 0x011D0000U)]
    [Arguments(VirtualKeyCode.LeftControl, 0x1DU, 0x001D0000U)]
    [Arguments(VirtualKeyCode.LeftWin, 0xE05BU, 0x015B0000U)]
    [Arguments(VirtualKeyCode.Left, 0x4BU, 0x014B0000U)]
    [Arguments(VirtualKeyCode.KeyA, 0xE11DU, 0x001D0000U)]
    [Arguments(VirtualKeyCode.Print, 0U, PrintScreenParameter)]
    [Arguments(VirtualKeyCode.PrintScreen, 0x54U, PrintScreenParameter)]
    [Arguments(VirtualKeyCode.Pause, 0U, PauseParameter)]
    [Arguments(VirtualKeyCode.KeyA, 0U, 0U)]
    public async Task DisplayText_SelectsTheKeyByScanCodeAsync(VirtualKeyCode key, uint scanCode, uint expected)
    {
        var api = new RecordingDisplayApi(scanCode);
        var previous = KeyHelper.SetDisplayApiForTesting(api);
        try
        {
            _ = KeyHelper.VirtualCodeToLocaleDisplayText(key, false);
        }
        finally
        {
            _ = KeyHelper.SetDisplayApiForTesting(previous);
        }

        await Assert.That(api.Parameter).IsEqualTo(expected);
    }

    /// <summary>Checks that the first key after a timeout starts the sequence again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeySequence_RestartsWithTheFirstKeyAfterTheTimeoutAsync()
    {
        var clock = new ManualClock();
        var sequence = CreateSequence(clock);
        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsFalse();

        clock.Advance(sequence.Timeout.Value + sequence.Timeout.Value);

        await Assert.That(Press(sequence, VirtualKeyCode.KeyC)).IsFalse();
        await Assert.That(Press(sequence, VirtualKeyCode.KeyD)).IsTrue();
    }

    /// <summary>Checks that the second key is not accepted after the timeout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeySequence_RejectsTheSecondKeyAfterTheTimeoutAsync()
    {
        var clock = new ManualClock();
        var sequence = CreateSequence(clock);
        _ = Press(sequence, VirtualKeyCode.KeyC);

        clock.Advance(sequence.Timeout.Value + sequence.Timeout.Value);

        await Assert.That(Press(sequence, VirtualKeyCode.KeyD)).IsFalse();
        _ = Press(sequence, VirtualKeyCode.KeyC);
        await Assert.That(Press(sequence, VirtualKeyCode.KeyD)).IsTrue();
    }

    /// <summary>Checks that a combination that is still held when the timeout passes does not complete the sequence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeySequence_ResetsAfterAHeldCombinationIsReleasedAsync()
    {
        var clock = new ManualClock();
        var sequence = new KeySequenceHandler(
            new KeyCombinationHandler(VirtualKeyCode.KeyC),
            new KeyCombinationHandler(VirtualKeyCode.Shift, VirtualKeyCode.KeyD))
        { Clock = clock };
        _ = Press(sequence, VirtualKeyCode.KeyC);
        _ = sequence.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.Shift));

        clock.Advance(sequence.Timeout.Value + sequence.Timeout.Value);

        await Assert.That(sequence.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyD))).IsFalse();
        await Assert.That(sequence.Handle(KeyboardHookEventArgs.KeyUp(VirtualKeyCode.KeyD))).IsFalse();
        await Assert.That(sequence.Handle(KeyboardHookEventArgs.KeyUp(VirtualKeyCode.Shift))).IsFalse();
        _ = Press(sequence, VirtualKeyCode.KeyC);
        _ = sequence.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.Shift));
        await Assert.That(sequence.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyD))).IsTrue();
    }

    /// <summary>Checks that the event time stays correct when the native tick count passes its signed and unsigned limits.</summary>
    /// <param name="tickCount">The current native tick count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TickCountAfterRestart)]
    [Arguments(HalfTickRange)]
    [Arguments(HalfTickRange + TickCountAfterRestart)]
    [Arguments(uint.MaxValue)]
    public async Task EventTime_SurvivesTickCountOverflowAsync(uint tickCount)
    {
        var clock = new ManualClock();
        var timeStamp = unchecked(tickCount - EventAge);

        var eventTime = NativeEventTime.GetEventTime(clock, timeStamp, tickCount);

        await Assert.That(clock.GetLocalNow() - eventTime).IsEqualTo(TimeSpan.FromMilliseconds(EventAge));
    }

    /// <summary>Checks that the current timestamp comes from the clock of Windows that keeps counting while the system is asleep.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TickCount_IsTheTickCountOfWindowsAsync()
    {
        const uint Tolerance = 10_000U;
        var before = unchecked((uint)Kernel32Api.GetTickCount64());

        await Assert.That(unchecked(NativeEventTime.TickCount - before)).IsLessThan(Tolerance);
    }

    /// <summary>Checks that a keyboard event is never reported in the future, whatever the uptime is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardEventTime_IsNeverInTheFutureAsync()
    {
        var clock = new ManualClock();
        foreach (var offset in new[] { 0U, HalfTickRange })
        {
            var e = new KeyboardHookEventArgs { TimeStamp = unchecked(NativeEventTime.TickCount + offset) };
            await Assert.That(e.GetEventTime(clock)).IsLessThanOrEqualTo(clock.GetLocalNow());
        }
    }

    /// <summary>Checks that keyboard handlers reject missing keys and handlers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handlers_RejectMissingArgumentsAsync()
    {
        var combination = new KeyCombinationHandler(VirtualKeyCode.KeyA);
        var sequence = new KeySequenceHandler(combination);

        await Assert.That(static () => new KeyCombinationHandler((IEnumerable<VirtualKeyCode>)null)).Throws<ArgumentNullException>();
        await Assert.That(static () => new KeyCombinationHandler((VirtualKeyCode[])null)).Throws<ArgumentNullException>();
        await Assert.That(() => combination.Configure(null)).Throws<ArgumentNullException>();
        await Assert.That(static () => new KeySequenceHandler((IEnumerable<IKeyboardHookEventHandler>)null)).Throws<ArgumentNullException>();
        await Assert.That(static () => new KeySequenceHandler((IKeyboardHookEventHandler[])null)).Throws<ArgumentNullException>();
        await Assert.That(static () => new KeySequenceHandler()).Throws<ArgumentException>();
        await Assert.That(() => sequence.Configure(null)).Throws<ArgumentNullException>();
        await Assert.That(() => sequence.Configure([])).Throws<ArgumentException>();
        await Assert.That(static () => new KeyOrCombinationHandler((IEnumerable<IKeyboardHookEventHandler>)null)).Throws<ArgumentNullException>();
        await Assert.That(static () => new KeyOrCombinationHandler((IKeyboardHookEventHandler[])null)).Throws<ArgumentNullException>();
        await Assert.That(sequence.Handle(KeyboardHookEventArgs.KeyDown(VirtualKeyCode.KeyA))).IsTrue();
    }

    /// <summary>Checks that the hook filter rejects a missing stream or handler when it is called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Where_RejectsMissingArgumentsAsync()
    {
        await Assert.That(static () => KeyboardHook.KeyboardHookEvents.Where((IKeyboardHookEventHandler)null)).Throws<ArgumentNullException>();
        await Assert.That(static () => ((IObservable<KeyboardHookEventArgs>)null).Where(new KeyCombinationHandler(VirtualKeyCode.KeyA))).Throws<ArgumentNullException>();
    }

    /// <summary>Checks that the keyboard generator rejects missing keys without sending input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardGenerator_RejectsMissingKeysAsync()
    {
        var fake = new InputCoverage2Tests.FakeNativeInputApi();
        var previous = NativeInput.SetApiForTesting(fake);
        try
        {
            await Assert.That(static () => KeyboardInputGenerator.KeyDown(null)).Throws<ArgumentNullException>();
            await Assert.That(static () => KeyboardInputGenerator.KeyUp(null)).Throws<ArgumentNullException>();
            await Assert.That(static () => KeyboardInputGenerator.KeyPresses(null)).Throws<ArgumentNullException>();
            await Assert.That(static () => KeyboardInputGenerator.KeyCombinationPress(null)).Throws<ArgumentNullException>();
            await Assert.That(static () => NativeInput.SendInput(null)).Throws<ArgumentNullException>();
            await Assert.That(static () => DesktopInput.CreateKeyboardInputs(null)).Throws<ArgumentNullException>();
            await Assert.That(static () => DesktopInput.CreateMouseInputs(null)).Throws<ArgumentNullException>();
            await Assert.That(fake.SendCalls).IsEqualTo(0);
        }
        finally
        {
            _ = NativeInput.SetApiForTesting(previous);
        }
    }

    /// <summary>Creates a sequence of the C and D keys.</summary>
    /// <param name="clock">The clock that measures the timeout.</param>
    /// <returns>The sequence.</returns>
    private static KeySequenceHandler CreateSequence(TimeProvider clock) =>
        new(new KeyCombinationHandler(VirtualKeyCode.KeyC), new KeyCombinationHandler(VirtualKeyCode.KeyD)) { Clock = clock };

    /// <summary>Presses and releases a key.</summary>
    /// <param name="handler">The keyboard handler.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> when the handler handled the key press.</returns>
    private static bool Press(KeySequenceHandler handler, VirtualKeyCode key)
    {
        var isHandled = handler.Handle(KeyboardHookEventArgs.KeyDown(key));
        _ = handler.Handle(KeyboardHookEventArgs.KeyUp(key));
        return isHandled;
    }

    /// <summary>Records the parameter that selects a key name.</summary>
    /// <param name="scanCode">The scan code of every key.</param>
    private sealed class RecordingDisplayApi(uint scanCode) : INativeKeyboardDisplayApi
    {
        /// <summary>The mapping type that returns scan codes with their prefix.</summary>
        private const uint ExtendedMapping = 4;

        /// <summary>Gets the last parameter that selects a key name.</summary>
        internal uint Parameter { get; private set; }

        /// <inheritdoc />
        public uint MapVirtualKeyEx(uint code, uint mapType, IntPtr keyboardLayout) => mapType == ExtendedMapping ? scanCode : 0U;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr GetKeyboardLayout(uint threadId) => IntPtr.Zero;

        /// <inheritdoc />
        public int GetKeyNameText(uint longParameter, Span<char> text)
        {
            Parameter = longParameter;
            return 0;
        }
    }

    /// <summary>A clock that moves only when a test moves it.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>The current time.</summary>
        private DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        /// <inheritdoc />
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => _now;

        /// <summary>Moves the clock.</summary>
        /// <param name="time">The time to add.</param>
        internal void Advance(TimeSpan time) => _now += time;
    }
}
