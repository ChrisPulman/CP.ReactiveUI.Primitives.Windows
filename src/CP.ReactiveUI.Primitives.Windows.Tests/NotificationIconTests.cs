// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the notification icon with a fake taskbar, and once with the taskbar of this computer.</summary>
public sealed class NotificationIconTests
{
    /// <summary>The number of an icon.</summary>
    private const int Id = 5;

    /// <summary>The title of a balloon.</summary>
    private const string Title = "title";

    /// <summary>The text of a balloon.</summary>
    private const string Text = "text";

    /// <summary>A number that makes the long parameter of the messages negative.</summary>
    private const int LargeId = 0xFFFE;

    /// <summary>E_FAIL from winerror.h.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The longest time to wait for the taskbar of this computer.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Verifies the icon is added on another thread than the one of the window, and removed before the window is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_ExistingWindow_AddsIconUntilHiddenAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        var shown = new CoreInteropCoverageTests.RecordingObserver<bool>();
        using var subscription = icon.ObserveShown().Subscribe(shown);

        icon.Show();
        icon.Show();
        await Assert.That(icon.IsShown).IsFalse();
        await Assert.That(taskbar.Calls).IsEquivalentTo([FakeTaskbar.Allow, FakeTaskbar.Allow], CollectionOrdering.Matching);

        taskbar.RunQueued();
        await Assert.That(icon.IsShown).IsTrue();
        await Assert.That(taskbar.Calls).IsEquivalentTo(
            [FakeTaskbar.Allow, FakeTaskbar.Allow, FakeTaskbar.Delete, FakeTaskbar.Add, FakeTaskbar.SetVersion],
            CollectionOrdering.Matching);
        await Assert.That(taskbar.AllowedMessages).IsEquivalentTo([TaskbarCreatedMessage.GetIdentifier(), taskbar.Last.CallbackMessage], CollectionOrdering.Matching);
        await Assert.That(taskbar.Last.WindowHandle).IsEqualTo((IntPtr)FakeTaskbar.WindowHandle);
        await Assert.That(taskbar.Last.Id).IsEqualTo((uint)Id);
        await Assert.That(taskbar.Last.IconHandle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(taskbar.Last.Identity).IsEqualTo(Guid.Empty);

        var wasObserved = false;
        taskbar.Notified = operation => wasObserved |= operation == FakeTaskbar.Delete && taskbar.Messages.HasObservers;
        icon.Hide();
        icon.Hide();
        await Assert.That(wasObserved).IsTrue();
        await Assert.That(taskbar.Messages.HasObservers).IsFalse();
        await Assert.That(taskbar.Calls.FindAll(static call => call == FakeTaskbar.Delete).Count).IsEqualTo(Two);
        await Assert.That(shown.Values).IsEquivalentTo([false, true, false], CollectionOrdering.Matching);
        await Assert.That(shown.Completed).IsFalse();

        icon.Show();
        taskbar.RunQueued();
        await Assert.That(icon.IsShown).IsTrue();
    }

    /// <summary>Verifies an icon that waits for its window is not known to the taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_LaterWindow_AddsIconThenAsync()
    {
        using var taskbar = new FakeTaskbar(Zero);
        using var icon = taskbar.CreateIcon(Id);

        icon.Show();
        taskbar.CreateTaskbar();
        taskbar.RunQueued();
        icon.Hide();
        await Assert.That(taskbar.Calls).IsEmpty();

        icon.Show();
        taskbar.Handles.OnNext(FakeTaskbar.WindowHandle);
        taskbar.RunQueued();
        await Assert.That(icon.IsShown).IsTrue();

        taskbar.Handles.OnNext(Zero);
        await Assert.That(icon.IsShown).IsFalse();
    }

    /// <summary>Verifies an icon that was hidden before the other thread added it is not added, and only once when it is shown again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hide_QueuedIcon_IsNotAddedAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);

        icon.Show();
        icon.Hide();
        taskbar.RunQueued();
        await Assert.That(taskbar.Calls).DoesNotContain(FakeTaskbar.Add);
        await Assert.That(icon.IsShown).IsFalse();

