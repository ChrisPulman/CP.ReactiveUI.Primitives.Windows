// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the standard input gets the lines of a stream and is closed after each kind of end.</summary>
public sealed class ProcessCommandInputTests
{
    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Verifies the lines are written one after another in their encoding, and that the input is closed after them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_Lines_WritesAndClosesAsync()
    {
        var stream = new InputStream();
        var input = new ManualObservable<string>();
        List<Exception> errors = [];
        using var writer = new ProcessCommandInput(new(stream), Encoding.UTF8, errors.Add);
        writer.Start(input);
        input.OnNext("ä");
        input.OnNext(null!);
        input.OnNext("b");
        input.Complete();
        await TaskTimeout.WithinAsync(stream.Closed, Timeout);

        await Assert.That(Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo(string.Concat("ä", Environment.NewLine, Environment.NewLine, "b", Environment.NewLine));
        await Assert.That(errors).IsEmpty();
    }

    /// <summary>Verifies the input is closed at once without a stream of lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_NoLines_ClosesAtOnceAsync()
    {
        var stream = new InputStream();
        using var writer = new ProcessCommandInput(new(stream), Encoding.UTF8, static _ => { });
        writer.Start(null);

        await Assert.That(stream.Closed.IsCompleted).IsTrue();
        await Assert.That(stream.ToArray()).IsEmpty();
    }

    /// <summary>Verifies a program that closed its input is no error, and that the source is released.</summary>
    /// <param name="failsOnClose">Whether closing the stream fails as well, which it does when it still has bytes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Start_ClosedInput_IgnoresLinesAsync(bool failsOnClose)
    {
        var stream = new InputStream { WriteError = new(), CloseError = failsOnClose ? new IOException() : null };
        var input = new ManualObservable<string>();
        List<Exception> errors = [];
        using var writer = new ProcessCommandInput(new(stream), Encoding.UTF8, errors.Add);
        writer.Start(input);
        input.OnNext("a");
        await TaskTimeout.WithinAsync(stream.Closed, Timeout);

        await Assert.That(input.HasObservers).IsFalse();
        await Assert.That(errors).IsEmpty();
    }

    /// <summary>Verifies a text that the encoding does not know is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_WrongText_ReportsErrorAsync()
    {
        var stream = new InputStream();
        var input = new ManualObservable<string>();
        TaskCompletionSource<Exception> error = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var encoding = Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
        using var writer = new ProcessCommandInput(new(stream), encoding, error.SetResult);
        writer.Start(input);
        input.OnNext("ä");

        await Assert.That(await TaskTimeout.WithinAsync(error.Task, Timeout)).IsTypeOf<EncoderFallbackException>();
        await TaskTimeout.WithinAsync(stream.Closed, Timeout);
    }

    /// <summary>Verifies an error of the source, also one of its subscription, is reported and closes the input.</summary>
    /// <param name="failsInSubscribe">Whether the subscription throws.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Start_SourceError_ReportsAndClosesAsync(bool failsInSubscribe)
    {
        var stream = new InputStream();
        List<Exception> errors = [];
        using var writer = new ProcessCommandInput(new(stream), Encoding.UTF8, errors.Add);
        writer.Start(new FailingObservable(failsInSubscribe));
        await TaskTimeout.WithinAsync(stream.Closed, Timeout);

        await Assert.That(errors.Count).IsEqualTo(One);
        await Assert.That(errors[Zero]).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Verifies the disposal closes the input without the lines that are not written yet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WaitingLines_DropsThemAsync()
    {
        using var release = new ManualResetEventSlim();
        var stream = new InputStream { Writing = () => _ = release.Wait(Timeout) };
        var input = new ManualObservable<string>();
        var writer = new ProcessCommandInput(new(stream), Encoding.UTF8, static _ => { });
        writer.Start(input);
        input.OnNext("a");
        await TaskTimeout.WithinAsync(stream.Entered, Timeout);
        input.OnNext("b");
        writer.Dispose();
        release.Set();
        await TaskTimeout.WithinAsync(stream.Closed, Timeout);

        await Assert.That(input.HasObservers).IsFalse();
        await Assert.That(Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo($"a{Environment.NewLine}");
    }

    /// <summary>A stream whose calls can wait and fail.</summary>
    private sealed class InputStream : MemoryStream
    {
        /// <summary>The first write.</summary>
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The end.</summary>
        private readonly TaskCompletionSource<bool> _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the callback of a write.</summary>
        internal Action Writing { get; init; } = static () => { };

        /// <summary>Gets the exception of a write.</summary>
        internal IOException? WriteError { get; init; }

        /// <summary>Gets the exception of the disposal.</summary>
        internal IOException? CloseError { get; init; }

        /// <summary>Gets the first write.</summary>
        internal Task Entered => _entered.Task;

        /// <summary>Gets the disposal.</summary>
        internal Task Closed => _closed.Task;

        /// <inheritdoc />
        /// <exception cref="IOException">The test asked for it.</exception>
        public override void Write(byte[] buffer, int offset, int count)
        {
            _ = _entered.TrySetResult(true);
            Writing();
            if (WriteError is not null)
            {
                throw WriteError;
            }

            base.Write(buffer, offset, count);
        }

        /// <inheritdoc />
        /// <exception cref="IOException">The test asked for it.</exception>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _ = _closed.TrySetResult(true);
            if (CloseError is not null)
            {
                throw CloseError;
            }
        }
    }

    /// <summary>A stream of lines that fails.</summary>
    /// <param name="failsInSubscribe">Whether the subscription throws.</param>
    private sealed class FailingObservable(bool failsInSubscribe) : IObservable<string>
    {
        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">The test asked for it.</exception>
        public IDisposable Subscribe(IObserver<string> observer)
        {
            InvalidOperationException error = new("source");
            if (failsInSubscribe)
            {
                throw error;
            }

            observer.OnError(error);
            return EmptyDisposable.Instance;
        }
    }
}
