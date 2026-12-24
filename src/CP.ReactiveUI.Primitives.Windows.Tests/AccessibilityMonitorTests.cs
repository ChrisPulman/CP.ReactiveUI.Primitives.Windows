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

/// <summary>Verifies the accessibility settings of this computer and their stream.</summary>
public sealed class AccessibilityMonitorTests
{
    /// <summary>The handle of a window that existed before the subscription.</summary>
    private const int ExistingWindow = 0x1234;

    /// <summary>The longest time to wait for the shared window.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the settings of this computer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSnapshot_RealComputer_IsPlausibleAsync()
    {
        const double MaximumTextScaleFactor = 2.25;
        var settings = AccessibilityMonitor.GetSnapshot();

        await Assert.That(settings.TextScaleFactor).IsGreaterThanOrEqualTo(1);
        await Assert.That(settings.TextScaleFactor).IsLessThanOrEqualTo(MaximumTextScaleFactor);
        await Assert.That(settings.CaretWidth).IsGreaterThanOrEqualTo(1);
        await Assert.That(settings.MessageDuration).IsGreaterThan(TimeSpan.Zero);
        await Assert.That(settings.HighContrastScheme is not null).IsEqualTo(settings.IsHighContrast);
        await Assert.That(settings).IsEqualTo(AccessibilityMonitor.GetSnapshot());
    }

    /// <summary>Verifies only the messages that Windows sends after a change of these settings cause a read.</summary>
    /// <param name="message">The message.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.WM_SETTINGCHANGE, true)]
    [Arguments(WindowsMessages.WM_SYSCOLORCHANGE, true)]
    [Arguments(WindowsMessages.WM_THEMECHANGED, true)]
    [Arguments(WindowsMessages.WM_DWMCOLORIZATIONCOLORCHANGED, false)]
    [Arguments(WindowsMessages.WM_APP, false)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public async Task IsChange_Message_IsRecognizedAsync(WindowsMessages message, bool expected) =>
        await Assert.That(AccessibilityMonitor.IsChange(new(ExistingWindow, message, 0, 0))).IsEqualTo(expected);

    /// <summary>Verifies the stream starts with the current settings and delivers equal ones once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_Messages_DeliverDistinctSettingsAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new BehaviorSignal<nint>(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        var first = AccessibilityMonitor.GetSnapshot();
        var second = first with { IsHighContrast = !first.IsHighContrast };
        var current = first;
        using var read = AccessibilityMonitor.OverrideReadForTesting(() => current);
        List<AccessibilitySnapshot> values = [];
        using (var subscription = AccessibilityMonitor.ObserveChanges().Subscribe(values.Add))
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

    /// <summary>Verifies the shared window of Windows reports a change after a message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_RealWindow_ReportsChangeAsync()
    {
        const int ReadsWithoutMessage = 2;
        var first = AccessibilityMonitor.GetSnapshot();
        var second = first with { IsHighContrast = !first.IsHighContrast };
        var current = first;
        var reads = 0;
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var read = AccessibilityMonitor.OverrideReadForTesting(() =>
        {
            _ = Interlocked.Increment(ref reads);
            return Volatile.Read(ref current);
        });
        using var subscription = AccessibilityMonitor.ObserveChanges().Subscribe(value =>
        {
            if (value == second)
            {
                _ = completion.TrySetResult(true);
            }
        });

        // The creation of the window causes the second read, so that only the message below can cause a third one.
        var isCreated = SpinWait.SpinUntil(() => Volatile.Read(ref reads) >= ReadsWithoutMessage, Timeout);
        Volatile.Write(ref current, second);
        _ = User32Api.SendMessage((IntPtr)SharedMessageWindow.Handle, WindowsMessages.WM_THEMECHANGED, IntPtr.Zero, IntPtr.Zero);

        await Assert.That(isCreated).IsTrue();
        await Assert.That(await TaskTimeout.WithinAsync(completion.Task, Timeout)).IsTrue();
    }
}
