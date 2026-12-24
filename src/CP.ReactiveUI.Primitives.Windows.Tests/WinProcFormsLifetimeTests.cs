// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the lifetime of the window-message stream of a Windows Forms control.</summary>
public sealed class WinProcFormsLifetimeTests
{
    /// <summary>Verifies that the stream validates its control when it is created.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveWindowMessages_RejectsMissingControlsAsync()
    {
        System.Windows.Forms.Control control = null;

        await Assert.That(() => control.ObserveWindowMessages()).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the same stream delivers messages again after its subscription was disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveWindowMessages_CanBeSubscribedAgainAsync()
    {
        using var control = new RecreatableControl();
        control.CreateControl();
        var stream = control.ObserveWindowMessages();
        var first = new CoreInteropCoverageTests.RecordingObserver<WindowMessageInfo>();
        var second = new CoreInteropCoverageTests.RecordingObserver<WindowMessageInfo>();
        stream.Subscribe(first).Dispose();
        using var subscription = stream.Subscribe(second);

        SendApplicationMessage(control);

        await Assert.That(CountApplicationMessages(first)).IsEqualTo(0);
        await Assert.That(CountApplicationMessages(second)).IsEqualTo(One);
    }

    /// <summary>Verifies that the stream follows a recreated handle and completes with the control.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveWindowMessages_FollowsTheControlUntilItIsDisposedAsync()
    {
        var control = new RecreatableControl();
        control.CreateControl();
        var stream = control.ObserveWindowMessages();
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowMessageInfo>();
        using var subscription = stream.Subscribe(observer);
        control.Recreate();
        SendApplicationMessage(control);

        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(CountApplicationMessages(observer)).IsEqualTo(One);

        control.Dispose();
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(() => control.ObserveWindowMessages()).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that a control without a window completes the stream when it is disposed, before or after the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveWindowMessages_CompletesForADisposedControlAsync()
    {
        var control = new RecreatableControl();
        var subscribedStream = control.ObserveWindowMessages();
        var lateStream = control.ObserveWindowMessages();
        var subscribed = new CoreInteropCoverageTests.RecordingObserver<WindowMessageInfo>();
        var late = new CoreInteropCoverageTests.RecordingObserver<WindowMessageInfo>();
        using var subscription = subscribedStream.Subscribe(subscribed);
        control.Dispose();
        using var lateSubscription = lateStream.Subscribe(late);

        await Assert.That(subscribed.Completed).IsTrue();
        await Assert.That(late.Completed).IsTrue();
    }

    /// <summary>Sends an application message to the control.</summary>
    /// <param name="control">The control that receives the message.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SendApplicationMessage(RecreatableControl control) =>
        _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_APP, 0, 0);

    /// <summary>Counts the application messages of an observer.</summary>
    /// <param name="observer">The observer to inspect.</param>
    /// <returns>The number of application messages.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CountApplicationMessages(CoreInteropCoverageTests.RecordingObserver<WindowMessageInfo> observer) =>
        observer.Values.FindAll(static message => message.Message == WindowsMessages.WM_APP).Count;

    /// <summary>A control that can replace its window handle on request.</summary>
    private sealed class RecreatableControl : System.Windows.Forms.Control
    {
        /// <summary>Destroys the window handle and creates a new one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Recreate() => RecreateHandle();
    }
}
