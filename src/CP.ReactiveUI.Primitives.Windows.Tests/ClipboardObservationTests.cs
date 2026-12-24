// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies clipboard capture ownership without accessing the system clipboard.</summary>
public sealed class ClipboardObservationTests
{
    /// <summary>The managed value captured from a synthetic update.</summary>
    private const int CapturedValue = 42;

    /// <summary>The first text on the clipboard.</summary>
    private const string FirstText = "first";

    /// <summary>The second text on the clipboard.</summary>
    private const string SecondText = "second";

    /// <summary>The handle of the shared message window.</summary>
    private static readonly IntPtr SharedWindow = new(FortyTwo);

    /// <summary>The handle of a window of the caller.</summary>
    private static readonly IntPtr CallerWindow = new(FortyThree);

    /// <summary>Reads the current text for each run and closes the clipboard before the result is available.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_OpensTheClipboardForEachRunAsync()
    {
        using var clipboard = new TextClipboard { Text = FirstText };
        var read = ClipboardObservation.Read(token => (Text: token.GetAsUnicodeString(), clipboard.IsOpen));
        var readForCaller = ClipboardObservation.Read(static token => token.GetAsUnicodeString(), CallerWindow);
        await Assert.That(clipboard.Owners).IsEmpty();

        var first = read.Capture();
        clipboard.Text = SecondText;
        var second = readForCaller.Capture();

        await Assert.That(first).IsEqualTo((FirstText, true));
        await Assert.That(second).IsEqualTo(SecondText);
        await Assert.That(clipboard.IsOpen).IsFalse();
        await Assert.That(clipboard.Owners).IsEquivalentTo([SharedWindow, CallerWindow], CollectionOrdering.Matching);
    }

    /// <summary>Writes text for each run and closes the clipboard before success is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Write_OpensTheClipboardForEachRunAsync()
    {
        using var clipboard = new TextClipboard { Text = FirstText };
        var isOpenAtSuccess = true;
        var write = ClipboardObservation.Write(static token => token.SetAsUnicodeString(SecondText));
        var writeForCaller = ClipboardObservation.Write(static token => token.SetAsUnicodeString(FirstText), CallerWindow);
        await Assert.That(clipboard.Owners).IsEmpty();

        using var subscription = System.ObservableExtensions.Subscribe(write.Observe(), _ => isOpenAtSuccess = clipboard.IsOpen);
        var first = clipboard.Text;
        _ = writeForCaller.Capture();

        await Assert.That(first).IsEqualTo(SecondText);
        await Assert.That(clipboard.Text).IsEqualTo(FirstText);
        await Assert.That(isOpenAtSuccess).IsFalse();
        await Assert.That(clipboard.Owners).IsEquivalentTo([SharedWindow, CallerWindow], CollectionOrdering.Matching);
    }

