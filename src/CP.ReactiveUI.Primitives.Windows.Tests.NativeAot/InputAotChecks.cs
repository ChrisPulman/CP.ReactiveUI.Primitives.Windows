// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for input: hot keys, user activity, lock keys, keyboard layouts and game controllers.</summary>
internal static class InputAotChecks
{
    /// <summary>The time allowed for keys that the check sends. A session without a desktop does not deliver them.</summary>
    private static readonly TimeSpan KeyTimeout = TimeSpan.FromSeconds(3D);

    /// <summary>The time between two reads of a stream.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50D);

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Hot keys", ReceiveHotKey),
        new("User activity", ReadUserActivity),
        new("Lock keys", ReadLockKeys),
        new("Keyboard layouts", ReadKeyboardLayouts),
        new("Game controllers", ReadGameController),
    ];

    /// <summary>Registers a hot key and sends its keys. Another program can own the keys, which is reported and no failure.</summary>
    /// <returns>The result.</returns>
    private static string ReceiveHotKey()
    {
        var hotKey = HotKey.Parse(Expect("Ctrl+Alt+Shift+F22", HotKey.Parse("shift + alt + ctrl + f22").ToString()));
        using var ended = new ManualResetEventSlim();
        var result = "not pressed";
        using var subscription = HotKeys.Observe(hotKey).Subscribe(
            value =>
            {
                result = $"{value.ToDisplayText()} pressed";
                ended.Set();
            },
            error =>
            {
                result = error.Message;
                ended.Set();
            });

        // The registration runs on the thread of the shared window, so the first keys can come too early.
        for (var elapsed = TimeSpan.Zero; elapsed < KeyTimeout && !ended.Wait(Interval); elapsed += Interval)
        {
            _ = KeyboardInputGenerator.KeyCombinationPress(VirtualKeyCode.Control, VirtualKeyCode.Menu, VirtualKeyCode.Shift, VirtualKeyCode.F22);
        }

        return result;
    }

    /// <summary>Reads the idle time and the activity.</summary>
    /// <returns>The result.</returns>
    private static string ReadUserActivity()
    {
        using var received = new ManualResetEventSlim();
        var state = string.Empty;
        using var subscription = NativeInput.ObserveUserActivity(TimeSpan.FromMinutes(1D), Interval).Subscribe(value =>
        {
            state = value.ToString();
            received.Set();
        });
        Wait(received, "user activity");
        return $"{state}, last input {NativeInput.LastInputTimeSpan} ago";
    }

    /// <summary>Reads the lock keys, and tells whether a thread pool thread sees a change of Scroll Lock. The check presses the key a second time to restore it.</summary>
    /// <returns>The result.</returns>
    private static string ReadLockKeys()
    {
        using var received = new ManualResetEventSlim();
        using var changed = new ManualResetEventSlim();
        var before = LockKeys.GetState();
        using var subscription = LockKeys.Observe(Interval).Subscribe(state =>
        {
            received.Set();
            if (state.ScrollLock != before.ScrollLock)
            {
                changed.Set();
            }
        });
        Wait(received, "lock keys");
        _ = KeyboardInputGenerator.KeyPresses(VirtualKeyCode.Scroll);
        var isObserved = changed.Wait(KeyTimeout);
        _ = KeyboardInputGenerator.KeyPresses(VirtualKeyCode.Scroll);
        return $"{before}, change observed: {isObserved}";
    }

    /// <summary>Reads the installed layouts and the one of the foreground application.</summary>
    /// <returns>The result.</returns>
    private static string ReadKeyboardLayouts()
    {
        var installed = KeyboardLayouts.GetInstalled();
        _ = Positive((ulong)installed.Count);
        _ = Positive((ulong)installed[0].LanguageId);
        var hasActive = KeyboardLayouts.TryGetActive(out var active);
        return $"{installed.Count} installed, active: {(hasActive ? active : "none")}";
    }

    /// <summary>Reads the first game controller and its battery. Most computers have none.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">A missing controller has a battery or accepts a motor speed.</exception>
    private static string ReadGameController()
    {
        using var received = new ManualResetEventSlim();
        using var subscription = GameControllers.Observe(0).Subscribe(_ => received.Set());
        Wait(received, "game controller");
        var isConnected = GameControllers.GetState(0).IsConnected;
        var hasBattery = GameControllers.TryGetBattery(0, out var battery);
        var hasMotors = GameControllers.TrySetVibration(0, 0D, 0D);
        return isConnected || (!hasBattery && !hasMotors)
            ? $"connected: {isConnected}, battery: {battery.Type}"
            : throw new InvalidOperationException("A missing controller has a battery or motors.");
    }
}