        icon.Show();
        icon.Hide();
        icon.Show();
        taskbar.RunQueued();
        await Assert.That(taskbar.Calls.FindAll(static call => call == FakeTaskbar.Add).Count).IsEqualTo(One);
        await Assert.That(icon.IsShown).IsTrue();
    }

    /// <summary>Verifies an icon that the taskbar refuses is added to the next taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_RefusedIcon_WaitsForNextTaskbarAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        taskbar.Refused.UnionWith([FakeTaskbar.Add, FakeTaskbar.Modify]);

        icon.ShowBalloon(new(Title, Text));
        icon.Show();
        taskbar.RunQueued();
        await Assert.That(icon.IsShown).IsFalse();
        await Assert.That(taskbar.Calls).DoesNotContain(FakeTaskbar.SetVersion);

        taskbar.Refused.Clear();
        taskbar.CreateTaskbar();
        taskbar.RunQueued();
        await Assert.That(icon.IsShown).IsTrue();
        await Assert.That(taskbar.Last.Balloon!.Text).IsEqualTo(Text);
    }

    /// <summary>Verifies an icon counts as shown when a busy taskbar added it although the call failed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_BusyTaskbar_FindsAddedIconAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        _ = taskbar.Refused.Add(FakeTaskbar.Add);

        icon.Show();
        taskbar.RunQueued();

        await Assert.That(icon.IsShown).IsTrue();
        await Assert.That(taskbar.Calls.GetRange(Two, Four)).IsEquivalentTo(
            [FakeTaskbar.Delete, FakeTaskbar.Add, FakeTaskbar.Modify, FakeTaskbar.SetVersion],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies a new taskbar gets the current icon and tooltip, but not the balloon that was already shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TaskbarCreated_ShownIcon_AddsCurrentStateAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        using var other = FakeTaskbar.CreateHandle();
        var shown = new CoreInteropCoverageTests.RecordingObserver<bool>();
        using var subscription = icon.ObserveShown().Subscribe(shown);
        var original = taskbar.Last.IconHandle;
        icon.SetIcon(other);
        icon.SetToolTip("new");
        icon.ShowBalloon(new(Title, Text));
        var changed = taskbar.Last.IconHandle;
        var calls = taskbar.Calls.Count;

        taskbar.CreateTaskbar();
        await Assert.That(taskbar.Calls.Count).IsEqualTo(calls);

        taskbar.RunQueued();
        await Assert.That(taskbar.Calls.GetRange(taskbar.Calls.Count - Three, Three)).IsEquivalentTo(
            [FakeTaskbar.Delete, FakeTaskbar.Add, FakeTaskbar.SetVersion],
            CollectionOrdering.Matching);
        await Assert.That(taskbar.Last.ToolTip).IsEqualTo("new");
        await Assert.That(changed).IsNotEqualTo(original);
        await Assert.That(taskbar.Last.IconHandle).IsEqualTo(changed);
        await Assert.That(taskbar.Last.ChangesBalloon).IsFalse();
        await Assert.That(taskbar.Last.Balloon).IsNull();
        await Assert.That(shown.Values).IsEquivalentTo([true], CollectionOrdering.Matching);
    }

    /// <summary>Verifies each documented message has its action, also with a position left of and above the primary display.</summary>
    /// <param name="message">The low word of the long parameter.</param>
    /// <param name="expected">The action.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.NIN_SELECT, NotificationIconEventKind.Select)]
    [Arguments(WindowsMessages.NIN_KEYSELECT, NotificationIconEventKind.KeySelect)]
    [Arguments(WindowsMessages.WM_LBUTTONDBLCLK, NotificationIconEventKind.DoubleClick)]
    [Arguments(WindowsMessages.WM_MBUTTONUP, NotificationIconEventKind.MiddleClick)]
    [Arguments(WindowsMessages.WM_CONTEXTMENU, NotificationIconEventKind.ContextMenu)]
    [Arguments(WindowsMessages.NIN_POPUPOPEN, NotificationIconEventKind.PopupOpen)]
    [Arguments(WindowsMessages.NIN_POPUPCLOSE, NotificationIconEventKind.PopupClose)]
    [Arguments(WindowsMessages.NIN_BALLOONSHOW, NotificationIconEventKind.BalloonShown)]
    [Arguments(WindowsMessages.NIN_BALLOONHIDE, NotificationIconEventKind.BalloonHidden)]
    [Arguments(WindowsMessages.NIN_BALLOONTIMEOUT, NotificationIconEventKind.BalloonTimedOut)]
    [Arguments(WindowsMessages.NIN_BALLOONUSERCLICK, NotificationIconEventKind.BalloonClicked)]
    public async Task ObserveEvents_Message_HasActionAndPositionAsync(WindowsMessages message, NotificationIconEventKind expected)
    {
        const int LeftAndAbove = unchecked((int)0xFFF6_FF9C);
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var subscription = icon.ObserveEvents().Subscribe(events);

        taskbar.Send(message, Id, LeftAndAbove);

        await Assert.That(events.Values.Count).IsEqualTo(One);
        await Assert.That(events.Values[Zero].Kind).IsEqualTo(expected);
        await Assert.That(events.Values[Zero].Position).IsEqualTo(new(-Hundred, -Ten));
    }

    /// <summary>Verifies the other messages of the window have no effect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_OtherMessages_AreIgnoredAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var subscription = icon.ObserveEvents().Subscribe(events);
        var calls = taskbar.Calls.Count;

        taskbar.Send(WindowsMessages.WM_MOUSEMOVE);
        taskbar.Send(WindowsMessages.NIN_SELECT, Id + One, Zero);
        taskbar.Messages.OnNext(new(FakeTaskbar.WindowHandle, WindowsMessages.WM_SETTINGCHANGE, Zero, (Id << Sixteen) | (int)WindowsMessages.NIN_SELECT));

        await Assert.That(events.Values).IsEmpty();
        await Assert.That(taskbar.Calls.Count).IsEqualTo(calls);
    }

    /// <summary>Verifies the derived streams have only their actions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveSelections_Actions_AreFilteredAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        var selections = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        var requests = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var selectionSubscription = icon.ObserveSelections().Subscribe(selections);
        using var requestSubscription = icon.ObserveContextMenuRequests().Subscribe(requests);

        taskbar.Send(WindowsMessages.NIN_SELECT);
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        taskbar.Send(WindowsMessages.NIN_KEYSELECT);

        await Assert.That(selections.Values.ConvertAll(static action => action.Kind))
            .IsEquivalentTo([NotificationIconEventKind.Select, NotificationIconEventKind.KeySelect], CollectionOrdering.Matching);
        await Assert.That(requests.Values.ConvertAll(static action => action.Kind)).IsEquivalentTo([NotificationIconEventKind.ContextMenu], CollectionOrdering.Matching);
    }

    /// <summary>Verifies two icons share the window, and neither gets the messages of the other one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_SecondIcon_KeepsFirstOneAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var first = CreateShownIcon(taskbar);
        using var second = taskbar.CreateIcon(LargeId);
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var subscription = second.ObserveEvents().Subscribe(events);
        taskbar.Requests.Clear();

        second.Show();
        taskbar.RunQueued();
        taskbar.Send(WindowsMessages.NIN_SELECT, Id, Zero);
        taskbar.Send(WindowsMessages.NIN_KEYSELECT, LargeId, Zero);

        await Assert.That(second.IsShown).IsTrue();
        await Assert.That(taskbar.Requests.TrueForAll(static request => request.Id == LargeId)).IsTrue();
        await Assert.That(events.Values.ConvertAll(static action => action.Kind)).IsEquivalentTo([NotificationIconEventKind.KeySelect], CollectionOrdering.Matching);
    }

    /// <summary>Verifies an icon with a GUID has its own message, so it does not depend on the number in the messages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_IconWithIdentity_AcceptsEveryNumberAsync()
    {
        var identity = Guid.NewGuid();
        using var taskbar = new FakeTaskbar();
        using var numbered = CreateShownIcon(taskbar);
        var numberedMessage = taskbar.Last.CallbackMessage;
        using var handle = FakeTaskbar.CreateHandle();
        using var icon = new NotificationIcon(handle, identity, Id + One, taskbar.CreateOperations());
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var subscription = icon.ObserveEvents().Subscribe(events);

        icon.Show();
        taskbar.RunQueued();
        taskbar.Send(WindowsMessages.NIN_SELECT, Zero, Zero);

        await Assert.That(icon.IsShown).IsTrue();
        await Assert.That(taskbar.Last.Identity).IsEqualTo(identity);
        await Assert.That(taskbar.Last.CallbackMessage).IsNotEqualTo(numberedMessage);
        await Assert.That(events.Values.Count).IsEqualTo(One);
    }

    /// <summary>Verifies changes before the icon is shown reach the taskbar with the icon, and later ones immediately.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetToolTip_BeforeAndAfterShow_ReachesTaskbarAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        using var other = FakeTaskbar.CreateHandle();

        icon.SetToolTip("first");
        icon.SetIcon(other);
        await Assert.That(taskbar.Requests).IsEmpty();

        icon.Show();
        taskbar.RunQueued();
        await Assert.That(taskbar.Last.ToolTip).IsEqualTo("first");

        icon.SetToolTip("second");
        await Assert.That(taskbar.Calls[taskbar.Calls.Count - One]).IsEqualTo(FakeTaskbar.Modify);
        await Assert.That(taskbar.Last.ToolTip).IsEqualTo("second");
        await Assert.That(taskbar.Last.ChangesBalloon).IsFalse();
    }

    /// <summary>Verifies the last balloon waits for the icon, and is sent once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowBalloon_BeforeShow_WaitsForIconAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        NotificationBalloon balloon = new(Title, "second balloon");

        icon.ShowBalloon(new(Title, "first balloon"));
        icon.ShowBalloon(balloon);
        icon.ShowBalloon(new(Title, "real-time") { IsRealTime = true });
        icon.Show();
        taskbar.RunQueued();

        await Assert.That(taskbar.Requests.FindAll(static request => request.ChangesBalloon).Count).IsEqualTo(One);
        await Assert.That(taskbar.Calls[taskbar.Calls.Count - One]).IsEqualTo(FakeTaskbar.Modify);
        await Assert.That(taskbar.Last.Balloon).IsSameReferenceAs(balloon);
        await Assert.That(taskbar.Last.BalloonIconHandle).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Verifies a waiting balloon is dropped by the methods that remove it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HideBalloon_WaitingBalloon_DropsItAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);

        icon.ShowBalloon(new(Title, Text));
        icon.HideBalloon();
        icon.Show();
        taskbar.RunQueued();
        await Assert.That(taskbar.Last.ChangesBalloon).IsFalse();

        icon.Hide();
        icon.ShowBalloon(new(Title, Text));
        icon.Hide();
        icon.Show();
        taskbar.RunQueued();
        await Assert.That(taskbar.Last.ChangesBalloon).IsFalse();
    }

    /// <summary>Verifies a shown icon shows and removes a balloon immediately, with a copy of its custom icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowBalloon_ShownIcon_ChangesBalloonAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        using var custom = FakeTaskbar.CreateHandle();
        NotificationBalloon balloon = new(Title, Text) { Icon = NotificationBalloonIcon.Custom, CustomIcon = custom, IsRealTime = true };

        icon.ShowBalloon(balloon);
        await Assert.That(taskbar.Last.Balloon).IsSameReferenceAs(balloon);
        await Assert.That(taskbar.Last.BalloonIconHandle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(custom.UseNativeHandle(static handle => handle)).IsNotEqualTo(taskbar.Last.BalloonIconHandle);

        icon.HideBalloon();
        await Assert.That(taskbar.Last.ChangesBalloon).IsTrue();
        await Assert.That(taskbar.Last.Balloon).IsNull();

        icon.ShowBalloon(new(Title, Text) { Icon = NotificationBalloonIcon.Custom });
        await Assert.That(taskbar.Last.BalloonIconHandle).IsEqualTo(IntPtr.Zero);

        icon.ShowBalloon(new(Title, Text) { Icon = NotificationBalloonIcon.Warning, CustomIcon = custom });
        await Assert.That(taskbar.Last.BalloonIconHandle).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Verifies the copies of the icons are destroyed when they are replaced, and at the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetIcon_FormerCopies_AreDestroyedAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var picture = FakeTaskbar.CreateHandle();
        NotificationBalloon balloon = new(Title, Text) { Icon = NotificationBalloonIcon.Custom, CustomIcon = picture };
        var icon = CreateShownIcon(taskbar);
        icon.ShowBalloon(balloon);
        var first = taskbar.Last;
        await Assert.That(Exists(first.IconHandle)).IsTrue();
        await Assert.That(Exists(first.BalloonIconHandle)).IsTrue();

        icon.SetIcon(picture);
        icon.ShowBalloon(balloon);
        var second = taskbar.Last;
        await Assert.That(Exists(first.IconHandle)).IsFalse();
        await Assert.That(Exists(first.BalloonIconHandle)).IsFalse();
        await Assert.That(Exists(second.IconHandle)).IsTrue();
        await Assert.That(Exists(second.BalloonIconHandle)).IsTrue();

        icon.Dispose();
        await Assert.That(Exists(second.IconHandle)).IsFalse();
        await Assert.That(Exists(second.BalloonIconHandle)).IsFalse();
    }

    /// <summary>Verifies the position is only returned when Windows knows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetBounds_Status_DecidesAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        NativeRect expected = new(One, Two, Three, Four);

        taskbar.Bounds = (Zero, expected);
        var isKnown = icon.TryGetBounds(out var bounds);
        await Assert.That(isKnown).IsTrue();
        await Assert.That(bounds).IsEqualTo(expected);
        await Assert.That(taskbar.Last.WindowHandle).IsEqualTo((IntPtr)FakeTaskbar.WindowHandle);
        await Assert.That(taskbar.Last.Id).IsEqualTo((uint)Id);

        taskbar.Bounds = (Failure, expected);
        isKnown = icon.TryGetBounds(out bounds);
        await Assert.That(isKnown).IsFalse();
        await Assert.That(bounds.IsEmpty).IsTrue();
    }

    /// <summary>Verifies the focus request returns the answer of the taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReturnFocus_Taskbar_AnswersAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);

        await Assert.That(icon.ReturnFocus()).IsTrue();
        await Assert.That(taskbar.Calls[taskbar.Calls.Count - One]).IsEqualTo(FakeTaskbar.SetFocus);

        _ = taskbar.Refused.Add(FakeTaskbar.SetFocus);
        await Assert.That(icon.ReturnFocus()).IsFalse();
    }

    /// <summary>Verifies the arguments of the methods.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Methods_InvalidArguments_ThrowAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        using var invalid = new SafeIconHandle();
        using var valid = FakeTaskbar.CreateHandle();

        await Assert.That(static () => new NotificationIcon(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => new NotificationIcon(invalid)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => new NotificationIcon(valid, Guid.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => icon.SetIcon(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => icon.SetIcon(invalid)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => icon.SetToolTip(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => icon.ShowBalloon(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => icon.ShowBalloon(new(Title, Text) { Icon = NotificationBalloonIcon.Custom, CustomIcon = invalid }))
            .ThrowsExactly<ArgumentException>();
        icon.SetToolTip("still works");
        await Assert.That(taskbar.Last.ToolTip).IsEqualTo("still works");
    }

    /// <summary>Verifies the end of an icon: the streams complete, also for later observers, and the methods throw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ShownIcon_CompletesStreamsAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var handle = FakeTaskbar.CreateHandle();
        var icon = CreateShownIcon(taskbar);
        var shown = new CoreInteropCoverageTests.RecordingObserver<bool>();
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var shownSubscription = icon.ObserveShown().Subscribe(shown);
        using var eventSubscription = icon.ObserveEvents().Subscribe(events);

        icon.Dispose();
        icon.Dispose();

        await Assert.That(taskbar.Calls[taskbar.Calls.Count - One]).IsEqualTo(FakeTaskbar.Delete);
        await Assert.That(taskbar.Messages.HasObservers).IsFalse();
        await Assert.That(icon.IsShown).IsFalse();
        await Assert.That(shown.Values).IsEquivalentTo([true, false], CollectionOrdering.Matching);
        await Assert.That(shown.Completed).IsTrue();
        await Assert.That(events.Completed).IsTrue();

        var laterShown = new CoreInteropCoverageTests.RecordingObserver<bool>();
        var laterEvents = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var laterShownSubscription = icon.ObserveShown().Subscribe(laterShown);
        using var laterEventSubscription = icon.ObserveEvents().Subscribe(laterEvents);
        await Assert.That(laterShown.Values).IsEquivalentTo([false], CollectionOrdering.Matching);
        await Assert.That(laterShown.Completed).IsTrue();
        await Assert.That(laterEvents.Completed).IsTrue();

        Action[] actions =
        [
            icon.Show,
            icon.Hide,
            icon.HideBalloon,
            () => icon.SetIcon(handle),
            () => icon.SetToolTip(Text),
            () => icon.ShowBalloon(new(Title, Text)),
            () => icon.ReturnFocus(),
            () => icon.TryGetBounds(out _),
        ];
        foreach (var action in actions)
        {
            await Assert.That(action).ThrowsExactly<ObjectDisposedException>();
        }
    }

    /// <summary>Verifies an observer can dispose the icon that called it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InsideObserver_EndsIconAsync()
    {
        using var taskbar = new FakeTaskbar();
        var icon = CreateShownIcon(taskbar);
        using var subscription = icon.ObserveSelections().Subscribe(_ => icon.Dispose());

        taskbar.Send(WindowsMessages.NIN_SELECT);

        await Assert.That(icon.IsShown).IsFalse();
        await Assert.That(taskbar.Messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies an observer that throws loses only its own subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEvents_ThrowingObservers_EndAloneAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(icon.ObserveEvents(), () => taskbar.Send(WindowsMessages.NIN_SELECT));
        await Assert.That(icon.IsShown).IsTrue();
    }

    /// <summary>Verifies a window that cannot be created ends the event streams with the error, and the icon can be shown again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_WindowError_ReachesObserversAsync()
    {
        var failure = new Win32Exception(Five);
        UncheckedObservable<WindowMessage> messages = new();
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        var selections = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var eventSubscription = icon.ObserveEvents().Subscribe(events);
        using var selectionSubscription = icon.ObserveSelections().Subscribe(selections);
        var menuSelections = new CoreInteropCoverageTests.RecordingObserver<NotificationMenuItem>();
        using var menuSubscription = icon.ObserveMenuSelections().Subscribe(menuSelections);
        using (SharedMessageWindow.OverrideStreamsForTesting(messages, taskbar.Handles, FakeTaskbar.WindowHandle))
        {
            icon.Show();
            messages.Observer.OnError(failure);
            messages.Observer.OnError(failure);
        }

        await Assert.That(events.Error).IsSameReferenceAs(failure);
        await Assert.That(selections.Error).IsSameReferenceAs(failure);
        await Assert.That(menuSelections.Error).IsSameReferenceAs(failure);
        await Assert.That(messages.Detachments).IsEqualTo(One);

        var laterEvents = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var laterSubscription = icon.ObserveEvents().Subscribe(laterEvents);
        icon.Show();
        taskbar.RunQueued();
        taskbar.Send(WindowsMessages.NIN_SELECT);
        await Assert.That(icon.IsShown).IsTrue();
        await Assert.That(laterEvents.Values.Count).IsEqualTo(One);
    }

    /// <summary>Verifies an error of the window is not thrown when nobody observes the icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_WindowErrorWithoutObservers_HidesIconAsync()
    {
        UncheckedObservable<WindowMessage> messages = new();
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, taskbar.Handles, FakeTaskbar.WindowHandle);
        icon.Show();

        await Assert.That(() => messages.Observer.OnError(new Win32Exception(Five))).ThrowsNothing();
        await Assert.That(icon.IsShown).IsFalse();
    }

    /// <summary>Verifies a window that was closed ends the icon but not its event streams.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_ClosedWindow_CanBeRepeatedAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        var shown = new CoreInteropCoverageTests.RecordingObserver<bool>();
        var events = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var shownSubscription = icon.ObserveShown().Subscribe(shown);
        using var eventSubscription = icon.ObserveEvents().Subscribe(events);

        taskbar.Messages.Complete();
        await Assert.That(icon.IsShown).IsFalse();
        await Assert.That(events.Completed).IsFalse();

        icon.Show();
        taskbar.RunQueued();
        await Assert.That(shown.Values).IsEquivalentTo([true, false, true], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a subscription that fails is reported to the caller, and the icon can be shown again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_FailedSubscription_CanBeRepeatedAsync()
    {
        var failure = new InvalidOperationException("window");
        UncheckedObservable<WindowMessage> messages = new(failure);
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        using (SharedMessageWindow.OverrideStreamsForTesting(messages, taskbar.Handles, FakeTaskbar.WindowHandle))
        {
            await Assert.That(icon.Show).Throws<InvalidOperationException>();
        }

        icon.Show();
        taskbar.RunQueued();
        await Assert.That(icon.IsShown).IsTrue();
    }

    /// <summary>Verifies notifications of the window that arrive after the icon was hidden have no effect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hide_LateNotifications_AreIgnoredAsync()
    {
        UncheckedObservable<WindowMessage> messages = new();
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, taskbar.Handles, FakeTaskbar.WindowHandle);
        icon.Show();
        icon.Hide();
        var calls = taskbar.Calls.Count;

        messages.Observer.OnNext(new(FakeTaskbar.WindowHandle, (WindowsMessages)TaskbarCreatedMessage.GetIdentifier(), Zero, Zero));
        taskbar.RunQueued();

        await Assert.That(taskbar.Calls.Count).IsEqualTo(calls);
        await Assert.That(icon.IsShown).IsFalse();
    }

    /// <summary>Verifies a window that ends during the subscription is not used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_EndedWindow_DoesNotCallTaskbarAsync()
    {
        using var messages = new Signal<WindowMessage>();
        messages.OnCompleted();
        using var taskbar = new FakeTaskbar();
        using var icon = taskbar.CreateIcon(Id);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, taskbar.Handles, FakeTaskbar.WindowHandle);

        icon.Show();
        taskbar.RunQueued();

        await Assert.That(taskbar.Calls).IsEmpty();
        await Assert.That(icon.IsShown).IsFalse();
    }

    /// <summary>
    /// Verifies every member with the taskbar of this computer, which can also be missing or refuse the icon. The GUID is always the same,
    /// because Windows remembers each one.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_RealTaskbar_EndsHiddenAsync()
    {
        using var handle = FakeTaskbar.CreateHandle();
        using var icon = new NotificationIcon(handle);
        using var identified = new NotificationIcon(handle, new("6E1B4F0A-3C55-4B7D-9A39-0D5B1C1E7F42"));
        var shown = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = icon.ObserveShown().Where(static isShown => isShown).Subscribe(isShown => shown.TrySetResult(isShown));

        icon.SetToolTip("CP.ReactiveUI.Primitives.Windows");
        icon.SetMenu([new("&Close")]);
        icon.Show();
        identified.Show();
        _ = await Task.WhenAny(shown.Task, Task.Delay(Timeout));
        icon.SetIcon(handle);
        icon.ShowBalloon(new(Title, Text) { IsSilent = true });
        icon.HideBalloon();
        var isKnown = icon.TryGetBounds(out var bounds);
        await Assert.That(isKnown || bounds.IsEmpty).IsTrue();
        _ = icon.ReturnFocus();
        icon.Hide();
        identified.Hide();

        await Assert.That(icon.IsShown).IsFalse();
        await Assert.That(identified.IsShown).IsFalse();
    }

    /// <summary>Checks whether a handle still belongs to an icon.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns><see langword="true"/> when Windows can copy the icon.</returns>
    private static bool Exists(IntPtr handle)
    {
        using var copy = NativeIconMethods.CopyIcon(handle);
        return !copy.IsInvalid;
    }

    /// <summary>Creates an icon that the taskbar shows.</summary>
    /// <param name="taskbar">The taskbar.</param>
    /// <returns>The icon.</returns>
    private static NotificationIcon CreateShownIcon(FakeTaskbar taskbar)
    {
        var icon = taskbar.CreateIcon(Id);
        icon.Show();
        taskbar.RunQueued();
        return icon;
    }
}
