// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that the shared clipboard streams survive failures of the clipboard.</summary>
public sealed class ClipboardStreamRecoveryTests
{
    /// <summary>The event id for an update that is skipped because the clipboard is in use.</summary>
    private const int UpdateSkippedEventId = 2400;

    /// <summary>The window that receives the clipboard messages.</summary>
    private static readonly IntPtr WindowHandle = new(FortyTwo);

    /// <summary>Verifies that an update is skipped and logged while the clipboard is in use, and that later updates arrive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdatesContinueAfterTheClipboardWasInUseAsync()
    {
        List<LoggedEntry> entries = [];
        var isInUse = true;
        using var source = new ClipboardSource(static _ => true, () => !isInUse);
        using var loggerFactory = new RecordingLoggerFactory(entries.Add);
        WindowsLogging.LoggerFactory = loggerFactory;
        try
        {
            var observer = new CoreInteropCoverageTests.RecordingObserver<ClipboardUpdateInformation>();
            using var subscription = ClipboardNative.ClipboardUpdateEvents.Subscribe(observer);
            source.Publish(WindowsMessages.WM_CLIPBOARDUPDATE);
            await Assert.That(observer.Values.Count).IsEqualTo(0);

            isInUse = false;
            source.Publish(WindowsMessages.WM_CLIPBOARDUPDATE);

            await Assert.That(observer.Error).IsNull();
            await Assert.That(observer.Values.Count).IsEqualTo(1);
            var skipped = entries.Find(static entry => entry.Exception is ClipboardAccessDeniedException);
            await Assert.That(skipped.Level).IsEqualTo(LogLevel.Warning);
            await Assert.That(skipped.EventId).IsEqualTo(UpdateSkippedEventId);
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }
    }

