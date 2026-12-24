// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the answers to the session messages and the sharing of the end-session streams.</summary>
public sealed class EndSessionMessageTests
{
    /// <summary>The time the message window gets to start or to handle a message.</summary>
    private const int MessageTimeoutMilliseconds = 5000;

    /// <summary>Verifies that subscribers of the public stream get the message and that its handler runs once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEndSessionMessages_DeliversToObserversAndHandlersAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        List<EndSessionReasons> queries = [];
        var first = new CoreInteropCoverageTests.RecordingObserver<EndSessionMessage>();
        var second = new CoreInteropCoverageTests.RecordingObserver<EndSessionMessage>();
        var handled = new CoreInteropCoverageTests.RecordingObserver<EndSessionMessage>();
        var shared = ApplicationRestartManager.ObserveEndSessionMessages();
        using var handledSubscription = ApplicationRestartManager.ObserveEndSessionMessages(reason =>
        {
            queries.Add(reason);
            return true;
        }).Subscribe(handled);
        using var firstSubscription = shared.Subscribe(first);
        using var secondSubscription = shared.Subscribe(second);
        var query = CreateMessage(WindowsMessages.WM_QUERYENDSESSION, 0);

        messages.OnNext(query);

        await Assert.That(queries.Count).IsEqualTo(One);
        await Assert.That(queries[0].Value).IsEqualTo(EndSessionReasons.ENDSESSION_CLOSEAPP.Value);
        await Assert.That(query.Handled).IsTrue();
        await Assert.That(query.Result).IsEqualTo(1UL);
        await Assert.That(handled.Values).IsEmpty();
        await Assert.That(first.Values.Count).IsEqualTo(One);
        await Assert.That(first.Values[0].Msg).IsEqualTo(WindowsMessages.WM_QUERYENDSESSION);
        await Assert.That(second.Values.Count).IsEqualTo(One);
    }

    /// <summary>Verifies that only the stream without handlers is shared between calls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveEndSessionMessages_SharesOnlyTheStreamWithoutHandlersAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        Func<EndSessionReasons, bool> accept = static _ => true;
        var shared = ApplicationRestartManager.ObserveEndSessionMessages();
        var withQuery = ApplicationRestartManager.ObserveEndSessionMessages(accept);
        withQuery.Subscribe(static _ => { }).Dispose();

        await Assert.That(ApplicationRestartManager.ObserveEndSessionMessages(null, null)).IsSameReferenceAs(shared);
        await Assert.That(withQuery).IsNotSameReferenceAs(shared);
        await Assert.That(ApplicationRestartManager.ObserveEndSessionMessages(accept)).IsNotSameReferenceAs(withQuery);
        await Assert.That(ApplicationRestartManager.ObserveEndSessionMessages(null, accept)).IsNotSameReferenceAs(shared);
    }

    /// <summary>Verifies the answer to WM_QUERYENDSESSION, in which one refusal is final.</summary>
    /// <param name="first">The answer of the first handler.</param>
    /// <param name="second">The answer of the second handler.</param>
    /// <param name="expected">The expected message result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, true, 1UL)]
    [Arguments(true, false, 0UL)]
    [Arguments(false, true, 0UL)]
    [Arguments(false, false, 0UL)]
    public async Task QueryEndSession_ReturnsTheCombinedAnswerAsync(bool first, bool second, ulong expected)
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<EndSessionMessage>();
        var firstHandler = ApplicationRestartManager.CreateEndSessionObserverForTesting(observer, _ => first, null, connect: false);
        var secondHandler = ApplicationRestartManager.CreateEndSessionObserverForTesting(observer, _ => second, null, connect: false);
        var query = CreateMessage(WindowsMessages.WM_QUERYENDSESSION, 0);

        firstHandler.Observer.OnNext(query);
        await Assert.That(query.Result).IsEqualTo(first ? 1UL : 0UL);
        secondHandler.Observer.OnNext(query);

        await Assert.That(query.Handled).IsTrue();
        await Assert.That(query.Result).IsEqualTo(expected);
    }

    /// <summary>Verifies that WM_ENDSESSION is answered with zero, and is ignored when the session does not end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndSession_IsReportedOnlyWhenTheSessionEndsAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<EndSessionMessage>();
        var handlerCalls = 0;
        var plain = ApplicationRestartManager.CreateEndSessionObserverForTesting(observer, null, null, connect: false);
        Func<EndSessionReasons, bool> onEndSession = _ =>
        {
            handlerCalls++;
            return true;
        };
        var handled = ApplicationRestartManager.CreateEndSessionObserverForTesting(observer, null, onEndSession, connect: false);
        var cancelled = CreateMessage(WindowsMessages.WM_ENDSESSION, 0);
        var ending = CreateMessage(WindowsMessages.WM_ENDSESSION, 1);

        plain.Observer.OnNext(cancelled);
        handled.Observer.OnNext(cancelled);
        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(handlerCalls).IsEqualTo(0);
        await Assert.That(cancelled.Handled).IsFalse();

        plain.Observer.OnNext(ending);
        handled.Observer.OnNext(ending);
        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(handlerCalls).IsEqualTo(One);
        await Assert.That(ending.Handled).IsTrue();
        await Assert.That(ending.Result).IsEqualTo(0UL);
    }

    /// <summary>Verifies that a message starts with the default answer of Windows.</summary>
    /// <param name="message">The session message.</param>
    /// <param name="expected">The expected answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.WM_QUERYENDSESSION, 1)]
    [Arguments(WindowsMessages.WM_ENDSESSION, 0)]
    public async Task Message_StartsWithTheDefaultAnswerAsync(WindowsMessages message, int expected)
    {
        var endSessionMessage = new EndSessionMessage(message, EndSessionReasons.ENDSESSION_LOGOFF);

        await Assert.That(endSessionMessage.Handled).IsFalse();
        await Assert.That(endSessionMessage.Result).IsEqualTo(expected);

        endSessionMessage.Handled = true;

        await Assert.That(endSessionMessage.Result).IsEqualTo(expected);
    }

    /// <summary>Verifies that a refusal cannot be withdrawn, and that every other answer can be changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Message_KeepsOnlyARefusalAsync()
    {
        var query = new EndSessionMessage(WindowsMessages.WM_QUERYENDSESSION, EndSessionReasons.ENDSESSION_LOGOFF) { Handled = true, Result = Two };

        await Assert.That(query.Result).IsEqualTo(Two);

        query.Handled = false;
        await Assert.That(query.Handled).IsFalse();

        query.Result = 0;
        query.Handled = false;
        await Assert.That(query.Handled).IsFalse();

        query.Handled = true;
        query.Handled = false;
        query.Result = One;
        await Assert.That(query.Handled).IsTrue();
        await Assert.That(query.Result).IsEqualTo(0);

        var ending = new EndSessionMessage(WindowsMessages.WM_ENDSESSION, EndSessionReasons.ENDSESSION_LOGOFF) { Handled = true, Result = 0 };
        ending.Result = One;
        ending.Handled = false;
        await Assert.That(ending.Handled).IsFalse();
        await Assert.That(ending.Result).IsEqualTo(One);
    }

    /// <summary>Verifies that the window procedure of the message window returns the answer of an observer.</summary>
    /// <param name="isHandled">A value indicating whether the observer handles the message.</param>
    /// <param name="result">The answer of the observer.</param>
    /// <param name="expected">The expected result of the window procedure, with the sign of a native result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 0, (long)FakeMessageWindow.DefaultResult)]
    [Arguments(true, 0, 0L)]
    [Arguments(true, 1, 1L)]
    [Arguments(true, -1, -1L)]
    public async Task WindowProcedure_ReturnsTheAnswerOfAnObserverAsync(bool isHandled, int result, long expected)
    {
        using var window = new FakeMessageWindow();
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        using var subscription = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(message =>
        {
            message.Result = result;
            message.Handled = isHandled;
        });
        nuint answer = Two;
        window.Enqueue(() => answer = window.Send(WindowsMessages.WM_QUERYENDSESSION));
        window.RunMessageLoop();

        await Assert.That(answer).IsEqualTo(unchecked((nuint)expected));
        await Assert.That(window.DefaultMessages.Contains(WindowsMessages.WM_QUERYENDSESSION)).IsEqualTo(!isHandled);
    }

    /// <summary>Verifies that the sender of a message to the real message window gets the answer of an observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MessageWindow_SendsTheAnswerToWindowsAsync()
    {
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        var refuses = false;
        using var subscription = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(message =>
        {
            if (refuses)
            {
                message.Handled = true;
                message.Result = 0;
            }
        });
        var hasWindow = SpinWait.SpinUntil(static () => SharedMessageWindow.Handle != 0, MessageTimeoutMilliseconds);

        var defaultAnswer = SendQueryEndSession();
        refuses = true;
        var refusal = SendQueryEndSession();

        await Assert.That(hasWindow).IsTrue();
        await Assert.That(defaultAnswer).IsEqualTo(new(One));
        await Assert.That(refusal).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Verifies that the other observers of the shared stream cannot take back a refusal, whichever observer refuses.</summary>
    /// <param name="refusing">The position of the observer that refuses.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(One)]
    [Arguments(Two)]
    public async Task RefusalOfAnObserver_IsFinalForTheSharedStreamAsync(int refusing)
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        var shared = ApplicationRestartManager.ObserveEndSessionMessages();
        List<Action<EndSessionMessage>> observers =
        [
            static message =>
            {
                message.Handled = true;
                message.Result = One;
            },
            static message =>
            {
                message.Handled = false;
                throw new InvalidOperationException();
            },
        ];
        observers.Insert(refusing, Refuse);
        foreach (var observer in observers)
        {
            _ = shared.Subscribe(observer, static _ => { });
        }

        var query = CreateMessage(WindowsMessages.WM_QUERYENDSESSION, 0);

        messages.OnNext(query);

        await Assert.That(query.Handled).IsTrue();
        await Assert.That(query.Result).IsEqualTo(0UL);
    }

    /// <summary>Verifies that the refusal of one stream stays when another stream answers the message as well.</summary>
    /// <param name="isHandlerFirst">A value indicating whether the stream with a handler refuses, before an observer accepts.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RefusalOfAStream_IsFinalForOtherStreamsAsync(bool isHandlerFirst)
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        var withHandler = ApplicationRestartManager.ObserveEndSessionMessages(_ => !isHandlerFirst);
        var shared = ApplicationRestartManager.ObserveEndSessionMessages();
        using var earlier = isHandlerFirst ? withHandler.Subscribe(static _ => { }) : shared.Subscribe(Refuse);
        using var later = isHandlerFirst ? shared.Subscribe(static message => message.Handled = true) : withHandler.Subscribe(static _ => { });
        var query = CreateMessage(WindowsMessages.WM_QUERYENDSESSION, 0);

        messages.OnNext(query);

        await Assert.That(query.Handled).IsTrue();
        await Assert.That(query.Result).IsEqualTo(0UL);
    }

    /// <summary>Verifies that an answer counts when the observer throws after it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnswerBeforeAnException_ReachesTheMessageAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        Exception error = null;
        using var subscription = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(
            static message =>
            {
                Refuse(message);
                throw new InvalidOperationException();
            },
            exception => error = exception);
        var query = CreateMessage(WindowsMessages.WM_QUERYENDSESSION, 0);

        messages.OnNext(query);

        await Assert.That(error).IsTypeOf<InvalidOperationException>();
        await Assert.That(query.Handled).IsTrue();
        await Assert.That(query.Result).IsEqualTo(0UL);
    }

    /// <summary>Verifies that an answer after the observer returned does not reach the message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LateAnswer_DoesNotReachTheMessageAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        var observer = new CoreInteropCoverageTests.RecordingObserver<EndSessionMessage>();
        using var subscription = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(observer);
        var query = CreateMessage(WindowsMessages.WM_QUERYENDSESSION, 0);

        messages.OnNext(query);
        Refuse(observer.Values[0]);

        await Assert.That(query.Handled).IsFalse();
        await Assert.That(query.Result).IsEqualTo(0UL);
    }

    /// <summary>Verifies that an observer can answer WM_ENDSESSION, for which no refusal exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndSessionAnswer_ReplacesAnEarlierOneAsync()
    {
        var answers = new Queue<int>([0, One]);
        var ending = CreateMessage(WindowsMessages.WM_ENDSESSION, 1);
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new ManualObservable<nint>();
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, 0);
        ApplicationRestartManager.ResetEndSessionMessagesForTesting();
        using var subscription = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(message =>
        {
            message.Handled = true;
            message.Result = answers.Dequeue();
        });

        messages.OnNext(ending);
        await Assert.That(ending.Handled).IsTrue();
        await Assert.That(ending.Result).IsEqualTo(0UL);

        messages.OnNext(ending);
        await Assert.That(ending.Result).IsEqualTo(1UL);
    }

    /// <summary>Refuses the end of the session.</summary>
    /// <param name="message">The message to answer.</param>
    private static void Refuse(EndSessionMessage message)
    {
        message.Handled = true;
        message.Result = 0;
    }

    /// <summary>Asks the message window whether the session may end, as Windows does.</summary>
    /// <returns>The answer.</returns>
    /// <exception cref="TimeoutException">The message window did not answer in time.</exception>
    private static IntPtr SendQueryEndSession() =>
        User32Api.TrySendMessage(
            new(SharedMessageWindow.Handle),
            WindowsMessages.WM_QUERYENDSESSION,
            IntPtr.Zero,
            new(EndSessionReasons.ENDSESSION_CLOSEAPP.Value),
            MessageTimeoutMilliseconds,
            out var result)
            ? result
            : throw new TimeoutException();

    /// <summary>Creates a session message that asks the application to close.</summary>
    /// <param name="message">The session message.</param>
    /// <param name="wordParam">The word parameter.</param>
    /// <returns>The window message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessage CreateMessage(WindowsMessages message, nint wordParam) =>
        new(0, message, wordParam, EndSessionReasons.ENDSESSION_CLOSEAPP.Value);
}
