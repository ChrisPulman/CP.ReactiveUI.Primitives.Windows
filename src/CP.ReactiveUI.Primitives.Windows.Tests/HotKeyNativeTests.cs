// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the hot key functions of Windows.</summary>
[NotInParallel]
public sealed class HotKeyNativeTests
{
    /// <summary>MOD_CONTROL, MOD_ALT, MOD_SHIFT and MOD_NOREPEAT.</summary>
    private const uint Modifiers = 0x4007U;

    /// <summary>The key F24.</summary>
    private const uint F24 = 0x87U;

    /// <summary>The hot key is not registered.</summary>
    private const int HotKeyNotRegistered = 1419;

    /// <summary>Another application owns the hot key.</summary>
    private const int HotKeyAlreadyRegistered = 1409;

    /// <summary>The operation needs an interactive window station.</summary>
    private const int RequiresInteractiveWindowStation = 1459;

    /// <summary>Access is denied.</summary>
    private const int AccessDenied = 5;

    /// <summary>
    /// Checks that a thread registers a hot key once, and releases it once. When another program owns the keys, the first registration fails,
    /// and every later call then fails, too.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_TwiceOnOneThread_FailsTheSecondTimeAsync()
    {
        // Hot keys without a window belong to the thread that registered them.
        var results = await Task.Factory.StartNew(
            static () => new[]
            {
                Call(static () => HotKeyNative.Register(0, One, Modifiers, F24)),
                Call(static () => HotKeyNative.Register(0, Two, Modifiers, F24)),
                Call(static () => HotKeyNative.Unregister(0, One)),
                Call(static () => HotKeyNative.Unregister(0, One)),
            },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        var isRegistered = results[Zero].Succeeded;
        await Assert.That(isRegistered || IsKnownReason(results[Zero].Error)).IsTrue();
        await Assert.That(results[One].Succeeded).IsFalse();
        await Assert.That(IsKnownReason(results[One].Error)).IsTrue();
        await Assert.That(results[Two].Succeeded).IsEqualTo(isRegistered);
        await Assert.That(results[Three].Succeeded).IsFalse();
        await Assert.That(results[Three].Error == HotKeyNotRegistered || IsKnownReason(results[Three].Error)).IsTrue();
    }

    /// <summary>Checks that a message is posted to a window that exists, and not to another one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Post_NeedsAWindowAsync()
    {
        const nint NoWindow = int.MaxValue;
        using var window = SharedMessageWindow.ObserveWindowMessages().Subscribe(static _ => { });
        var hasWindow = SpinWait.SpinUntil(static () => SharedMessageWindow.Handle != 0, TimeSpan.FromSeconds(Thirty));

        await Assert.That(hasWindow).IsTrue();
        await Assert.That(HotKeyNative.Post(SharedMessageWindow.NativeHandle, 0, One)).IsTrue();
        await Assert.That(HotKeyNative.Post(NoWindow, 0, One)).IsFalse();
    }

    /// <summary>Checks whether a registration failed for a reason of the computer.</summary>
    /// <param name="error">The error code.</param>
    /// <returns>Whether another program owns the keys, or the session has no desktop.</returns>
    internal static bool IsKnownReason(int error) => error is HotKeyAlreadyRegistered or RequiresInteractiveWindowStation or AccessDenied;

    /// <summary>Calls a function and reads its error code.</summary>
    /// <param name="function">The function.</param>
    /// <returns>The result.</returns>
    private static (bool Succeeded, int Error) Call(Func<bool> function)
    {
        var hasSucceeded = function();
        return (hasSucceeded, Marshal.GetLastWin32Error());
    }
}