    /// <summary>Verifies that an unexpected failure while the clipboard is read is reported to the observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnexpectedFailureReachesTheObserverAsync()
    {
        var isBroken = false;
        using var source = new ClipboardSource(static _ => true, () => isBroken ? throw new InvalidOperationException() : true);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ClipboardUpdateInformation>();
        using var subscription = ClipboardNative.ClipboardUpdateEvents.Subscribe(observer);

        isBroken = true;
        source.Publish(WindowsMessages.WM_CLIPBOARDUPDATE);

        await Assert.That(observer.Values.Count).IsEqualTo(1);
        await Assert.That(observer.Error).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Verifies that a new subscription listens again after the listener could not be registered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewSubscriptionListensAgainAfterAFailureAsync()
    {
        var registrations = 0;
        using var source = new ClipboardSource(
            _ =>
            {
                registrations++;
                return registrations > 1;
            },
            static () => true);
        var updates = ClipboardNative.ClipboardUpdateEvents;
        var first = new CoreInteropCoverageTests.RecordingObserver<ClipboardUpdateInformation>();
        var second = new CoreInteropCoverageTests.RecordingObserver<ClipboardUpdateInformation>();
        using var firstSubscription = updates.Subscribe(first);
        using var secondSubscription = updates.Subscribe(second);
        source.Publish(WindowsMessages.WM_CLIPBOARDUPDATE);

        await Assert.That(first.Error).IsTypeOf<Win32Exception>();
        await Assert.That(second.Error).IsNull();
        await Assert.That(second.Values.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies that a new subscription receives render requests after the message window was closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewSubscriptionReceivesRenderRequestsAfterCompletionAsync()
    {
        var first = new CoreInteropCoverageTests.RecordingObserver<ClipboardRenderFormatRequest>();
        var second = new CoreInteropCoverageTests.RecordingObserver<ClipboardRenderFormatRequest>();
        var requests = ClipboardNative.ClipboardRenderFormatRequests;
        using (new ClipboardSource(static _ => true, static () => true))
        {
            _ = requests.Subscribe(first);
        }

        await Assert.That(first.Completed).IsTrue();

        using var source = new ClipboardSource(static _ => true, static () => true, resetStreams: false);
        using var subscription = requests.Subscribe(second);
        source.Publish(WindowsMessages.WM_DESTROYCLIPBOARD);

        await Assert.That(second.Completed).IsFalse();
        await Assert.That(second.Values.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that observers that throw end alone, for the updates and for the render requests.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingObserversEndAloneAsync()
    {
        using var source = new ClipboardSource(static _ => true, static () => true);

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            ClipboardNative.ClipboardUpdateEvents,
            () => source.Publish(WindowsMessages.WM_CLIPBOARDUPDATE));
        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            ClipboardNative.ClipboardRenderFormatRequests,
            () => source.Publish(WindowsMessages.WM_DESTROYCLIPBOARD));
    }

    /// <summary>Verifies that a message with an invalid format, which every process can send, is a request and not a failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidFormatIsDeliveredAsync()
    {
        using var source = new ClipboardSource(static _ => true, static () => true);

        var request = ClipboardNative.CreateRenderFormatRequestForTesting(new(WindowHandle, WindowsMessages.WM_RENDERFORMAT, -1, IntPtr.Zero));

        await Assert.That(request.RequestedFormatId).IsEqualTo(uint.MaxValue);
    }

    /// <summary>Verifies that all observers share one listener.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserversShareOneListenerAsync()
    {
        var registrations = 0;
        using var source = new ClipboardSource(
            _ =>
            {
                registrations++;
                return true;
            },
            static () => true);
        var first = new CoreInteropCoverageTests.RecordingObserver<ClipboardUpdateInformation>();
        var second = new CoreInteropCoverageTests.RecordingObserver<ClipboardUpdateInformation>();
        using var firstSubscription = ClipboardNative.ClipboardUpdateEvents.Subscribe(first);
        using var secondSubscription = ClipboardNative.ClipboardUpdateEvents.Subscribe(second);
        source.Publish(WindowsMessages.WM_CLIPBOARDUPDATE);

        await Assert.That(registrations).IsEqualTo(1);
        await Assert.That(second.Values.Count).IsEqualTo(1);
    }

    /// <summary>Verifies which clipboard messages ask for all formats.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="formatId">The format that the message names.</param>
    /// <param name="rendersAll">The expected answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.WM_RENDERALLFORMATS, 0, true)]
    [Arguments(WindowsMessages.WM_RENDERFORMAT, 13, false)]
    [Arguments(WindowsMessages.WM_DESTROYCLIPBOARD, 0, false)]
    public async Task OnlyOneMessageAsksForAllFormatsAsync(WindowsMessages message, int formatId, bool rendersAll)
    {
        using var source = new ClipboardSource(static _ => true, static () => true);

        var request = ClipboardNative.CreateRenderFormatRequestForTesting(new(WindowHandle, message, formatId, IntPtr.Zero));
        request.AccessToken?.Dispose();

        await Assert.That(request.RenderAllFormats).IsEqualTo(rendersAll);
        await Assert.That(request.IsDestroyClipboard).IsEqualTo(message == WindowsMessages.WM_DESTROYCLIPBOARD);
    }

    /// <summary>Replaces the message window and the clipboard, and publishes clipboard messages.</summary>
    private sealed class ClipboardSource : IDisposable
    {
        /// <summary>The messages of the replaced window.</summary>
        private readonly ManualObservable<WindowMessage> _messages = new();

        /// <summary>The handle of the replaced window.</summary>
        private readonly ManualObservable<nint> _handles = new(WindowHandle, emitInitial: true);

        /// <summary>The installed overrides.</summary>
        private readonly IDisposable[] _scopes;

        /// <summary>The clipboard sequence number.</summary>
        private uint _sequence;

        /// <summary>Initializes a new instance of the <see cref="ClipboardSource" /> class.</summary>
        /// <param name="addListener">Registers the clipboard listener.</param>
        /// <param name="openClipboard">Opens the clipboard.</param>
        /// <param name="resetStreams">A value indicating whether the shared streams start again.</param>
        internal ClipboardSource(Func<IntPtr, bool> addListener, Func<bool> openClipboard, bool resetStreams = true)
        {
            if (resetStreams)
            {
                ClipboardNative.ResetObservablesForTesting();
            }

            _scopes =
            [
                SharedMessageWindow.OverrideStreamsForTesting(_messages, _handles, WindowHandle),
                ClipboardNative.OverrideOperationsForTesting(static () => WindowHandle, () => _sequence, static _ => true),
                ClipboardSemaphore.OverrideOperationsForTesting(OpenAtOnce(openClipboard), static () => true, static (_, _) => WindowHandle),
                ClipboardFormatExtensions.OverrideOperationsForTesting(static _ => 0U, static _ => 0U, static _ => null, static () => 0),
                NativeMethods.OverrideClipboardListenerOperationsForTesting(addListener, static _ => true),
            ];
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
        }

        /// <summary>Publishes a clipboard message after a change.</summary>
        /// <param name="message">The window message.</param>
        internal void Publish(WindowsMessages message)
        {
            _sequence++;
            _messages.OnNext(new(WindowHandle, message, IntPtr.Zero, IntPtr.Zero));
        }

        /// <summary>Adapts the operation that opens the clipboard.</summary>
        /// <param name="openClipboard">Opens the clipboard.</param>
        /// <returns>The adapted operation.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Func<IntPtr, bool> OpenAtOnce(Func<bool> openClipboard) => _ => openClipboard();
    }
}
