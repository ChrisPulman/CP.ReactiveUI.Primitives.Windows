// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using System.Collections.Concurrent;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the registration, the delivery and the release of global hot keys.</summary>
[NotInParallel]
public sealed class HotKeysTests
{
    /// <summary>The window of the tests.</summary>
    private const int Window = 0x1234;

#if !NETFRAMEWORK
    /// <summary>The error code of a hot key that another application owns.</summary>
    private const int HotKeyAlreadyRegistered = 1409;
#endif

    /// <summary>The native modifiers of Ctrl+Alt without repeated presses.</summary>
    private const uint ControlAltNoRepeat = 0x4003U;

    /// <summary>The native modifiers of Ctrl+Alt with repeated presses.</summary>
    private const uint ControlAlt = 0x0003U;

    /// <summary>The longest time to wait for the thread pool or the shared window, in seconds.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The recorded call for a release.</summary>
    private const string Release = "unregister";

    /// <summary>Gets the hot key of the tests.</summary>
    private static HotKey ControlAltF5 => new(HotKeyModifiers.Control | HotKeyModifiers.Alt, VirtualKeyCode.F5);

    /// <summary>Checks that the hot key is registered when the window exists, once, with the native modifiers.</summary>
    /// <param name="allowRepeat">Whether repeated presses are allowed.</param>
    /// <param name="modifiers">The expected modifiers.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, ControlAltNoRepeat)]
    [Arguments(true, ControlAlt)]
    public async Task Subscribe_RegistersOnceWhenTheWindowExistsAsync(bool allowRepeat, uint modifiers)
    {
        using var host = new Host(allowRepeat);
        using var subscription = host.Stream.Subscribe(host.Observer);
        await Assert.That(host.HasPosts).IsFalse();

        host.Handles.OnNext(Window);
        await Assert.That(host.Calls).IsEmpty();
        host.Pump();
        host.Send(Host.SynchronizeMessage);

        await Assert.That(host.Calls).IsEquivalentTo([$"register {modifiers:X} {(int)VirtualKeyCode.F5:X}"], CollectionOrdering.Matching);
        await Assert.That(host.Observer.Error).IsNull();
    }

    /// <summary>Checks that only the message of the own hot key is a value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HotKeyMessage_WithTheOwnIdentifier_IsOneValueAsync()
    {
        using var host = new Host();
        using var subscription = host.SubscribeRegistered();

        host.Send((uint)WindowsMessages.WM_HOTKEY);
        host.Send((uint)WindowsMessages.WM_NULL);
        host.Messages.OnNext(new(Window, WindowsMessages.WM_HOTKEY, host.Identifier + One, 0));

        await Assert.That(host.Observer.Values).IsEquivalentTo([ControlAltF5], CollectionOrdering.Matching);
    }

    /// <summary>Checks that every request has its own identifier in the range of applications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Identifier_OfEveryRequest_IsDifferentAsync()
    {
        const int Modifiers = 16;
        const int LargestIdentifier = 0xBFFF;
        SortedSet<int> identifiers = [];
        var count = Zero;
        for (var modifiers = Zero; modifiers < Modifiers; modifiers++)
        {
            for (var key = One; key < byte.MaxValue; key++)
            {
                HotKey hotKey = new((HotKeyModifiers)modifiers, (VirtualKeyCode)key);
                _ = identifiers.Add(new HotKeyRequest(hotKey, AllowRepeat: false).Identifier);
                _ = identifiers.Add(new HotKeyRequest(hotKey, AllowRepeat: true).Identifier);
                count += Two;
            }
        }

        await Assert.That(identifiers.Count).IsEqualTo(count);
        await Assert.That(identifiers.Min).IsGreaterThan(Zero);
        await Assert.That(identifiers.Max).IsLessThanOrEqualTo(LargestIdentifier);
    }