    /// <summary>Reports a clipboard that another application keeps open and does not run the callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Operations_FailWhileTheClipboardIsInUseAsync()
    {
        using var clipboard = new TextClipboard { IsInUse = true };
        var calls = 0;

        await Assert.That(ClipboardObservation.Read(_ => ++calls).Capture).Throws<ClipboardAccessDeniedException>();
        await Assert.That(ClipboardObservation.Write(_ => calls++).Capture).Throws<ClipboardAccessDeniedException>();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Publishes the text after every update, and null when the clipboard holds no text.</summary>
    /// <param name="usesCallerWindow">Whether the caller supplies the window that opens the clipboard.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObserveText_PublishesTheTextOfEveryUpdateAsync(bool usesCallerWindow)
    {
        using var clipboard = new TextClipboard { Text = FirstText };
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        var texts = usesCallerWindow ? ClipboardObservation.ObserveText(CallerWindow) : ClipboardObservation.ObserveText();
        await Assert.That(clipboard.Owners).IsEmpty();

        using (texts.Subscribe(observer))
        {
            clipboard.Update(null);
            clipboard.Update(SecondText);
        }

        clipboard.Update(FirstText);

        await Assert.That(observer.Values.SequenceEqual([FirstText, null, SecondText])).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(clipboard.Owners[clipboard.Owners.Count - 1]).IsEqualTo(usesCallerWindow ? CallerWindow : SharedWindow);
    }

    /// <summary>Runs a custom reader for every update while the clipboard is open.</summary>
    /// <param name="usesCallerWindow">Whether the caller supplies the window that opens the clipboard.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Observe_ReadsEveryUpdateWithTheClipboardOpenAsync(bool usesCallerWindow)
    {
        using var clipboard = new TextClipboard { Text = FirstText };
        var observer = new CoreInteropCoverageTests.RecordingObserver<(string Text, bool IsOpen)>();
        var values = usesCallerWindow
            ? ClipboardObservation.Observe(token => (token.GetAsUnicodeString(), clipboard.IsOpen), CallerWindow)
            : ClipboardObservation.Observe(token => (token.GetAsUnicodeString(), clipboard.IsOpen));

        using var subscription = values.Subscribe(observer);
        clipboard.Update(SecondText);

        await Assert.That(observer.Values.SequenceEqual([(FirstText, true), (SecondText, true)])).IsTrue();
        await Assert.That(clipboard.IsOpen).IsFalse();
        await Assert.That(clipboard.Owners[clipboard.Owners.Count - 1]).IsEqualTo(usesCallerWindow ? CallerWindow : SharedWindow);
    }

    /// <summary>Rejects missing callbacks before the clipboard is opened.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Operations_RejectMissingCallbacksAsync()
    {
        using var clipboard = new TextClipboard();
        Action[] calls =
        [
            static () => ClipboardObservation.Read<string>(null),
            static () => ClipboardObservation.Write(null),
            static () => ClipboardObservation.Observe<string>(null),
            static () => ClipboardObservation.Observe<int, string>(null, static _ => null, static () => new FakeToken()),
            static () => ClipboardObservation.Observe<int, string>(new UncheckedObservable<int>(), null, static () => new FakeToken()),
            static () => ClipboardObservation.Observe<int, string>(new UncheckedObservable<int>(), static _ => null, null),
            static () => ClipboardObservation.Observe<int, string>(new UncheckedObservable<int>(), static _ => null, static () => new FakeToken()).Subscribe(null),
        ];

        foreach (var call in calls)
        {
            await Assert.That(call).Throws<ArgumentNullException>();
        }

        await Assert.That(clipboard.Owners).IsEmpty();
    }

    /// <summary>Gives a failure to observe updates to the subscriber and ignores updates that still arrive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_AttachmentFailureStopsClipboardAccessAsync()
    {
        var expected = new InvalidOperationException("Updates unavailable.");
        var updates = new UncheckedObservable<int>(expected);
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        var accesses = 0;
        var values = ClipboardObservation.Observe(updates, static _ => CapturedValue, () =>
        {
            accesses++;
            return new FakeToken();
        });

        var actual = await Assert.That(() => values.Subscribe(observer)).Throws<InvalidOperationException>();
        updates.Observer.OnNext(1);
        updates.Observer.OnError(expected);
        updates.Observer.OnCompleted();

        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(accesses).IsEqualTo(0);
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Completed).IsFalse();
    }

    /// <summary>Ends with the updates and releases their source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_CompletesWithTheUpdatesAsync()
    {
        var updates = new UncheckedObservable<int>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = ClipboardObservation.Observe(updates, static _ => CapturedValue, static () => new FakeToken()).Subscribe(observer);

        updates.Observer.OnNext(1);
        updates.Observer.OnCompleted();
        updates.Observer.OnNext(1);

        await Assert.That(observer.Values).IsEquivalentTo([CapturedValue]);
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(updates.Detachments).IsEqualTo(1);
    }

    /// <summary>Retains unavailable clipboard values as null notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_UnavailableValuePublishesNullAsync()
    {
        using var updates = new Signal<int>();
        var token = new FakeToken();
        var notifications = 0;
        var observed = "previous";
        using var subscription = System.ObservableExtensions.Subscribe(
            ClipboardObservation.Observe<int, string>(updates, static _ => null, () => token),
            value =>
            {
                notifications++;
                observed = value;
            });
        updates.OnNext(1);
        await Assert.That(notifications).IsEqualTo(1);
        await Assert.That(observed).IsNull();
        await Assert.That(token.IsDisposed).IsTrue();
    }

