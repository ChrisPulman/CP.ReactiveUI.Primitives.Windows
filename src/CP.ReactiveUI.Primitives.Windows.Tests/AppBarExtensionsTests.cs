// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using TUnit.Assertions.Enums;
using FormBorderStyle = System.Windows.Forms.FormBorderStyle;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies windows that are docked to an edge of the screen.</summary>
public sealed class AppBarExtensionsTests
{
    /// <summary>The thickness of the app bar.</summary>
    private const int Thickness = 40;

    /// <summary>ABN_STATECHANGE, which an app bar does not need.</summary>
    private const int StateChanged = 0;

    /// <summary>ABN_POSCHANGED, which reports another free area.</summary>
    private const int PositionChanged = 1;

    /// <summary>ABN_FULLSCREENAPP, which reports a full-screen application.</summary>
    private const int FullScreenApp = 2;

    /// <summary>The bounds at the top of the display of the fake taskbar.</summary>
    private static readonly NativeRect TopBounds = new(-One, Twenty, NineHundred, Thickness);

    /// <summary>Verifies the area at each edge, next to a taskbar at the bottom of the display.</summary>
    /// <param name="edge">The screen edge.</param>
    /// <param name="left">The expected left side.</param>
    /// <param name="top">The expected top.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AppBarEdges.Left, -1, 20, 40, 250)]
    [Arguments(AppBarEdges.Top, -1, 20, 900, 40)]
    [Arguments(AppBarEdges.Right, 859, 20, 40, 250)]
    [Arguments(AppBarEdges.Bottom, -1, 230, 900, 40)]
    public async Task DockToEdge_Edge_TakesFreeAreaAsync(AppBarEdges edge, int left, int top, int width, int height)
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new() { TaskbarHeight = Fifty };
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = taskbar.Dock(messages, edge, Thickness).Subscribe(placements);

