// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the answers to the session messages and the sharing of the end-session streams.</summary>
public sealed class EndSessionMessageTests
{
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

    /// <summary>Creates a session message that asks the application to close.</summary>
    /// <param name="message">The session message.</param>
    /// <param name="wordParam">The word parameter.</param>
    /// <returns>The window message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessage CreateMessage(WindowsMessages message, nint wordParam) =>
        new(0, message, wordParam, EndSessionReasons.ENDSESSION_CLOSEAPP.Value);
}
