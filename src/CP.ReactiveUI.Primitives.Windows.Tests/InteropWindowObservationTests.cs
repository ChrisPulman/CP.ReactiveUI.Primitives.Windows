// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the deferred commands and the observable state of a window that belongs to the test.</summary>
public sealed class InteropWindowObservationTests
{
    /// <summary>The first caption of the window.</summary>
    private const string FirstCaption = "First";

    /// <summary>The second caption of the window.</summary>
    private const string SecondCaption = "Second";

    /// <summary>The handle of the synthetic hook.</summary>
    private static readonly IntPtr HookHandle = new(FourThousandThreeHundredTwentyOne);

    /// <summary>Gets a missing window.</summary>
    private static IInteropWindow MissingWindow => null;

    /// <summary>Verifies that the window changes when a command runs and not when it is created.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Commands_ChangeTheWindowWhenTheyRunAsync()
    {
        using var form = CreateForm();
        var window = form.AsInteropWindow();
        var maximize = window.MaximizeOperation();
        var minimize = window.MinimizeOperation();
        var restore = window.RestoreOperation();
        var move = window.MoveToOperation(new(Forty, Sixty));
        await Assert.That(form.WindowState).IsEqualTo(FormWindowState.Normal);
        await Assert.That(form.Location).IsEqualTo(new(Twenty, Forty));

        await Assert.That(maximize.Capture()).IsSameReferenceAs(window);
        await Assert.That(form.WindowState).IsEqualTo(FormWindowState.Maximized);
        await Assert.That(restore.Capture()).IsSameReferenceAs(window);
        await Assert.That(form.WindowState).IsEqualTo(FormWindowState.Normal);
        await Assert.That(minimize.Capture()).IsSameReferenceAs(window);
        await Assert.That(form.WindowState).IsEqualTo(FormWindowState.Minimized);
        await Assert.That(restore.Capture()).IsSameReferenceAs(window);
        await Assert.That(form.WindowState).IsEqualTo(FormWindowState.Normal);
        await Assert.That(move.Capture()).IsSameReferenceAs(window);
        await Assert.That(form.Location).IsEqualTo(new(Forty, Sixty));
    }

    /// <summary>Verifies that the caption is read when the query runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaptionOperation_ReadsTheCurrentCaptionAsync()
    {
        using var form = CreateForm();
        var window = form.AsInteropWindow();
        var query = window.CaptionOperation();
        var first = query.Capture();

        form.Text = SecondCaption;

        await Assert.That(first).IsEqualTo(FirstCaption);
        await Assert.That(query.Capture()).IsEqualTo(SecondCaption);
        await Assert.That(window.Caption).IsEqualTo(SecondCaption);
    }

    /// <summary>Verifies that a window of this process that does not answer cannot stop the search for top-level windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTopLevelWindows_WithAWindowThatDoesNotAnswer_FindsItAsync()
    {
        var limit = TimeSpan.FromSeconds(Ten);
        using var owner = new UnresponsiveWindow(FirstCaption);
        var handle = await TaskTimeout.WithinAsync(owner.Handle, limit);

        var isTopLevel = await TaskTimeout.WithinAsync(Task.Run(() => InteropWindowFactory.CreateFor(handle).IsTopLevel()), limit);
        var found = await TaskTimeout.WithinAsync(Task.Run(() => new List<IInteropWindow>(InteropWindowQueryExtensions.GetTopLevelWindows()).Find(HasHandle)), limit);

        await Assert.That(isTopLevel).IsTrue();
        await Assert.That(found.Caption).IsEqualTo(FirstCaption);

        bool HasHandle(IInteropWindow window) => window.Handle == handle;
    }

    /// <summary>
    /// Verifies that a window which answers with its own text, but gives Windows no title, is no top-level window until the caller read its caption.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsTopLevel_WindowWithOwnTextWithoutATitle_DoesNotHideTheTextAsync()
    {
        using var owner = new SelfTitledWindow(FirstCaption);
        var window = InteropWindowFactory.CreateFor(owner.Handle);

        var isFoundByTitle = window.IsTopLevel();
        var caption = window.GetCaption();
        var isFoundByCaption = window.IsTopLevel();
        window.Caption = string.Empty;
        var isFoundWithoutCaption = window.IsTopLevel();

        await Assert.That(isFoundByTitle).IsFalse();
        await Assert.That(caption).IsEqualTo(FirstCaption);
        await Assert.That(isFoundByCaption).IsTrue();
        await Assert.That(isFoundWithoutCaption).IsFalse();
    }

    /// <summary>Verifies that a window of this process that does not answer cannot stop the thread that delivers the captions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveCaptionChanges_OfAWindowThatDoesNotAnswer_PublishesTheCaptionAsync()
    {
        var limit = TimeSpan.FromSeconds(Ten);
        var operations = new RaisingHookOperations();
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        using var owner = new UnresponsiveWindow(FirstCaption);
        var handle = await TaskTimeout.WithinAsync(owner.Handle, limit);
        using var subscription = InteropWindowFactory.CreateFor(handle).ObserveCaptionChanges().Subscribe(observer);

        await TaskTimeout.WithinAsync(Task.Run(() => operations.Raise(WinEvents.EVENT_OBJECT_NAMECHANGE, handle)), limit);

        await Assert.That(observer.Values).IsEquivalentTo([FirstCaption], CollectionOrdering.Matching);
    }

