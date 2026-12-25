// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the messages that the theme and the accessibility settings need.</summary>
public sealed class AppearanceMessagesTests
{
    /// <summary>The longest wait for the shared window.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(Thirty);

    /// <summary>Verifies the shared window may receive each message from a program that is not elevated.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_SharedWindow_AllowsEachMessageAsync()
    {
        var allowed = new ConcurrentQueue<(IntPtr Window, WindowsMessages Message)>();
        using var subscription = AppearanceMessages.Observe((window, message) =>
        {
            allowed.Enqueue((window, (WindowsMessages)message));
            return false;
        }).Subscribe(static _ => { });

        var isAllowed = SpinWait.SpinUntil(() => allowed.Count == Four && SharedMessageWindow.Handle != 0, Timeout);
        var sharedWindow = (IntPtr)SharedMessageWindow.Handle;

        await Assert.That(isAllowed).IsTrue();
        await Assert.That(allowed.ToArray()).IsEquivalentTo(
            [
                (sharedWindow, WindowsMessages.WM_SETTINGCHANGE),
                (sharedWindow, WindowsMessages.WM_SYSCOLORCHANGE),
                (sharedWindow, WindowsMessages.WM_THEMECHANGED),
                (sharedWindow, WindowsMessages.WM_DWMCOLORIZATIONCOLORCHANGED),
            ],
            CollectionOrdering.Matching);
    }
}