        NativeRect expected = new(left, top, width, height);
        await Assert.That(taskbar.LastData.AppBarEdge).IsEqualTo(edge);
        await Assert.That(taskbar.Moves).IsEquivalentTo([expected]);
        await Assert.That(placements.Values).IsEquivalentTo([new AppBarPlacement(expected, false)]);
    }

    /// <summary>Verifies the order of the calls from the registration to its removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DockToEdge_Subscription_RegistersUntilDisposalAsync()
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new();
        var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(static _ => { });
        await Assert.That(taskbar.LastData.ToWindowHandle()).IsEqualTo((IntPtr)FakeAppBarTaskbar.WindowHandle);
        await Assert.That(taskbar.LastData.CallbackMessageIdentifier).IsEqualTo(FakeAppBarTaskbar.GetCallbackMessage());
        await Assert.That(taskbar.AllowedMessages)
            .IsEquivalentTo([FakeAppBarTaskbar.GetCallbackMessage(), TaskbarCreatedMessage.GetIdentifier()], CollectionOrdering.Matching);

        subscription.Dispose();
        subscription.Dispose();

        await Assert.That(taskbar.Calls).IsEquivalentTo(
            [
                nameof(AppBarMessages.New),
                nameof(AppBarMessages.QueryPosition),
                nameof(AppBarMessages.SetPosition),
                FakeAppBarTaskbar.Move,
                nameof(AppBarMessages.Remove),
            ],
            CollectionOrdering.Matching);
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies the position is set only when the free area changed, because Windows notifies the app bar after each change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PositionChanged_FreeArea_MovesOnlyWhenDifferentAsync()
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new();
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = taskbar.Dock(messages, AppBarEdges.Bottom, Thickness).Subscribe(placements);

        Notify(messages, PositionChanged, Zero);
        await Assert.That(taskbar.Count(AppBarMessages.QueryPosition)).IsEqualTo(Two);
        await Assert.That(taskbar.Count(AppBarMessages.SetPosition)).IsEqualTo(One);

        taskbar.TaskbarHeight = Fifty;
        Notify(messages, PositionChanged, Zero);
        taskbar.TaskbarHeight = Zero;
        Send(messages, WindowsMessages.WM_DISPLAYCHANGE);
        taskbar.HasDisplay = false;
        Send(messages, WindowsMessages.WM_DISPLAYCHANGE);
        Notify(messages, StateChanged, Zero);

        await Assert.That(taskbar.Count(AppBarMessages.QueryPosition)).IsEqualTo(Four);
        await Assert.That(taskbar.Count(AppBarMessages.SetPosition)).IsEqualTo(Three);
        await Assert.That(placements.Values.Count).IsEqualTo(Three);
        await Assert.That(placements.Values[Zero]).IsEqualTo(placements.Values[Two]);
        await Assert.That(placements.Values[Zero].Bounds.Top - placements.Values[One].Bounds.Top).IsEqualTo(Fifty);
    }

    /// <summary>Verifies a notification that arrives while a position is set wins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PositionChanged_DuringSetPosition_KeepsLatestAsync()
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new();
        taskbar.DuringSetPosition = () =>
        {
            taskbar.DuringSetPosition = null;
            taskbar.TaskbarHeight = Fifty;
            Notify(messages, PositionChanged, Zero);
        };
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = taskbar.Dock(messages, AppBarEdges.Bottom, Thickness).Subscribe(placements);

        NativeRect expected = new(-One, TwoHundred + Thirty, NineHundred, Thickness);
        await Assert.That(taskbar.Count(AppBarMessages.SetPosition)).IsEqualTo(Two);
        await Assert.That(taskbar.Moves).IsEquivalentTo([expected]);
        await Assert.That(placements.Values).IsEquivalentTo([new AppBarPlacement(expected, false)]);
    }

    /// <summary>Verifies the taskbar gets the reports that it needs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowMessages_AreReportedAsync()
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new();
        using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(static _ => { });
        var count = taskbar.Calls.Count;

        Send(messages, WindowsMessages.WM_ACTIVATE);
        Send(messages, WindowsMessages.WM_NULL);
        Send(messages, WindowsMessages.WM_WINDOWPOSCHANGED);

        await Assert.That(taskbar.Calls.GetRange(count, taskbar.Calls.Count - count)).IsEquivalentTo(
            [nameof(AppBarMessages.Activate), nameof(AppBarMessages.WindowPositionChanged)],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the window goes behind a full-screen application and comes back to its former place.</summary>
    /// <param name="isTopmost">Whether the window was topmost.</param>
    /// <param name="expected">HWND_TOP or HWND_TOPMOST from winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, -1)]
    public async Task FullScreenApp_Window_ChangesOrderAsync(bool isTopmost, int expected)
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new() { IsTopmost = isTopmost };
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(placements);

        Notify(messages, FullScreenApp, Zero);
        Notify(messages, FullScreenApp, One);
        taskbar.IsTopmost = false;
        Notify(messages, FullScreenApp, One);
        Notify(messages, FullScreenApp, Zero);

        await Assert.That(taskbar.Orders).IsEquivalentTo([One, expected], CollectionOrdering.Matching);
        await Assert.That(placements.Values).IsEquivalentTo(
            [new AppBarPlacement(TopBounds, false), new AppBarPlacement(TopBounds, true), new AppBarPlacement(TopBounds, false)],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the window is registered and placed again by a new taskbar, also while a full-screen application is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TaskbarCreated_Window_IsDockedAgainAsync()
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new();
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(placements);
        taskbar.Calls.Clear();

        Send(messages, (WindowsMessages)TaskbarCreatedMessage.GetIdentifier());
        await Assert.That(taskbar.Calls).IsEquivalentTo(
            [
                nameof(AppBarMessages.Remove),
                nameof(AppBarMessages.New),
                nameof(AppBarMessages.QueryPosition),
                nameof(AppBarMessages.SetPosition),
                FakeAppBarTaskbar.Move,
            ],
            CollectionOrdering.Matching);
        await Assert.That(placements.Values.Count).IsEqualTo(Two);
        await Assert.That(taskbar.Orders).IsEmpty();

        Notify(messages, FullScreenApp, One);
        Send(messages, (WindowsMessages)TaskbarCreatedMessage.GetIdentifier());
        await Assert.That(taskbar.Orders).IsEquivalentTo([One, Zero], CollectionOrdering.Matching);
        await Assert.That(placements.Values.Count).IsEqualTo(Four);
        await Assert.That(placements.Values[Three].IsFullScreenAppOpen).IsFalse();
    }

    /// <summary>Verifies a refused registration ends the stream and does not remove the registration of another subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_Refused_EndsStreamAsync()
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new() { IsAccepting = false };
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(placements);

        await Assert.That(placements.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(taskbar.Calls).IsEquivalentTo([nameof(AppBarMessages.New)]);
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies each end of the window ends the docking once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_End_RemovesRegistrationOnceAsync()
    {
        var failure = new InvalidOperationException("window");
        Action<IObserver<WindowMessageInfo>>[] ends =
        [
            static observer => observer.OnNext(FakeAppBarTaskbar.CreateMessage((uint)WindowsMessages.WM_DESTROY, Zero, Zero)),
            static observer => observer.OnCompleted(),
            observer => observer.OnError(failure),
        ];
        foreach (var end in ends)
        {
            UncheckedObservable<WindowMessageInfo> messages = new();
            FakeAppBarTaskbar taskbar = new();
            var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
            using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(placements);

            end(messages.Observer);
            await Assert.That(placements.Error is null ? null : failure).IsSameReferenceAs(placements.Error);
            await Assert.That(placements.Completed).IsEqualTo(placements.Error is null);

            foreach (var repeated in ends)
            {
                repeated(messages.Observer);
            }

            await Assert.That(taskbar.Count(AppBarMessages.Remove)).IsEqualTo(One);
            await Assert.That(messages.Detachments).IsEqualTo(One);
        }
    }

    /// <summary>Verifies a window that ends during the subscription is not registered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_EndsDuringSubscription_IsNotRegisteredAsync()
    {
        FakeAppBarTaskbar taskbar = new();
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using ManualObservable<WindowMessageInfo> messages = new(FakeAppBarTaskbar.CreateMessage((uint)WindowsMessages.WM_DESTROY, Zero, Zero), true);
        using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(placements);

        await Assert.That(placements.Completed).IsTrue();
        await Assert.That(taskbar.Calls).IsEmpty();
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies an observer that throws ends the docking, and the exception does not reach the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observer_Throws_EndsDockingAsync()
    {
        using var log = new RecordedLog();
        using var messages = new ManualObservable<WindowMessageInfo>();
        FakeAppBarTaskbar taskbar = new();
        var failure = new InvalidOperationException("observer");
        using var subscription = taskbar.Dock(messages, AppBarEdges.Top, Thickness).Subscribe(
            placement => _ = placement.IsFullScreenAppOpen ? throw failure : placement,
            static _ => { });

        await Assert.That(() => Notify(messages, FullScreenApp, One)).ThrowsNothing();

        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
        await Assert.That(log.ObserverFailures[Zero]).IsSameReferenceAs(failure);
        await Assert.That(taskbar.Count(AppBarMessages.Remove)).IsEqualTo(One);
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies the arguments, and a WPF window that has no handle yet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DockToEdge_InvalidArguments_FailAsync()
    {
        const AppBarEdges BelowEdges = (AppBarEdges)(-One);
        const AppBarEdges AboveEdges = (AppBarEdges)Four;
        using var form = new Form();
        Window window = new();
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        using var subscription = window.DockToEdge(AppBarEdges.Top, Thickness).Subscribe(placements);
        window.Close();

        await Assert.That(placements.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(static () => ((Form)null!).DockToEdge(AppBarEdges.Top, Thickness)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ((Window)null!).DockToEdge(AppBarEdges.Top, Thickness)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => form.DockToEdge(BelowEdges, Thickness)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => form.DockToEdge(AboveEdges, Thickness)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => form.DockToEdge(AppBarEdges.Top, Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies a real form is docked at the top of its display, or there is no taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DockToEdge_RealForm_TakesTopOfDisplayAsync()
    {
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        var isDestroyed = false;
        Rectangle bounds;
        using (var form = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false })
        {
            form.HandleDestroyed += (_, _) => isDestroyed = true;
            _ = form.DockToEdge(AppBarEdges.Top, Thickness).Subscribe(placements);
            form.Show();
            FormsApplication.DoEvents();
            bounds = form.Bounds;
        }

        await Assert.That(isDestroyed).IsTrue();
        await AssertDockedAsync(placements, bounds.Height);
    }

    /// <summary>Verifies a real WPF window is docked at the top of its display, or there is no taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DockToEdge_RealWindow_TakesTopOfDisplayAsync()
    {
        var placements = new CoreInteropCoverageTests.RecordingObserver<AppBarPlacement>();
        var information = WindowInfo.Create();
        Window window = new() { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false };
        try
        {
            window.Show();
            _ = window.DockToEdge(AppBarEdges.Top, Thickness).Subscribe(placements);
            FormsApplication.DoEvents();
            _ = User32Api.GetWindowInfo(new WindowInteropHelper(window).Handle, ref information);
        }
        finally
        {
            window.Close();
        }

        await AssertDockedAsync(placements, information.Bounds.Height);
    }

    /// <summary>Verifies the end of a docking of a real window.</summary>
    /// <param name="placements">The received placements.</param>
    /// <param name="height">The height of the window.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task AssertDockedAsync(CoreInteropCoverageTests.RecordingObserver<AppBarPlacement> placements, int height)
    {
        if (placements.Error is not null)
        {
            await Assert.That(placements.Error).IsTypeOf<InvalidOperationException>();
            return;
        }

        await Assert.That(placements.Completed).IsTrue();
        await Assert.That(placements.Values[placements.Values.Count - One].Bounds.Height).IsEqualTo(Thickness);
        await Assert.That(height).IsEqualTo(Thickness);
    }

    /// <summary>Sends a notification of the taskbar.</summary>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="notification">The ABN value.</param>
    /// <param name="parameter">The long parameter.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Notify(ManualObservable<WindowMessageInfo> messages, int notification, int parameter) =>
        messages.OnNext(FakeAppBarTaskbar.CreateMessage(FakeAppBarTaskbar.GetCallbackMessage(), notification, parameter));

    /// <summary>Sends a message without parameters.</summary>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="message">The message.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Send(ManualObservable<WindowMessageInfo> messages, WindowsMessages message) =>
        messages.OnNext(FakeAppBarTaskbar.CreateMessage((uint)message, Zero, Zero));
}
