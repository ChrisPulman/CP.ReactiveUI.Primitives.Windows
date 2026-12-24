// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how a message loop with a cancellation token ends, on threads with a real message queue.</summary>
public sealed class MessageLoopCancellationTests
{
    /// <summary>Verifies that a token that another thread cancels ends a loop that waits for messages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TokenCanceledOnAnotherThread_EndsTheLoopAsync()
    {
        using var cancellation = new CancellationTokenSource();
        using var isRunning = new ManualResetEventSlim();
        var loop = StartLoop(isRunning.Set, cancellation.Token);

        await Assert.That(isRunning.Wait(TimeSpan.FromSeconds(Ten))).IsTrue();
        await Assert.That(loop.IsCompleted).IsFalse();
        cancellation.CancelAfter(TimeSpan.Zero);

        await Assert.That(await EndsAsync(loop)).IsTrue();
    }

    /// <summary>Verifies that a callback that the loop runs can end the loop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TokenCanceledInACallback_EndsTheLoopAsync()
    {
        using var cancellation = new CancellationTokenSource();

        var loop = StartLoop(cancellation.Cancel, cancellation.Token);

        await Assert.That(await EndsAsync(loop)).IsTrue();
        await Assert.That(cancellation.IsCancellationRequested).IsTrue();
    }

    /// <summary>Verifies that a loop with a canceled token dispatches no message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanceledToken_DispatchesNothingAsync()
    {
        var isDispatched = false;

        var loop = StartLoop(() => isDispatched = true, new(canceled: true));

        await Assert.That(await EndsAsync(loop)).IsTrue();
        await Assert.That(isDispatched).IsFalse();
    }

    /// <summary>Verifies that WM_QUIT ends a loop whose token is not canceled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QuitMessage_EndsTheLoopAsync()
    {
        using var cancellation = new CancellationTokenSource();

        var loop = StartLoop(SharedMessageWindow.PostQuitMessageForTesting, cancellation.Token);

        await Assert.That(await EndsAsync(loop)).IsTrue();
        await Assert.That(cancellation.IsCancellationRequested).IsFalse();
    }

    /// <summary>Runs a message loop on a new thread.</summary>
    /// <param name="callback">Runs in a window procedure when the loop dispatches the first message.</param>
    /// <param name="cancellationToken">The token that ends the loop.</param>
    /// <returns>A task that ends with the loop, and fails when the loop throws.</returns>
    private static Task<bool> StartLoop(Action callback, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                using var window = new Control();
                window.CreateControl();
                _ = window.BeginInvoke(callback);
                MessageLoop.ProcessMessages(cancellationToken);
                completion.SetResult(true);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        })
        { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Waits for the end of a loop.</summary>
    /// <param name="loop">The loop.</param>
    /// <returns><see langword="true" /> when the loop ended in time.</returns>
    private static async Task<bool> EndsAsync(Task<bool> loop) =>
        await Task.WhenAny(loop, Task.Delay(TimeSpan.FromSeconds(Ten))) == loop && await loop;
}