    /// <summary>Verifies that each new caption of the window is published once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveCaptionChanges_PublishesNewCaptionsAsync()
    {
        using var form = CreateForm();
        var operations = new RaisingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        var subscription = form.AsInteropWindow().ObserveCaptionChanges().Subscribe(observer);
        await Assert.That(observer.Values).IsEmpty();

        operations.Raise(WinEvents.EVENT_OBJECT_NAMECHANGE, form.Handle);
        operations.Raise(WinEvents.EVENT_OBJECT_NAMECHANGE, form.Handle);
        form.Text = SecondCaption;
        operations.Raise(WinEvents.EVENT_OBJECT_NAMECHANGE, HookHandle);
        operations.Raise(WinEvents.EVENT_OBJECT_NAMECHANGE, form.Handle);
        subscription.Dispose();

        await Assert.That(observer.Values).IsEquivalentTo([FirstCaption, SecondCaption], CollectionOrdering.Matching);
        await Assert.That(operations.Removals).IsEqualTo(1);
    }

    /// <summary>Verifies that each new position of the window is published once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveBoundsChanges_PublishesNewBoundsAsync()
    {
        NativeRect[] expected = [new(Twenty, Forty, ThreeHundred, TwoHundred), new(Forty, Sixty, ThreeHundred, TwoHundred)];
        using var version = WindowsVersion.OverrideVersionProviderForTesting(static () => new(Six, One));
        using var form = CreateForm();
        var operations = new RaisingHookOperations();
        using var scope = WinEventHook.OverrideOperationsForTesting(operations);
        var observer = new CoreInteropCoverageTests.RecordingObserver<NativeRect>();
        var subscription = form.AsInteropWindow().ObserveBoundsChanges().Subscribe(observer);
        await Assert.That(observer.Values).IsEmpty();

        operations.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, form.Handle);
        operations.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, form.Handle);
        form.Location = new(Forty, Sixty);
        operations.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, form.Handle);
        subscription.Dispose();

        await Assert.That(observer.Values).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(operations.Removals).IsEqualTo(1);
    }

    /// <summary>Verifies that a missing window or event stream is rejected before anything runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_RejectMissingArgumentsAsync()
    {
        using var events = new ManualObservable<WinEventInfo>();
        Action[] calls =
        [
            () => MissingWindow.ObserveEvents(events),
            static () => InteropWindowFactory.CreateFor(HookHandle).ObserveEvents(null),
            static () => MissingWindow.ObserveCaptionChanges(),
            static () => MissingWindow.ObserveBoundsChanges(),
            static () => MissingWindow.CaptionOperation(),
            static () => MissingWindow.MaximizeOperation(),
            static () => MissingWindow.MinimizeOperation(),
            static () => MissingWindow.RestoreOperation(),
            static () => MissingWindow.MoveToOperation(default),
        ];

        foreach (var call in calls)
        {
            await Assert.That(call).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Shows a window with known bounds. All edges are multiples of four, which Windows scales without rounding on a display with 125 or 175 percent.</summary>
    /// <returns>The window.</returns>
    private static Form CreateForm()
    {
        var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Text = FirstCaption };
        form.Location = new(Twenty, Forty);
        form.Size = new(ThreeHundred, TwoHundred);
        form.Show();
        return form;
    }

    /// <summary>Raises events for chosen windows without installing a native hook.</summary>
    private sealed class RaisingHookOperations : WinEventHook.WinEventHookOperations
    {
        /// <summary>The installed callback.</summary>
        private WinEventHook.WinEventDelegate _callback;

        /// <summary>Gets the number of removed hooks.</summary>
        internal int Removals { get; private set; }

        /// <inheritdoc />
        internal override IntPtr SetWinEventHook(
            WinEvents eventMin,
            WinEvents eventMax,
            WinEventHook.WinEventDelegate callback,
            int processId,
            int threadId,
            WinEventHookFlags hookFlags)
        {
            _callback = callback;
            return HookHandle;
        }

        /// <inheritdoc />
        internal override bool UnhookWinEvent(IntPtr hookHandle)
        {
            Removals++;
            return true;
        }

        /// <summary>Raises one event the way Windows does.</summary>
        /// <param name="winEvent">The event.</param>
        /// <param name="windowHandle">The window that changed.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Raise(WinEvents winEvent, IntPtr windowHandle) =>
            _callback(HookHandle, winEvent, windowHandle, ObjectIdentifiers.Window, Zero, UIntFour, UIntEight);
    }

    /// <summary>Owns a visible window without a title, which answers the requests for its text itself.</summary>
    private sealed class SelfTitledWindow : NativeWindow, IDisposable
    {
        /// <summary>The answer with its terminating null character.</summary>
        private readonly char[] _text;

        /// <summary>Initializes a new instance of the <see cref="SelfTitledWindow"/> class.</summary>
        /// <param name="text">The answer.</param>
        internal SelfTitledWindow(string text)
        {
            _text = [.. text, '\0'];
            CreateHandle(new() { Style = UnresponsiveWindow.VisibleWindowStyle, ExStyle = UnresponsiveWindow.NoActivateStyle, Width = TwoHundred, Height = Hundred });
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => DestroyHandle();

        /// <inheritdoc />
        protected override void WndProc(ref FormsMessage m)
        {
            switch ((WindowsMessages)m.Msg)
            {
                case WindowsMessages.WM_GETTEXT:
                {
                    // The caller always offers more space than this short text needs.
                    Marshal.Copy(_text, Zero, m.LParam, _text.Length);
                    m.Result = new(_text.Length - One);
                    return;
                }

                case WindowsMessages.WM_GETTEXTLENGTH:
                {
                    m.Result = new(_text.Length - One);
                    return;
                }

                default:
                {
                    base.WndProc(ref m);
                    return;
                }
            }
        }
    }
}