    /// <summary>Captures on the update thread and releases access before notifying consumers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_CapturesOnCallbackThreadAndReleasesBeforeNotificationAsync()
    {
        using var updates = new Signal<int>();
        var token = new FakeToken();
        var captures = 0;
        var thread = Environment.CurrentManagedThreadId;
        var captureThread = 0;
        var disposedAtNotification = false;
        var observed = 0;
        var values = ClipboardObservation.Observe(
            updates,
            access =>
            {
                captures++;
                captureThread = Environment.CurrentManagedThreadId;
                return CapturedValue;
            },
            () => token);
        using var subscription = System.ObservableExtensions.Subscribe(values, value =>
        {
            observed = value;
            disposedAtNotification = token.IsDisposed;
        });
        await Assert.That(captures).IsEqualTo(0);
        thread = Environment.CurrentManagedThreadId;
        updates.OnNext(1);
        await Assert.That(captureThread).IsEqualTo(thread);
        await Assert.That(observed).IsEqualTo(CapturedValue);
        await Assert.That(disposedAtNotification).IsTrue();
    }

    /// <summary>Forwards read failures and detaches the update source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_CaptureFailureReleasesTokenAndDetachesAsync()
    {
        var state = new SourceState();
        var source = Signal.CreateWithState<int, SourceState>(state, static (sourceState, observer) =>
        {
            sourceState.Observer = observer;
            return Scope.Create(sourceState, static value => value.Detached++);
        });
        var token = new FakeToken();
        var failure = new InvalidOperationException("Read failed.");
        Exception received = null;
        using var subscription = System.ObservableExtensions.Subscribe(
            ClipboardObservation.Observe<int, int>(source, _ => throw failure, () => token),
            static _ => { },
            error => received = error);
        state.Observer.OnNext(1);
        await Assert.That(received).IsSameReferenceAs(failure);
        await Assert.That(token.IsDisposed).IsTrue();
        await Assert.That(state.Detached).IsEqualTo(1);
    }

    /// <summary>Releases a source returned after capture fails during synchronous subscription.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_SynchronousCaptureFailureDetachesLateAssignedSourceAsync()
    {
        var state = new SourceState();
        var source = Signal.CreateWithState<int, SourceState>(state, static (sourceState, observer) =>
        {
            observer.OnNext(1);
            return Scope.Create(sourceState, static value => value.Detached++);
        });
        var token = new FakeToken();
        var failure = new InvalidOperationException("Initial read failed.");
        Exception received = null;
        using var subscription = System.ObservableExtensions.Subscribe(
            ClipboardObservation.Observe<int, int>(source, _ => throw failure, () => token),
            static _ => { },
            error => received = error);
        await Assert.That(received).IsSameReferenceAs(failure);
        await Assert.That(token.IsDisposed).IsTrue();
        await Assert.That(state.Detached).IsEqualTo(1);
    }

    /// <summary>Prevents reads after observation disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_DisposalStopsClipboardAccessAsync()
    {
        using var updates = new Signal<int>();
        var accesses = 0;
        var subscription = System.ObservableExtensions.Subscribe(
            ClipboardObservation.Observe(updates, static _ => 1, () =>
            {
                accesses++;
                return new FakeToken();
            }),
            static _ => { });
        subscription.Dispose();
        updates.OnNext(1);
        await Assert.That(accesses).IsEqualTo(0);
    }

    /// <summary>Tracks a synthetic update subscription and its disposal.</summary>
    private sealed class SourceState
    {
        /// <summary>Gets or sets the source's subscribed observer.</summary>
        public IObserver<int> Observer { get; set; }

        /// <summary>Gets or sets the number of source detachments.</summary>
        public int Detached { get; set; }
    }

    /// <summary>Replaces the clipboard with text in memory and reports its updates.</summary>
    private sealed class TextClipboard : IDisposable
    {
        /// <summary>The CF_UNICODETEXT format identifier.</summary>
        private const uint UnicodeText = (uint)StandardClipboardFormats.UnicodeText;

        /// <summary>The clipboard memory.</summary>
        private readonly HeapClipboard _memory = new();