    /// <summary>Checks that the thread of the window releases the hot key after the last observer left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ReleasesTheHotKeyOnTheThreadOfTheWindowAsync()
    {
        using var host = new Host();
        var subscription = host.SubscribeRegistered();
        host.Calls.Clear();

        subscription.Dispose();
        subscription.Dispose();
        host.Send((uint)WindowsMessages.WM_HOTKEY);

        await Assert.That(host.Calls).IsEmpty();
        await Assert.That(host.Handles.HasObservers).IsFalse();
        await Assert.That(host.Messages.HasObservers).IsTrue();

        host.Pump();
        await Assert.That(host.Calls).IsEquivalentTo([Release], CollectionOrdering.Matching);
        await Assert.That(host.Messages.HasObservers).IsFalse();
        await Assert.That(host.Observer.Values).IsEmpty();
        await Assert.That(host.Observer.Completed).IsFalse();
    }

    /// <summary>Checks that nothing is registered when the observer leaves first.</summary>
    /// <param name="hasWindow">Whether the window exists.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Dispose_BeforeTheRegistration_RegistersNothingAsync(bool hasWindow)
    {
        using var host = new Host();
        var subscription = host.Stream.Subscribe(host.Observer);
        if (hasWindow)
        {
            host.Handles.OnNext(Window);
        }

        subscription.Dispose();
        host.Pump();

        await Assert.That(host.Calls).IsEmpty();
        await Assert.That(host.Messages.HasObservers).IsFalse();
        await Assert.That(host.Handles.HasObservers).IsFalse();
    }

    /// <summary>Checks that a later subscription gets the hot key when the thread of the window did not release it yet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscribe_BeforeTheRelease_RegistersAgainAfterItAsync()
    {
        using var host = new Host();
        host.SubscribeRegistered().Dispose();
        host.Calls.Clear();

        using var subscription = host.SubscribeRegistered();
        host.Send((uint)WindowsMessages.WM_HOTKEY);

        await Assert.That(host.Calls).IsEquivalentTo([Release, $"register {ControlAltNoRepeat:X} {(int)VirtualKeyCode.F5:X}"], CollectionOrdering.Matching);
        await Assert.That(host.Observer.Values).IsEquivalentTo([ControlAltF5], CollectionOrdering.Matching);
        await Assert.That(host.Observer.Error).IsNull();
    }

    /// <summary>Checks that a new subscription releases the previous one of the same hot key before it asks for the hot key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscribe_WhileThePreviousOneIsReleased_WaitsForItsRequestAsync()
    {
        using var host = new Host();
        var source = host.CreateSource();
        var first = new CoreInteropCoverageTests.RecordingObserver<HotKey>();
        using var previous = source.Subscribe(first);
        host.Handles.OnNext(Window);
        host.Pump();

        using var current = source.Subscribe(host.Observer);
        host.Handles.OnNext(Window);
        host.Pump();
        host.Send((uint)WindowsMessages.WM_HOTKEY);

        await Assert.That(host.Calls.ConvertAll(static call => call.Split(' ')[0])).IsEquivalentTo(["register", Release, "register"], CollectionOrdering.Matching);
        await Assert.That(first.Values).IsEmpty();
        await Assert.That(host.Observer.Values).IsEquivalentTo([ControlAltF5], CollectionOrdering.Matching);
    }

    /// <summary>Checks that keys that the user pressed before the release are no value for a subscription that ended.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HotKeyMessage_BetweenTheEndAndTheRelease_IsNoValueAsync()
    {
        using var host = new Host();
        var subscription = host.CreateSource().Subscribe(host.Observer);
        host.Handles.OnNext(Window);
        host.Pump();

        subscription.Dispose();
        host.Send((uint)WindowsMessages.WM_HOTKEY);

        await Assert.That(host.Messages.HasObservers).IsTrue();
        await Assert.That(host.Observer.Values).IsEmpty();
    }

