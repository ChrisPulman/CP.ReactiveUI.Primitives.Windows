// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies what a taskbar button keeps, when it calls Windows, and how it reports clicks.</summary>
public sealed class TaskbarButtonTests
{
    /// <summary>The handle of the test window.</summary>
    private const int Window = 100;

    /// <summary>The handle of the window that replaces the test window.</summary>
    private const int NewWindow = 200;

    /// <summary>The identifier of the first thumbnail button.</summary>
    private const int FirstButton = 0xA000;

    /// <summary>The notification code for a click on a thumbnail button.</summary>
    private const int Clicked = 0x1800;

    /// <summary>The number of bits below the notification code.</summary>
    private const int CodeOffset = 16;

    /// <summary>The call that lets the window receive the message about a new taskbar button.</summary>
    private const string AllowCreated = "100 allow TaskbarButtonCreated";

    /// <summary>The call that lets the window receive clicks on its thumbnail buttons.</summary>
    private const string AllowClicks = "100 allow command";

    /// <summary>The call that lets the new window receive the message about a new taskbar button.</summary>
    private const string NewCreatedMessage = "200 allow TaskbarButtonCreated";

    /// <summary>The call that lets the new window receive clicks on its thumbnail buttons.</summary>
    private const string NewClicks = "200 allow command";

    /// <summary>The call that adds hidden thumbnail buttons to the new window.</summary>
    private const string NewButtons = "200 add 7: ";

    /// <summary>The call that shows complete progress for the new window.</summary>
    private const string NewProgress = "200 progress Normal 1000/1000";

    /// <summary>The call that hides all thumbnail buttons.</summary>
    private const string NoButtons = "100 update 7: ";

    /// <summary>The call that removes the progress.</summary>
    private const string NoProgress = "100 progress None 0/1000";

    /// <summary>The call that removes the small icon.</summary>
    private const string NoOverlay = "100 overlay none ''";

    /// <summary>The part of the window that the tests show in the thumbnail.</summary>
    private static readonly NativeRect Clip = new(0, 0, Ten, Ten);

    /// <summary>Verifies settings before the window exists make no call, and Windows gets all of them when it created the taskbar button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Setters_NoWindow_AreSentWithTaskbarButtonAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create(IntPtr.Zero, messages, api);

        await Assert.That(SetEverything(button)).IsEquivalentTo([false, false, false, false, false]);
        await Assert.That(api.Calls).IsEmpty();

        messages.OnNext(CreateMessage(0, WindowsMessages.WM_NULL, 0));
        await Assert.That(api.Calls).IsEmpty();