        /// <summary>The messages of the shared message window.</summary>
        private readonly ManualObservable<WindowMessage> _messages = new();

        /// <summary>The handle of the shared message window.</summary>
        private readonly ManualObservable<nint> _handles = new(SharedWindow, emitInitial: true);

        /// <summary>The installed overrides.</summary>
        private readonly IDisposable[] _scopes;

        /// <summary>A value indicating whether the clipboard holds text.</summary>
        private bool _hasText;

        /// <summary>The clipboard sequence number.</summary>
        private uint _sequence;

        /// <summary>Initializes a new instance of the <see cref="TextClipboard" /> class.</summary>
        internal TextClipboard()
        {
            ClipboardNative.ResetObservablesForTesting();
            _scopes =
            [
                SharedMessageWindow.OverrideStreamsForTesting(_messages, _handles, SharedWindow),
                ClipboardNative.OverrideOperationsForTesting(static () => SharedWindow, () => _sequence, formatId => _hasText && formatId == UnicodeText),
                ClipboardSemaphore.OverrideOperationsForTesting(Open, Close, static (_, _) => SharedWindow),
                NativeMethods.OverrideClipboardListenerOperationsForTesting(static _ => true, static _ => true),
            ];
        }

        /// <summary>Gets a value indicating whether another application keeps the clipboard open.</summary>
        internal bool IsInUse { get; init; }

        /// <summary>Gets a value indicating whether the library has the clipboard open.</summary>
        internal bool IsOpen { get; private set; }

        /// <summary>Gets the windows for which the clipboard was opened.</summary>
        internal List<IntPtr> Owners { get; } = [];

        /// <summary>Gets or sets the text, or null when the clipboard holds no text.</summary>
        internal string Text
        {
            get
            {
                using var token = new ClipboardAccessToken();
                return _hasText ? token.GetAsUnicodeString() : null;
            }

            set
            {
                _hasText = value is not null;
                _memory.Put(UnicodeText, Encoding.Unicode.GetBytes($"{value}\0"));
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _messages.Dispose();
            _handles.Dispose();
            for (var index = _scopes.Length - 1; index >= 0; index--)
            {
                _scopes[index].Dispose();
            }

            _memory.Dispose();
            ClipboardNative.ResetObservablesForTesting();
        }

        /// <summary>Changes the text as another application would.</summary>
        /// <param name="text">The new text, or null.</param>
        internal void Update(string text)
        {
            Text = text;
            _sequence++;
            _messages.OnNext(new(SharedWindow, WindowsMessages.WM_CLIPBOARDUPDATE, IntPtr.Zero, IntPtr.Zero));
        }

        /// <summary>Opens the clipboard.</summary>
        /// <param name="owner">The window that opens it.</param>
        /// <returns><see langword="true" /> unless another application keeps it open.</returns>
        private bool Open(IntPtr owner)
        {
            if (IsInUse)
            {
                return false;
            }

            Owners.Add(owner);
            IsOpen = true;
            return true;
        }

        /// <summary>Closes the clipboard.</summary>
        /// <returns><see langword="true" />.</returns>
        private bool Close()
        {
            IsOpen = false;
            return true;
        }
    }

    /// <summary>Models scoped clipboard ownership using managed state.</summary>
    private sealed class FakeToken : IClipboardAccessToken
    {
        /// <summary>Gets whether capture released clipboard ownership.</summary>
        public bool IsDisposed { get; private set; }

        /// <summary>Gets whether this token permits access.</summary>
        public bool CanAccess => !IsDisposed;

        /// <summary>Gets whether acquiring the token timed out.</summary>
        public bool IsLockTimeout => false;

        /// <summary>Gets whether opening the clipboard timed out.</summary>
        public bool IsOpenTimeout => false;

        /// <summary>Rejects access after token disposal.</summary>
        /// <exception cref="InvalidOperationException">The token has already been disposed.</exception>
        public void ThrowWhenNoAccess()
        {
            if (IsDisposed)
            {
                throw new InvalidOperationException("Token disposed.");
            }
        }

        /// <summary>Releases managed ownership.</summary>
        public void Dispose() => IsDisposed = true;
    }
}