    /// <summary>Checks that a window without a message queue ends the stream on a thread pool thread, because the window publishes its handle under a lock.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Post_FailsForANewWindow_EndsWithAnErrorAsync()
    {
        using var host = new Host { CanPost = false };
        var ended = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var publishing = new ManualResetEventSlim();
        using var subscription = host.Stream.Subscribe(static _ => { }, error =>
        {
            var isPublished = publishing.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
            _ = ended.TrySetResult(isPublished && Thread.CurrentThread.IsThreadPoolThread ? error : new InvalidOperationException());
        });

        host.Handles.OnNext(Window);
        publishing.Set();
        var failure = await TaskTimeout.WithinAsync(ended.Task, TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(failure).IsTypeOf<NativeWin32Exception>();
        await Assert.That(host.Messages.HasObservers).IsFalse();
        await Assert.That(host.Handles.HasObservers).IsFalse();
    }

    /// <summary>Checks that nothing stays subscribed when the release cannot be posted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Post_FailsForTheRelease_ReleasesTheMessagesAsync()
    {
        using var host = new Host();
        var subscription = host.SubscribeRegistered();
        host.CanPost = false;

        subscription.Dispose();

        await Assert.That(host.Messages.HasObservers).IsFalse();
        await Assert.That(host.Handles.HasObservers).IsFalse();
        await Assert.That(host.Observer.Error).IsNull();
    }

    /// <summary>Checks that a hot key of another application ends the stream, and that the next subscription tries again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_Fails_EndsWithAnErrorAndCanBeRepeatedAsync()
    {
        using var host = new Host { CanRegister = false };
        var pumpThread = Environment.CurrentManagedThreadId;
        var errorThread = 0;
        using var subscription = host.Stream.Subscribe(static _ => { }, _ => errorThread = Environment.CurrentManagedThreadId);
        using var recorded = host.SubscribeRegistered();

        await Assert.That(errorThread).IsEqualTo(pumpThread);

        var failure = await Assert.That(host.Observer.Error).IsTypeOf<NativeWin32Exception>();
#if !NETFRAMEWORK
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(HotKeyAlreadyRegistered);
#else
        await Assert.That(failure).IsNotNull();
#endif
        await Assert.That(host.Messages.HasObservers).IsFalse();
        await Assert.That(host.Handles.HasObservers).IsFalse();

        host.CanRegister = true;
        var second = new CoreInteropCoverageTests.RecordingObserver<HotKey>();
        using var repeated = host.Stream.Subscribe(second);
        host.Handles.OnNext(Window);
        host.Pump();
        host.Send((uint)WindowsMessages.WM_HOTKEY);
        await Assert.That(second.Values).IsEquivalentTo([ControlAltF5], CollectionOrdering.Matching);
    }

    /// <summary>Checks that the end of the window ends the stream once, and is ignored after the observer left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_Ends_EndsTheRegistrationOnceAsync()
    {
        InvalidOperationException failure = new();
        var (failed, failedObserver) = CreateRegistration();
        failed.OnError(failure);
        failed.OnError(new NotSupportedException());
        failed.OnCompleted();
        var (completed, completedObserver) = CreateRegistration();
        completed.OnCompleted();
        completed.OnCompleted();
        completed.OnError(failure);
        var (left, leftObserver) = CreateRegistration();
        left.Dispose();
        left.OnError(failure);
        left.OnCompleted();

        await Assert.That(failedObserver.Error).IsSameReferenceAs(failure);
        await Assert.That(failedObserver.Completed).IsFalse();
        await Assert.That(completedObserver.Completed).IsTrue();
        await Assert.That(completedObserver.Error).IsNull();
        await Assert.That(leftObserver.Completed).IsFalse();
        await Assert.That(leftObserver.Error).IsNull();

        static (HotKeyRegistration Registration, CoreInteropCoverageTests.RecordingObserver<HotKey> Observer) CreateRegistration()
        {
            var observer = new CoreInteropCoverageTests.RecordingObserver<HotKey>();
            HotKeyOperations operations = new(static (_, _, _, _) => true, static (_, _) => true, static (_, _, _) => true, Host.SynchronizeMessage);
            return (new(new(ControlAltF5, AllowRepeat: false), observer, operations), observer);
        }
    }

    /// <summary>Checks that the completion of the messages completes the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_Complete_CompletesTheStreamAsync()
    {
        using var host = new Host();
        using var subscription = host.SubscribeRegistered();

        host.Messages.Complete();

        await Assert.That(host.Observer.Completed).IsTrue();
        await Assert.That(host.Handles.HasObservers).IsFalse();
    }

    /// <summary>Checks that a failed subscription to the window reaches the caller and leaves nothing behind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscribe_TheWindowFails_ThrowsAndReleasesAsync()
    {
        using var host = new Host();
        InvalidOperationException failure = new();
        HotKeySource source = new(host.Request, host.Messages, new UncheckedObservable<long>(failure), host.GetOperations);

        var thrown = await Assert.That(() => source.Subscribe(host.Observer)).Throws<InvalidOperationException>();

        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(host.Messages.HasObservers).IsFalse();
    }

    /// <summary>Checks that observers that throw end alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observers_ThatThrow_EndAloneAsync()
    {
        using var host = new Host();
        using var subscription = host.SubscribeRegistered();

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(host.Stream, () => host.Send((uint)WindowsMessages.WM_HOTKEY));
    }

    /// <summary>Checks that an invalid hot key throws, and that observers of the same hot key get the same stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ChecksTheKeyAndSharesTheStreamAsync()
    {
        await Assert.That(static () => HotKeys.Observe(default)).Throws<ArgumentException>();
        await Assert.That(HotKeys.Observe(ControlAltF5)).IsSameReferenceAs(HotKeys.Observe(ControlAltF5, allowRepeat: false));
        await Assert.That(HotKeys.Observe(ControlAltF5)).IsNotSameReferenceAs(HotKeys.Observe(ControlAltF5, allowRepeat: true));
    }

    /// <summary>
    /// Checks two registrations of the same keys with the real shared window. The second one succeeds only when the first one was released.
    /// Another program can own the keys, and a session without a desktop has no hot keys. Then both report the same reason.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_WithTheSharedWindow_ReceivesTheMessageOrReportsTheReasonAsync()
    {
        using var window = SharedMessageWindow.ObserveWindowMessages().Subscribe(static _ => { });
        var hasWindow = SpinWait.SpinUntil(static () => SharedMessageWindow.Handle != 0, TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(hasWindow).IsTrue();

        var first = await RegisterWithTheSharedWindowAsync();
        var second = await RegisterWithTheSharedWindowAsync();

        await Assert.That(first == 0 || HotKeyNativeTests.IsKnownReason(first)).IsTrue();
        await Assert.That(second).IsEqualTo(first);
    }

    /// <summary>Registers rare keys with the real shared window, plays one press, and releases the keys.</summary>
    /// <returns>The error code of Windows, or zero when the press arrived.</returns>
    private static async Task<int> RegisterWithTheSharedWindowAsync()
    {
        HotKey hotKey = new(HotKeyModifiers.Control | HotKeyModifiers.Alt | HotKeyModifiers.Shift, VirtualKeyCode.F23);
        var identifier = new HotKeyRequest(hotKey, AllowRepeat: false).Identifier;
        var ended = new TaskCompletionSource<HotKey>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = HotKeys.Observe(hotKey).Subscribe(value => ended.TrySetResult(value), error => ended.TrySetException(error));

        // These messages follow the request for the registration in the queue of the window, so a failure arrives first.
        var isPosted = HotKeyNative.Post(SharedMessageWindow.NativeHandle, (uint)WindowsMessages.WM_HOTKEY, identifier + One)
            && HotKeyNative.Post(SharedMessageWindow.NativeHandle, (uint)WindowsMessages.WM_HOTKEY, identifier);
        await Assert.That(isPosted).IsTrue();
        try
        {
            await Assert.That(await TaskTimeout.WithinAsync(ended.Task, TimeSpan.FromSeconds(TimeoutSeconds))).IsEqualTo(hotKey);
            return 0;
        }
        catch (NativeWin32Exception exception)
        {
            return exception.NativeErrorCode;
        }
    }

    /// <summary>Plays the thread of the window with a message queue.</summary>
    /// <param name="allowRepeat">Whether repeated presses are allowed.</param>
    private sealed class Host(bool allowRepeat = false) : IDisposable
    {
        /// <summary>The private message.</summary>
        internal const uint SynchronizeMessage = 0xC123U;

        /// <summary>The posted messages.</summary>
        private readonly ConcurrentQueue<uint> _posts = new();

        /// <summary>The shared stream.</summary>
        private RestartableShare<HotKey>? _stream;

        /// <summary>Gets the request.</summary>
        internal HotKeyRequest Request { get; } = new(ControlAltF5, allowRepeat);

        /// <summary>Gets the messages of the window.</summary>
        internal ManualObservable<WindowMessage> Messages { get; } = new();

        /// <summary>Gets the window handles.</summary>
        internal ManualObservable<long> Handles { get; } = new();

        /// <summary>Gets the observer.</summary>
        internal CoreInteropCoverageTests.RecordingObserver<HotKey> Observer { get; } = new();

        /// <summary>Gets the native registrations and releases.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets or sets a value indicating whether the window accepts posted messages.</summary>
        internal bool CanPost { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether Windows accepts the hot key.</summary>
        internal bool CanRegister { get; set; } = true;

        /// <summary>Gets a value indicating whether messages wait in the queue.</summary>
        internal bool HasPosts => !_posts.IsEmpty;

        /// <summary>Gets the identifier of the request.</summary>
        internal int Identifier => Request.Identifier;

        /// <summary>Gets the shared stream.</summary>
        internal IObservable<HotKey> Stream => _stream ??= new(CreateSource());

        /// <inheritdoc />
        public void Dispose()
        {
            Messages.Dispose();
            Handles.Dispose();
        }

        /// <summary>Creates a source with the operations of this host.</summary>
        /// <returns>The source.</returns>
        internal HotKeySource CreateSource() => new(Request, Messages, Handles, GetOperations);

        /// <summary>Gets the operations.</summary>
        /// <returns>The operations.</returns>
        internal HotKeyOperations GetOperations() => new(Register, Unregister, Post, SynchronizeMessage);

        /// <summary>Subscribes the observer and lets the thread of the window register the hot key.</summary>
        /// <returns>The subscription.</returns>
        internal IDisposable SubscribeRegistered()
        {
            var subscription = Stream.Subscribe(Observer);
            Handles.OnNext(Window);
            Pump();
            return subscription;
        }

        /// <summary>Delivers a message with the identifier of the request.</summary>
        /// <param name="message">The message.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Send(uint message) => Messages.OnNext(new(Window, (WindowsMessages)message, Identifier, 0));

        /// <summary>Delivers the posted messages.</summary>
        internal void Pump()
        {
            while (_posts.TryDequeue(out var message))
            {
                Send(message);
            }
        }

        /// <summary>Plays the registration.</summary>
        /// <param name="window">The window.</param>
        /// <param name="identifier">The identifier.</param>
        /// <param name="modifiers">The modifiers.</param>
        /// <param name="key">The key.</param>
        /// <returns>Whether Windows accepts the hot key.</returns>
        private bool Register(nint window, int identifier, uint modifiers, uint key)
        {
            var isExpected = window == Window && identifier == Identifier;
            Calls.Add(isExpected ? $"register {modifiers:X} {key:X}" : "register another window");
#if !NETFRAMEWORK
            Marshal.SetLastPInvokeError(HotKeyAlreadyRegistered);
#endif
            return CanRegister;
        }

        /// <summary>Plays the release.</summary>
        /// <param name="window">The window.</param>
        /// <param name="identifier">The identifier.</param>
        /// <returns>Always <see langword="true"/>.</returns>
        private bool Unregister(nint window, int identifier)
        {
            Calls.Add(window == Window && identifier == Identifier ? Release : "unregister another window");
            return true;
        }

        /// <summary>Puts a message in the queue.</summary>
        /// <param name="window">The window.</param>
        /// <param name="message">The message.</param>
        /// <param name="identifier">The identifier.</param>
        /// <returns>Whether the window accepts messages.</returns>
        private bool Post(nint window, uint message, int identifier)
        {
            if (CanPost && window == Window && identifier == Identifier)
            {
                _posts.Enqueue(message);
            }

            return CanPost;
        }
    }
}
