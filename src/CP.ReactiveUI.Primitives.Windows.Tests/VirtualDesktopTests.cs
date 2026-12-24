// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the virtual desktop members with a replacement and with the virtual desktop manager of Windows.</summary>
public sealed class VirtualDesktopTests
{
    /// <summary>The HRESULT for a window that has no virtual desktop.</summary>
    private const int ElementNotFound = unchecked((int)0x8002802B);

    /// <summary>The window of the questions.</summary>
    private static readonly IntPtr WindowHandle = new(FourThousandThreeHundredTwentyOne);

    /// <summary>A virtual desktop.</summary>
    private static readonly Guid DesktopId = new("8F4B7C1E-6A0D-4B52-9C3E-2D1F5A7B9E60");

    /// <summary>Verifies each answer of the virtual desktop manager is returned.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_ManagerAnswers_ReturnTheAnswerAsync()
    {
        using var version = UseWindows10();
        var manager = new FakeVirtualDesktopManager(0, DesktopId);
        using var activation = VirtualDesktopExtensions.OverrideActivationForTesting(_ => manager);
        var window = new InteropWindow(WindowHandle);

        var isKnown = window.TryIsOnCurrentVirtualDesktop(out var isOnCurrentDesktop);
        var hasDesktop = window.TryGetVirtualDesktopId(out var desktopId);
        var isMoved = window.TryMoveToVirtualDesktop(DesktopId);

        await Assert.That((isKnown, isOnCurrentDesktop)).IsEqualTo((true, true));
        await Assert.That((hasDesktop, desktopId)).IsEqualTo((true, DesktopId));
        await Assert.That((isMoved, manager.Target)).IsEqualTo((true, DesktopId));
        await Assert.That(manager.Windows).IsEquivalentTo([WindowHandle, WindowHandle, WindowHandle]);
    }

    /// <summary>Verifies a failure gives the default value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_ManagerFails_ReturnFalseAsync()
    {
        using var version = UseWindows10();
        using var activation = VirtualDesktopExtensions.OverrideActivationForTesting(static _ => new FakeVirtualDesktopManager(ElementNotFound, DesktopId));

        await AssertFailureAsync(new(WindowHandle));
    }

    /// <summary>Verifies a computer without the virtual desktop manager gives the default value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_NoManager_ReturnFalseAsync()
    {
        using var version = UseWindows10();
        using var activation = VirtualDesktopExtensions.OverrideActivationForTesting(static _ => throw new InvalidOperationException("The class is not registered."));

        await AssertFailureAsync(new(WindowHandle));
    }

    /// <summary>Verifies a window without an identifier of a virtual desktop is on none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetVirtualDesktopId_EmptyIdentifier_ReturnsFalseAsync()
    {
        using var version = UseWindows10();
        using var activation = VirtualDesktopExtensions.OverrideActivationForTesting(static _ => new FakeVirtualDesktopManager(0, Guid.Empty));

        await Assert.That(new InteropWindow(WindowHandle).TryGetVirtualDesktopId(out _)).IsFalse();
    }

    /// <summary>Verifies nothing is created before Windows 10, where every window is on the only desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_BeforeWindows10_CreateNothingAsync()
    {
        using var version = WindowsVersion.OverrideVersionProviderForTesting(static () => new(Six, One));
        var creations = 0;
        using var activation = VirtualDesktopExtensions.OverrideActivationForTesting(_ => ++creations);
        var window = new InteropWindow(WindowHandle);

        await Assert.That((window.TryIsOnCurrentVirtualDesktop(out var isOnCurrentDesktop), isOnCurrentDesktop)).IsEqualTo((true, true));
        await Assert.That(window.TryGetVirtualDesktopId(out _)).IsFalse();
        await Assert.That(window.TryMoveToVirtualDesktop(DesktopId)).IsFalse();
        await Assert.That(creations).IsEqualTo(Zero);
    }

