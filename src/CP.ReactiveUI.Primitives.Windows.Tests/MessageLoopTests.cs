// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that each message pump uses its own thread's operations.</summary>
public sealed class MessageLoopTests
{
    /// <summary>Verifies that an override cannot consume or dispatch another thread's messages.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OverrideOperations_AffectsOnlyCallingThreadAsync()
    {
        var receivedMessage = false;
        Exception workerError = null;
        Thread worker = new(() =>
        {
            try
            {
                SharedMessageWindow.PostQuitMessageForTesting();
                receivedMessage = MessageLoop.TryGetMessage(out var message);
                MessageLoop.Dispatch(ref message);
            }
            catch (Exception error)
            {
                workerError = error;
            }
        }) { IsBackground = true };
        var fakeDispatchCount = 0;
        bool completed;
        using (MessageLoop.OverrideOperationsForTesting(
            static (out Msg message, nint _, uint _, uint _) =>
            {
                message = default;
                return 1;
            },
            (ref Msg _) =>
            {
                fakeDispatchCount++;
            }))
        {
            worker.Start();
            completed = worker.Join(TimeSpan.FromSeconds(Five));
        }

        await Assert.That(completed).IsTrue();
        await Assert.That(workerError).IsNull();
        await Assert.That(receivedMessage).IsFalse();
        await Assert.That(fakeDispatchCount).IsEqualTo(0);
    }
}
