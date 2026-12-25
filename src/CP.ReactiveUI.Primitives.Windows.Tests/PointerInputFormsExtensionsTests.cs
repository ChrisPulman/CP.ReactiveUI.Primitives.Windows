// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the pointer stream of a Windows Forms control.</summary>
public sealed class PointerInputFormsExtensionsTests
{
    /// <summary>The parameter of a pointer message with the identifier 7, whose pointer touches the screen.</summary>
    private const nint PointerInContact = 0x00040007;

    /// <summary>Checks that a missing control throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePointerInput_WithoutControl_ThrowsAsync()
    {
        System.Windows.Forms.Control control = null!;

        await Assert.That(() => control.ObservePointerInput()).Throws<ArgumentNullException>().WithParameterName(nameof(control));
    }

    /// <summary>Checks that each observer gets each message once, and that a late observer gets no old one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePointerInput_SharesTheMessagesOfTheControlAsync()
    {
        var control = new System.Windows.Forms.Control();
        control.CreateControl();
        var stream = control.ObservePointerInput();
        var first = new CoreInteropCoverageTests.RecordingObserver<PointerInput>();
        var second = new CoreInteropCoverageTests.RecordingObserver<PointerInput>();
        var late = new CoreInteropCoverageTests.RecordingObserver<PointerInput>();
        using var firstSubscription = stream.Subscribe(first);
        using var secondSubscription = stream.Subscribe(second);

        _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_POINTERUPDATE, PointerInContact, IntPtr.Zero);
        _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_APP, PointerInContact, IntPtr.Zero);
        using var lateSubscription = stream.Subscribe(late);

        // Windows has no information about a pointer that a program made up.
        await Assert.That(first.Values.Count).IsEqualTo(One);
        await Assert.That(second.Values.Count).IsEqualTo(One);
        await Assert.That(late.Values).IsEmpty();
        await Assert.That(first.Values[Zero].PointerId).IsEqualTo((uint)Seven);
        await Assert.That(first.Values[Zero].IsInContact).IsTrue();
        await Assert.That(first.Values[Zero].Device).IsEqualTo(PointerDeviceKind.Unknown);

        control.Dispose();
        await Assert.That(first.Completed).IsTrue();
        await Assert.That(late.Completed).IsTrue();
    }

    /// <summary>Checks that observers that throw end alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePointerInput_ObserversThatThrow_EndAloneAsync()
    {
        using var control = new System.Windows.Forms.Control();
        control.CreateControl();

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            control.ObservePointerInput(),
            () => _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_POINTERDOWN, PointerInContact, IntPtr.Zero));
    }

    /// <summary>Checks that an observer that comes after the last one left gets no old message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePointerInput_SubscribedAgain_StartsWithoutAnOldMessageAsync()
    {
        using var control = new System.Windows.Forms.Control();
        control.CreateControl();
        var stream = control.ObservePointerInput();
        var first = new CoreInteropCoverageTests.RecordingObserver<PointerInput>();
        var second = new CoreInteropCoverageTests.RecordingObserver<PointerInput>();
        using (stream.Subscribe(first))
        {
            _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_POINTERUPDATE, PointerInContact, IntPtr.Zero);
        }

        using var subscription = stream.Subscribe(second);
        await Assert.That(second.Values).IsEmpty();
        _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_POINTERUP, PointerInContact, IntPtr.Zero);

        await Assert.That(first.Values.Count).IsEqualTo(One);
        await Assert.That(second.Values.Count).IsEqualTo(One);
        await Assert.That(second.Values[Zero].Action).IsEqualTo(PointerAction.Up);
    }

    /// <summary>Checks that the stream of a disposed control completes at once, and that a disposed control has no new stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePointerInput_DisposedControl_CompletesOrThrowsAsync()
    {
        var control = new System.Windows.Forms.Control();
        var stream = control.ObservePointerInput();
        var observer = new CoreInteropCoverageTests.RecordingObserver<PointerInput>();
        control.Dispose();
        using var subscription = stream.Subscribe(observer);

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(() => control.ObservePointerInput()).Throws<ObjectDisposedException>();
    }
}
