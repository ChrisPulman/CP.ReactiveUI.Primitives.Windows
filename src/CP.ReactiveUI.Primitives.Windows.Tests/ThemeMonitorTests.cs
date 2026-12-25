// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the theme settings of this computer and their stream.</summary>
public sealed class ThemeMonitorTests
{
    /// <summary>The handle of a window that existed before the subscription.</summary>
    private const int ExistingWindow = 0x1234;

    /// <summary>The longest time to wait for the shared window.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the settings of this computer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSnapshot_RealComputer_HasOpaqueAccentAsync()
    {
        var theme = ThemeMonitor.GetSnapshot();

        await Assert.That(theme.Accent.Accent.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme.Accent.Light1.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme.Accent.Light2.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme.Accent.Light3.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme.Accent.Dark1.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme.Accent.Dark2.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme.Accent.Dark3.A).IsEqualTo(byte.MaxValue);
        await Assert.That(theme).IsEqualTo(ThemeMonitor.GetSnapshot());
    }

    /// <summary>Verifies only the messages that Windows sends after a change of these settings cause a read.</summary>
    /// <param name="message">The message.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.WM_SETTINGCHANGE, true)]
    [Arguments(WindowsMessages.WM_SYSCOLORCHANGE, true)]
    [Arguments(WindowsMessages.WM_THEMECHANGED, true)]
    [Arguments(WindowsMessages.WM_DWMCOLORIZATIONCOLORCHANGED, true)]
    [Arguments(WindowsMessages.WM_CLOSE, false)]
    [Arguments(WindowsMessages.WM_TIMER, false)]
    [Arguments(WindowsMessages.WM_APP, false)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public async Task IsChange_Message_IsRecognizedAsync(WindowsMessages message, bool expected) =>
        await Assert.That(ThemeMonitor.IsChange(new(ExistingWindow, message, 0, 0))).IsEqualTo(expected);

    /// <summary>Verifies the stream starts with the current settings and delivers equal ones once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_Messages_DeliverDistinctSettingsAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new BehaviorSignal<nint>(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        var first = ThemeMonitor.GetSnapshot();
        var second = first with { IsHighContrast = !first.IsHighContrast };
        var current = first;
        using var read = ThemeMonitor.OverrideReadForTesting(() => current);
        List<ThemeSnapshot> values = [];
        using (var subscription = ThemeMonitor.ObserveChanges().Subscribe(values.Add))
        {
            messages.OnNext(new(ExistingWindow, WindowsMessages.WM_SETTINGCHANGE, 0, 0));
            current = second;
            messages.OnNext(new(ExistingWindow, WindowsMessages.WM_APP, 0, 0));
            await Assert.That(values).IsEquivalentTo([first], CollectionOrdering.Matching);
            messages.OnNext(new(ExistingWindow, WindowsMessages.WM_THEMECHANGED, 0, 0));
        }

        await Assert.That(values).IsEquivalentTo([first, second], CollectionOrdering.Matching);
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies a message that the shared window of Windows receives causes a read. The window exists before, so nothing else can cause it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_RealWindow_ReportsChangeAsync()
    {
        using var window = SharedMessageWindow.ObserveWindowMessages().Subscribe(static _ => { });
        var hasWindow = SpinWait.SpinUntil(static () => SharedMessageWindow.Handle != 0, Timeout);
        var first = ThemeMonitor.GetSnapshot();
        var second = first with { IsHighContrast = !first.IsHighContrast };
        var current = first;
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var read = ThemeMonitor.OverrideReadForTesting(() => Volatile.Read(ref current));
        using var subscription = ThemeMonitor.ObserveChanges().Subscribe(value =>
        {
            if (value == second)
            {
                _ = completion.TrySetResult(true);
            }
        });

        Volatile.Write(ref current, second);
        _ = User32Api.SendMessage((IntPtr)SharedMessageWindow.Handle, WindowsMessages.WM_THEMECHANGED, IntPtr.Zero, IntPtr.Zero);

        await Assert.That(hasWindow).IsTrue();
        await Assert.That(await TaskTimeout.WithinAsync(completion.Task, Timeout)).IsTrue();
    }
}