        messages.OnNext(CreateCreatedMessage(Window));
        await Assert.That(api.Calls).IsEquivalentTo(
            [
                AllowCreated,
                AllowClicks,
                "100 add 7: Play Next",
                "100 progress Normal 250/1000",
                "100 overlay icon 'Busy'",
                "100 tooltip Player",
                "100 clip 10",
            ],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies settings that Windows refuses are sent again, and accepted ones are kept for the next taskbar button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Setters_Refused_AreSentAgainAsync()
    {
        FakeTaskbarListApi api = new() { IsAccepting = false };
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        var refused = SetEverything(button);
        api.IsAccepting = true;
        api.Calls.Clear();
        messages.OnNext(CreateCreatedMessage(Window));
        var restored = api.Calls.Count;
        messages.OnNext(CreateCreatedMessage(Window));

        await Assert.That(refused).IsEquivalentTo([false, false, false, false, false]);
        await Assert.That(restored).IsEqualTo(Six);
        await Assert.That(api.Calls.Count).IsEqualTo(Twelve);
        await Assert.That(SetEverything(button)).IsEquivalentTo([true, true, true, true, true]);
    }

    /// <summary>Verifies a taskbar button without settings causes no calls, also when it is created again and at the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_NoSettings_ChangesNothingAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        messages.OnNext(CreateCreatedMessage(Window));
        button.Dispose();

        await Assert.That(api.Calls).IsEquivalentTo([AllowCreated]);
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Verifies the thumbnail buttons are added once for each taskbar button and changed after that.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetThumbnailButtons_NewTaskbarButton_AddsAgainAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var icon = CreateIcon();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        api.Calls.Clear();

        _ = button.SetThumbnailButtons([new(icon, "A")]);
        _ = button.SetThumbnailButtons([]);
        messages.OnNext(CreateCreatedMessage(Window));
        _ = button.SetThumbnailButtons([new(icon, "B"), new(icon, "C")]);

        await Assert.That(api.Calls).IsEquivalentTo(
            [AllowClicks, "100 add 7: A", NoButtons, AllowClicks, "100 add 7: ", "100 update 7: B C"],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the buttons are changed when the taskbar still has the ones from before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetThumbnailButtons_AdditionRefused_ChangesButtonsAsync()
    {
        FakeTaskbarListApi api = new() { IsAcceptingNewButtons = false };
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        api.Calls.Clear();

        await Assert.That(button.SetThumbnailButtons([])).IsTrue();
        await Assert.That(button.SetThumbnailButtons([])).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo([AllowClicks, "100 add 7: ", NoButtons, NoButtons], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the value is limited and converted to thousandths.</summary>
    /// <param name="state">The state.</param>
    /// <param name="value">The value.</param>
    /// <param name="expected">The expected call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TaskbarProgressState.Normal, 0.2504, "100 progress Normal 250/1000")]
    [Arguments(TaskbarProgressState.Normal, -1.0, "100 progress Normal 0/1000")]
    [Arguments(TaskbarProgressState.Normal, double.NaN, "100 progress Normal 0/1000")]
    [Arguments(TaskbarProgressState.Paused, 2.0, "100 progress Paused 1000/1000")]
    [Arguments(TaskbarProgressState.Error, 1.0, "100 progress Error 1000/1000")]
    [Arguments(TaskbarProgressState.Indeterminate, 0.5, "100 progress Indeterminate 0/1000")]
    [Arguments(TaskbarProgressState.None, 0.5, NoProgress)]
    public async Task SetProgress_Value_IsConvertedAsync(TaskbarProgressState state, double value, string expected)
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        var isAccepted = button.SetProgress(state, value);

        await Assert.That(isAccepted).IsTrue();
        await Assert.That(api.Calls[api.Calls.Count - 1]).IsEqualTo(expected);
    }

    /// <summary>Verifies an equal value needs no call, but only when Windows accepted the last one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetProgress_SameValue_CallsWindowsOnceAsync()
    {
        FakeTaskbarListApi api = new() { IsAccepting = false };
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        api.Calls.Clear();
        var refused = button.SetProgress(HalfFloat);
        api.IsAccepting = true;
        var accepted = button.SetProgress(HalfFloat);
        var repeated = button.SetProgress(HalfFloat);
        var paused = button.SetProgress(TaskbarProgressState.Paused, HalfFloat);
        var cleared = button.ClearProgress();

        await Assert.That(refused).IsFalse();
        await Assert.That(accepted && repeated && paused && cleared).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo(
            ["100 progress Normal 500/1000", "100 progress Normal 500/1000", "100 progress Paused 500/1000", NoProgress],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the small icon is a copy, so the caller can release its own one, and it can be replaced and removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetOverlayIcon_CallerReleasesIcon_KeepsCopyAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        IntPtr original;
        using (var icon = CreateIcon())
        {
            original = icon.UseNativeHandle(static handle => handle);
            _ = button.SetOverlayIcon(icon, "One");
        }

        var copy = api.OverlayIcon;
        messages.OnNext(CreateCreatedMessage(Window));
        var restored = api.OverlayIcon;
        var isCopyOpen = IsOpen(copy);
        using (var icon = CreateIcon())
        {
            _ = button.SetOverlayIcon(icon, "Two");
        }

        var secondCopy = api.OverlayIcon;
        var isReplacedOpen = IsOpen(copy);
        _ = button.ClearOverlayIcon();

        await Assert.That(copy).IsNotEqualTo(original);
        await Assert.That(restored).IsEqualTo(copy);
        await Assert.That((isCopyOpen, isReplacedOpen, IsOpen(secondCopy))).IsEqualTo((true, false, false));
        await Assert.That(api.Calls).IsEquivalentTo(
            [AllowCreated, "100 overlay icon 'One'", "100 overlay icon 'One'", "100 overlay icon 'Two'", NoOverlay],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the copies of the thumbnail icons stay open while the taskbar can need them, and no longer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetThumbnailButtons_Replaced_ReleasesIconsAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var icon = CreateIcon();
        var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        _ = button.SetThumbnailButtons([new(icon, "A")]);
        var first = (IntPtr)api.Buttons[0].hIcon;
        var isFirstOpen = IsOpen(first);
        _ = button.SetThumbnailButtons([new(icon, "B")]);
        var second = (IntPtr)api.Buttons[0].hIcon;
        var isReplacedOpen = IsOpen(first);
        var isSecondOpen = IsOpen(second);
        button.Dispose();

        await Assert.That((isFirstOpen, isReplacedOpen, isSecondOpen, IsOpen(second))).IsEqualTo((true, false, true, false));
        await Assert.That(icon.IsClosed).IsFalse();
    }

    /// <summary>Verifies removed settings are not sent to a new taskbar button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clear_AllSettings_AreNotSentAgainAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        _ = SetEverything(button);
        api.Calls.Clear();
        _ = button.ClearProgress();
        _ = button.ClearOverlayIcon();
        _ = button.SetThumbnailToolTip(null);
        _ = button.ClearThumbnailClip();
        await Assert.That(api.Calls).IsEquivalentTo(
            [NoProgress, NoOverlay, "100 tooltip none", "100 clip 0"],
            CollectionOrdering.Matching);

        api.Calls.Clear();
        messages.OnNext(CreateCreatedMessage(Window));

        await Assert.That(api.Calls).IsEquivalentTo([AllowClicks, "100 add 7: Play Next"], CollectionOrdering.Matching);
    }

    /// <summary>Verifies only a click on one of the seven buttons is reported, with the position of the button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveThumbnailButtonClicks_Messages_ReportsPositionsAsync()
    {
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, new FakeTaskbarListApi());
        List<int> positions = [];
        using var subscription = button.ObserveThumbnailButtonClicks().Subscribe(positions.Add);

        messages.OnNext(CreateClick(FirstButton));
        messages.OnNext(CreateClick(FirstButton + Six));
        messages.OnNext(CreateClick(FirstButton - One));
        messages.OnNext(CreateClick(FirstButton + Seven));
        messages.OnNext(CreateMessage(Window, WindowsMessages.WM_COMMAND, FirstButton));
        messages.OnNext(CreateMessage(Window, WindowsMessages.WM_SYSCOMMAND, (Clicked << CodeOffset) | FirstButton));

        await Assert.That(positions).IsEquivalentTo([Zero, Six], CollectionOrdering.Matching);
    }

    /// <summary>Verifies an observer that throws loses only its own subscription, and nothing is thrown into the window procedure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveThumbnailButtonClicks_ObserverThrows_EndsAloneAsync()
    {
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, new FakeTaskbarListApi());

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(button.ObserveThumbnailButtonClicks(), () => messages.OnNext(CreateClick(FirstButton)));
    }

    /// <summary>Verifies an observer can dispose the controller while it gets a click, for example to close the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_InsideClick_CompletesClicksAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        _ = button.SetProgress(One);
        CoreInteropCoverageTests.RecordingObserver<int> other = new();
        List<int> positions = [];
        var isCompleted = false;
        using var first = button.ObserveThumbnailButtonClicks().Subscribe(
            position =>
            {
                positions.Add(position);
                button.Dispose();
            },
            static _ => { },
            () => isCompleted = true);
        using var second = button.ObserveThumbnailButtonClicks().Subscribe(other);
        messages.OnNext(CreateClick(FirstButton));
        messages.OnNext(CreateClick(FirstButton));

        await Assert.That(positions).IsEquivalentTo([Zero]);
        await Assert.That(isCompleted && other.Completed).IsTrue();
        await Assert.That(messages.HasObservers).IsFalse();
        await Assert.That(api.Calls[api.Calls.Count - 1]).IsEqualTo(NoProgress);
    }

    /// <summary>Verifies the settings follow the window when it creates its handle again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_NewHandle_MoveSettingsAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        List<int> positions = [];
        using var subscription = button.ObserveThumbnailButtonClicks().Subscribe(positions.Add);
        _ = button.SetProgress(One);
        _ = button.SetThumbnailButtons([]);
        api.Calls.Clear();
        messages.OnNext(CreateMessage(NewWindow, WindowsMessages.WM_NULL, 0));
        messages.OnNext(CreateCreatedMessage(NewWindow));
        messages.OnNext(CreateMessage(NewWindow, WindowsMessages.WM_COMMAND, (Clicked << CodeOffset) | FirstButton));

        await Assert.That(positions).IsEquivalentTo([Zero]);
        await Assert.That(api.Calls).IsEquivalentTo(
            [NewCreatedMessage, NewClicks, NewButtons, NewProgress],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies a new window has none of the settings, so equal progress and equal buttons are sent before Windows reports its taskbar button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Setters_NewHandle_AreSentAgainAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        _ = button.SetProgress(One);
        _ = button.SetThumbnailButtons([]);
        api.Calls.Clear();
        messages.OnNext(CreateMessage(NewWindow, WindowsMessages.WM_NULL, 0));
        _ = button.SetProgress(One);
        _ = button.SetThumbnailButtons([]);

        await Assert.That(api.Calls).IsEquivalentTo(
            [NewCreatedMessage, NewProgress, NewClicks, NewButtons],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies the end of the window completes the clicks, and later settings do not use the old handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_Completed_CompleteClicksAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        CoreInteropCoverageTests.RecordingObserver<int> before = new();
        CoreInteropCoverageTests.RecordingObserver<int> after = new();
        using var first = button.ObserveThumbnailButtonClicks().Subscribe(before);
        messages.Complete();
        using var second = button.ObserveThumbnailButtonClicks().Subscribe(after);
        var isAccepted = button.SetProgress(One);
        button.Dispose();

        await Assert.That(before.Completed && after.Completed).IsTrue();
        await Assert.That(isAccepted).IsFalse();
        await Assert.That(api.Calls).IsEquivalentTo([AllowCreated]);
    }

    /// <summary>Verifies an error of the messages ends the clicks with the same error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_Fail_EndClicksWithErrorAsync()
    {
        InvalidOperationException failure = new("messages");
        using Signal<WindowMessageInfo> messages = new();
        using var button = TaskbarButton.Create((IntPtr)Window, messages, new FakeTaskbarListApi());
        CoreInteropCoverageTests.RecordingObserver<int> before = new();
        CoreInteropCoverageTests.RecordingObserver<int> after = new();
        using var first = button.ObserveThumbnailButtonClicks().Subscribe(before);
        messages.OnError(failure);
        using var second = button.ObserveThumbnailButtonClicks().Subscribe(after);

        await Assert.That(before.Error).IsSameReferenceAs(failure);
        await Assert.That(after.Error).IsSameReferenceAs(failure);
        await Assert.That(button.SetProgress(One)).IsFalse();
    }

    /// <summary>Verifies the disposal removes every setting once and completes the clicks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_Settings_AreRemovedOnceAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        CoreInteropCoverageTests.RecordingObserver<int> before = new();
        CoreInteropCoverageTests.RecordingObserver<int> after = new();
        using var first = button.ObserveThumbnailButtonClicks().Subscribe(before);
        _ = SetEverything(button);
        api.Calls.Clear();
        button.Dispose();
        button.Dispose();
        using var second = button.ObserveThumbnailButtonClicks().Subscribe(after);

        await Assert.That(before.Completed && after.Completed).IsTrue();
        await Assert.That(messages.HasObservers).IsFalse();
        await Assert.That(api.Calls).IsEquivalentTo(
            [NoProgress, NoOverlay, "100 tooltip none", "100 clip 0", NoButtons],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies every public member that changes the taskbar button reports the disposal, and the operators only stop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_Disposed_ThrowAsync()
    {
        using ManualObservable<WindowMessageInfo> messages = new();
        using var icon = CreateIcon();
        var button = TaskbarButton.Create((IntPtr)Window, messages, new FakeTaskbarListApi());
        button.Dispose();
        Action[] members =
        [
            () => button.SetProgress(One),
            () => button.SetProgress(TaskbarProgressState.Paused, One),
            () => button.ClearProgress(),
            () => button.SetOverlayIcon(icon, string.Empty),
            () => button.ClearOverlayIcon(),
            () => button.SetThumbnailButtons([]),
            () => button.SetThumbnailToolTip(null),
            () => button.SetThumbnailClip(Clip),
            () => button.ClearThumbnailClip(),
        ];
        foreach (var member in members)
        {
            await Assert.That(member).ThrowsExactly<ObjectDisposedException>();
        }

        await Assert.That(button.TrySetProgress(TaskbarProgressState.Normal, One)).IsFalse();
    }

    /// <summary>Verifies wrong arguments are rejected before anything changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongArguments_ThrowAsync()
    {
        FakeTaskbarListApi api = new();
        using ManualObservable<WindowMessageInfo> messages = new();
        using var icon = CreateIcon();
        using SafeIconHandle missingIcon = new(IntPtr.Zero);
        using var button = TaskbarButton.Create((IntPtr)Window, messages, api);
        api.Calls.Clear();
        ThumbnailButton entry = new(icon, "Entry");

        await Assert.That(static () => TaskbarButton.Create(IntPtr.Zero, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => button.SetOverlayIcon(null!, string.Empty)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => button.SetOverlayIcon(icon, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => button.SetOverlayIcon(missingIcon, string.Empty)).ThrowsExactly<ArgumentException>().WithParameterName(nameof(icon));
        await Assert.That(() => button.SetThumbnailButtons(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => button.SetThumbnailButtons([entry, null!])).ThrowsExactly<ArgumentException>();
        await Assert.That(() => button.SetThumbnailButtons([entry, new(missingIcon, "No icon")])).ThrowsExactly<ArgumentException>().WithParameterName("buttons");
        await Assert.That(() => button.SetThumbnailButtons([entry, entry, entry, entry, entry, entry, entry, entry])).ThrowsExactly<ArgumentException>();
        await Assert.That(TaskbarButton.MaximumThumbnailButtons).IsEqualTo(Seven);
        await Assert.That(api.Calls).IsEmpty();
    }

    /// <summary>Creates an icon that the test owns.</summary>
    /// <returns>The icon.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SafeIconHandle CreateIcon() => Icons.NativeIconMethods.CopyIcon(SystemIcons.Information.Handle);

    /// <summary>Determines whether an icon still exists.</summary>
    /// <param name="handle">The icon.</param>
    /// <returns><see langword="true"/> when Windows can copy it.</returns>
    private static bool IsOpen(IntPtr handle)
    {
        using var copy = Icons.NativeIconMethods.CopyIcon(handle);
        return !copy.IsInvalid;
    }

    /// <summary>Changes every setting, and releases the icon after that.</summary>
    /// <param name="button">The taskbar button.</param>
    /// <returns>The results.</returns>
    private static bool[] SetEverything(TaskbarButton button)
    {
        using var icon = CreateIcon();
        return
        [
            button.SetThumbnailClip(Clip),
            button.SetThumbnailToolTip("Player"),
            button.SetOverlayIcon(icon, "Busy"),
            button.SetProgress(QuarterFloat),
            button.SetThumbnailButtons([new(icon, "Play"), new(icon, "Next")]),
        ];
    }

    /// <summary>Creates a message.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessageInfo CreateMessage(long window, WindowsMessages message, long wordParameter) =>
        WindowMessageInfo.Create(window, (int)message, wordParameter, 0);

    /// <summary>Creates the message about a new taskbar button.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessageInfo CreateCreatedMessage(long window) =>
        CreateMessage(window, (WindowsMessages)WindowsMessage.RegisterWindowsMessage("TaskbarButtonCreated"), 0);

    /// <summary>Creates the message about a click on a thumbnail button.</summary>
    /// <param name="identifier">The identifier of the button.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessageInfo CreateClick(int identifier) =>
        CreateMessage(Window, WindowsMessages.WM_COMMAND, (Clicked << CodeOffset) | identifier);
}
