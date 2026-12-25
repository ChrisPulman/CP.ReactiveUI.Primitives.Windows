// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the state and the stream of the lock keys.</summary>
[NotInParallel]
public sealed class LockKeysTests
{
    /// <summary>The key state of a lock key that is on.</summary>
    private const short On = 1;

    /// <summary>The key state of a lock key that is off, while the user holds it.</summary>
    private const short Held = unchecked((short)0x8000);

    /// <summary>The time between two checks.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(1D);

    /// <summary>Checks that each key has its own value, and that a held key is not on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetState_ReadsEachKeyAsync()
    {
        using var scope = new HookApiScope(static key => key == VirtualKeyCode.Capital ? On : Held);
        await Assert.That(LockKeys.GetState()).IsEqualTo(new(true, false, false));
        scope.GetState = static key => key == VirtualKeyCode.NumLock ? On : Held;
        await Assert.That(LockKeys.GetState()).IsEqualTo(new(false, true, false));
        scope.GetState = static key => key == VirtualKeyCode.Scroll ? unchecked((short)(On | Held)) : (short)0;
        await Assert.That(LockKeys.GetState()).IsEqualTo(new(false, false, true));
    }

    /// <summary>Checks that the stream starts with the current state and reports only changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ReportsTheFirstStateAndEachChangeAsync()
    {
        var reads = Zero;
        using var scope = new HookApiScope(key => key == VirtualKeyCode.Capital && Interlocked.Increment(ref reads) > Three ? On : (short)0);
        var changed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        List<LockKeyState> states = [];
        using var subscription = LockKeys.Observe(Interval).Subscribe(state =>
        {
            states.Add(state);
            if (state.CapsLock)
            {
                _ = changed.TrySetResult(states.Count);
            }
        });
        _ = await TaskTimeout.WithinAsync(changed.Task, TimeSpan.FromSeconds(Thirty));

        await Assert.That(states).IsEquivalentTo([default(LockKeyState), new LockKeyState(true, false, false)], CollectionOrdering.Matching);
    }

    /// <summary>Checks the stream without an interval, and an interval that is too short.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_UsesTheDefaultIntervalOrRejectsAnInvalidOneAsync()
    {
        using var scope = new HookApiScope(static _ => On);

        await Assert.That(await FirstSample.ReadAsync(LockKeys.Observe())).IsEqualTo(new(true, true, true));
        await Assert.That(static () => LockKeys.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>().WithParameterName("interval");
    }

    /// <summary>Checks that .NET reads the same state from Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetState_OnThisComputer_IsTheStateOfTheConsoleAsync()
    {
        var state = LockKeys.GetState();
        LockKeyState expected = new(Console.CapsLock, Console.NumberLock, state.ScrollLock);

        await Assert.That(state).IsEqualTo(expected);
    }

    /// <summary>Replaces the native key states during a test.</summary>
    private sealed class HookApiScope : INativeHookApi, IDisposable
    {
        /// <summary>The native API that was active before.</summary>
        private readonly INativeHookApi _previous;

        /// <summary>Initializes a new instance of the <see cref="HookApiScope"/> class.</summary>
        /// <param name="getState">Gets the state of a key.</param>
        internal HookApiScope(Func<VirtualKeyCode, short> getState)
        {
            GetState = getState;
            _previous = NativeHookMethods.SetApiForTesting(this);
        }

        /// <summary>Gets or sets the function that gets the state of a key.</summary>
        internal Func<VirtualKeyCode, short> GetState { get; set; }

        /// <inheritdoc />
        public void Dispose() => _ = NativeHookMethods.SetApiForTesting(_previous);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetKeyState(VirtualKeyCode keyCode) => GetState(keyCode);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetAsyncKeyState(VirtualKeyCode keyCode) => 0;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr CallNextHookEx(IntPtr hookHandle, int code, IntPtr parameter, IntPtr data) => IntPtr.Zero;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr SetWindowsHookEx(HookTypes hookType, LowLevelHookProc callback, IntPtr moduleHandle, uint threadId) => IntPtr.Zero;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool UnhookWindowsHookEx(IntPtr hookHandle) => true;
    }
}
