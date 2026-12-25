// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>Reads and observes Caps Lock, Num Lock and Scroll Lock.</summary>
/// <remarks>This class needs neither a window nor a message loop. It needs a user session, so it is of no use in a service.</remarks>
public static class LockKeys
{
    /// <summary>The bit of the key state that is set while a lock key is on.</summary>
    private const int ToggledBit = 1;

    /// <summary>The time between two checks.</summary>
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromMilliseconds(250D);

    /// <summary>Gets the current state of the lock keys.</summary>
    /// <returns>The state.</returns>
    public static LockKeyState GetState() =>
        new(IsOn(VirtualKeyCode.Capital), IsOn(VirtualKeyCode.NumLock), IsOn(VirtualKeyCode.Scroll));

    /// <summary>Observes the lock keys, and checks them four times a second.</summary>
    /// <returns>A stream with the current state and each change, on a thread pool thread. It never completes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<LockKeyState> Observe() => Observe(DefaultInterval);

    /// <summary>Observes the lock keys.</summary>
    /// <param name="interval">The time between two checks.</param>
    /// <returns>A stream with the current state and each change, on a thread pool thread. It never completes.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The interval is shorter than one millisecond or too long for a timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<LockKeyState> Observe(TimeSpan interval) =>
        SystemPolling.Observe(static () => new DelegateSampler<LockKeyState>(GetState), interval).DistinctUntilChanged();

    /// <summary>Reads one lock key.</summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key is on.</returns>
    private static bool IsOn(VirtualKeyCode key) => (NativeHookMethods.GetKeyState(key) & ToggledBit) != 0;
}