    /// <summary>Verifies the manager of Windows. A session without virtual desktops gives no identifier.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_RealWindow_StayOnTheirDesktopAsync()
    {
        using var form = new Form();
        form.Show();
        var window = form.AsInteropWindow();

        var hasDesktop = window.TryGetVirtualDesktopId(out var desktopId);

        await Assert.That(hasDesktop).IsEqualTo(desktopId != Guid.Empty);
        await Assert.That(!hasDesktop || window.TryMoveToVirtualDesktop(desktopId)).IsTrue();
        await Assert.That(!hasDesktop || (window.TryIsOnCurrentVirtualDesktop(out var isOnCurrentDesktop) && isOnCurrentDesktop)).IsTrue();
    }

    /// <summary>Verifies a missing window has no virtual desktop. Windows does not document whether it calls that window visible.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingHandle_HaveNoDesktopAsync()
    {
        var window = new InteropWindow(IntPtr.Zero);
        var isKnown = window.TryIsOnCurrentVirtualDesktop(out var isOnCurrentDesktop);
        var hasDesktop = window.TryGetVirtualDesktopId(out var desktopId);

        await Assert.That(isKnown || !isOnCurrentDesktop).IsTrue();
        await Assert.That((hasDesktop, desktopId)).IsEqualTo((false, Guid.Empty));
        await Assert.That(window.TryMoveToVirtualDesktop(DesktopId)).IsFalse();
    }

    /// <summary>Verifies each change is published once and other windows are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveCloakedChanges_Events_ArePublishedOnceAsync()
    {
        var hook = new HookOperationsStub(new(One));
        using var scope = WinEventHook.OverrideOperationsForTesting(hook);
        var observer = new CoreInteropCoverageTests.RecordingObserver<bool>();
        var subscription = new InteropWindow(WindowHandle).ObserveCloakedChanges().Subscribe(observer);

        hook.Raise(WinEvents.EVENT_OBJECT_CLOAKED, WindowHandle);
        hook.Raise(WinEvents.EVENT_OBJECT_CLOAKED, WindowHandle);
        hook.Raise(WinEvents.EVENT_OBJECT_UNCLOAKED, new(One));
        hook.Raise(WinEvents.EVENT_OBJECT_UNCLOAKED, WindowHandle);
        subscription.Dispose();

        await Assert.That(hook.Range).IsEqualTo((WinEvents.EVENT_OBJECT_CLOAKED, WinEvents.EVENT_OBJECT_UNCLOAKED));
        await Assert.That(observer.Values).IsEquivalentTo([true, false], CollectionOrdering.Matching);
        await Assert.That(hook.Removals).IsEqualTo(One);
    }

    /// <summary>Verifies a missing window is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingWindow_AreRejectedAsync()
    {
        IInteropWindow window = null;

        await Assert.That(() => window.TryIsOnCurrentVirtualDesktop(out _)).Throws<ArgumentNullException>();
        await Assert.That(() => window.TryGetVirtualDesktopId(out _)).Throws<ArgumentNullException>();
        await Assert.That(() => window.TryMoveToVirtualDesktop(DesktopId)).Throws<ArgumentNullException>();
        await Assert.That(() => window.ObserveCloakedChanges()).Throws<ArgumentNullException>();
    }

    /// <summary>Lets the library see Windows 10.</summary>
    /// <returns>A scope that restores the version.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable UseWindows10() => WindowsVersion.OverrideVersionProviderForTesting(static () => new(Ten, Zero));

    /// <summary>Verifies all three members fail and return default values.</summary>
    /// <param name="window">The window.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertFailureAsync(InteropWindow window)
    {
        var isKnown = window.TryIsOnCurrentVirtualDesktop(out var isOnCurrentDesktop);
        var hasDesktop = window.TryGetVirtualDesktopId(out var desktopId);

        await Assert.That((isKnown, isOnCurrentDesktop)).IsEqualTo((false, false));
        await Assert.That((hasDesktop, desktopId)).IsEqualTo((false, Guid.Empty));
        await Assert.That(window.TryMoveToVirtualDesktop(DesktopId)).IsFalse();
    }
}
