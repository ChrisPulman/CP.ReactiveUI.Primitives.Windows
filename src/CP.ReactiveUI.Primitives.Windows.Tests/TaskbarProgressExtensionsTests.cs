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

/// <summary>Verifies the operators that show the progress of a stream on a taskbar button.</summary>
public sealed class TaskbarProgressExtensionsTests
{
    /// <summary>The handle of the test window.</summary>
    private const int Window = 100;

    /// <summary>The call for the start of work with a known length.</summary>
    private const string Start = "100 progress Normal 0/1000";

    /// <summary>The call for work without a known length.</summary>
    private const string Activity = "100 progress Indeterminate 0/1000";

    /// <summary>The call for work that is half complete.</summary>
    private const string Half = "100 progress Normal 500/1000";

    /// <summary>The call that removes the progress.</summary>
    private const string End = "100 progress None 0/1000";

    /// <summary>Verifies values pass through and appear on the button, and the completion removes the progress.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_Completion_RemovesProgressAsync()
    {
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        using Signal<double> source = new();
        CoreInteropCoverageTests.RecordingObserver<double> observer = new();
        using var subscription = source.ShowOnTaskbar(button).Subscribe(observer);
        source.OnNext(QuarterFloat);
        source.OnNext(HalfFloat);
        source.OnCompleted();

        await Assert.That(observer.Values).IsEquivalentTo([(double)QuarterFloat, HalfFloat], CollectionOrdering.Matching);
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo(
            [Start, "100 progress Normal 250/1000", Half, End],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies an error keeps the last value in red, also after the subscription ended, and passes through.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_ErrorAfterValue_ShowsLastValueInRedAsync()
    {
        InvalidOperationException failure = new("work");
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        using Signal<double> source = new();
        CoreInteropCoverageTests.RecordingObserver<double> observer = new();
        using (source.ShowOnTaskbar(button).Subscribe(observer))
        {
            source.OnNext(HalfFloat);
            source.OnError(failure);
        }

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(api.Calls[api.Calls.Count - 1]).IsEqualTo("100 progress Error 500/1000");
    }

    /// <summary>Verifies an error without progress shows a full bar, because an empty one is invisible.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_ErrorWithoutValue_ShowsFullBarAsync()
    {
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        using Signal<double> source = new();
        using var subscription = source.ShowOnTaskbar(button).Subscribe(static _ => { }, static _ => { });
        source.OnError(new InvalidOperationException("work"));

        await Assert.That(api.Calls).IsEquivalentTo([Start, "100 progress Error 1000/1000"], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the end of the subscription stops the work and removes the progress.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_Unsubscribed_RemovesProgressAsync()
    {
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        using ManualObservable<double> source = new();
        var subscription = source.ShowOnTaskbar(button).Subscribe(static _ => { });
        source.OnNext(HalfFloat);
        subscription.Dispose();

        await Assert.That(source.HasObservers).IsFalse();
        await Assert.That(api.Calls).IsEquivalentTo([Start, Half, End], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a value that arrives after the end changes nothing, and a completed stream does not remove the progress of a later one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_LateValue_ChangesNothingAsync()
    {
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        UncheckedObservable<double> source = new();
        var subscription = source.ShowOnTaskbar(button).Subscribe(static _ => { });
        source.Observer.OnCompleted();
        _ = button.SetProgress(HalfFloat);
        source.Observer.OnNext(QuarterFloat);
        subscription.Dispose();

        await Assert.That(api.Calls).IsEquivalentTo([Start, End, Half], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the animation starts with the subscription, continues after another progress, and ends with the work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowActivityOnTaskbar_Work_ShowsAnimationAsync()
    {
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        using Signal<string> source = new();
        CoreInteropCoverageTests.RecordingObserver<string> observer = new();
        using var subscription = source.ShowActivityOnTaskbar(button).Subscribe(observer);
        source.OnNext("one");
        _ = button.SetProgress(HalfFloat);
        source.OnNext("two");
        source.OnCompleted();

        await Assert.That(observer.Values).IsEquivalentTo(["one", "two"], CollectionOrdering.Matching);
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo([Activity, Half, Activity, End], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the work continues when the button is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_ButtonDisposed_ContinuesAsync()
    {
        FakeTaskbarListApi api = new();
        var button = CreateButton(api);
        using Signal<double> source = new();
        CoreInteropCoverageTests.RecordingObserver<double> observer = new();
        using var subscription = source.ShowOnTaskbar(button).Subscribe(observer);
        button.Dispose();
        source.OnNext(One);
        source.OnCompleted();

        await Assert.That(observer.Values).IsEquivalentTo([(double)One]);
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo([Start, End], CollectionOrdering.Matching);
    }

    /// <summary>Verifies work that cannot start and an observer that throws leave no progress behind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowOnTaskbar_Exceptions_RemoveProgressAsync()
    {
        InvalidOperationException failure = new("observer");
        FakeTaskbarListApi api = new();
        using var button = CreateButton(api);
        using Signal<double> source = new();
        FailingObservable failing = new(failure);
        var notStarted = await Assert.That(() => failing.ShowOnTaskbar(button).Subscribe(static _ => { })).Throws<InvalidOperationException>();
        using var subscription = source.ShowOnTaskbar(button).Subscribe(_ => throw failure);
        var thrown = await Assert.That(() => source.OnNext(HalfFloat)).Throws<InvalidOperationException>();

        await Assert.That(notStarted).IsSameReferenceAs(failure);
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(api.Calls).IsEquivalentTo([Start, End, Start, Half, End], CollectionOrdering.Matching);
    }

    /// <summary>Verifies missing arguments are rejected at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Operators_MissingArguments_ThrowAsync()
    {
        using var button = CreateButton(new());
        using Signal<double> source = new();

        await Assert.That(() => source.ShowOnTaskbar(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => source.ShowActivityOnTaskbar(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => ((IObservable<double>)null!).ShowOnTaskbar(button)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => ((IObservable<string>)null!).ShowActivityOnTaskbar(button)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Creates a taskbar button for the test window and forgets the calls of its creation.</summary>
    /// <param name="api">Records the calls.</param>
    /// <returns>The taskbar button.</returns>
    private static TaskbarButton CreateButton(FakeTaskbarListApi api)
    {
        var button = TaskbarButton.Create((IntPtr)Window, new ManualObservable<WindowMessageInfo>(), api);
        api.Calls.Clear();
        return button;
    }

    /// <summary>Represents work that cannot start.</summary>
    /// <param name="failure">The exception of the subscription.</param>
    private sealed class FailingObservable(Exception failure) : IObservable<double>
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable Subscribe(IObserver<double> observer) => throw failure;
    }
}
