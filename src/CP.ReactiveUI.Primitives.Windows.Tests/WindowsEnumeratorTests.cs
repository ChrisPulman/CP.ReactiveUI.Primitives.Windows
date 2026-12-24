// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests Windows Enumerator Tests behavior.</summary>
public class WindowsEnumeratorTests
{
    /// <summary>Defines the TestValue400 test value.</summary>
    private const int MaxFindAttempts = 10;

    /// <summary>Defines the TestValue10 test value.</summary>
    private const int TestValue10 = 10;

    /// <summary>Tests Enumerate Windows Sync.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateWindowsSyncAsync()
    {
        var count = 0;
        foreach (var unused in WindowsEnumerator.EnumerateWindows((IInteropWindow)null))
        {
            count++;
        }

        await Assert.That(count > 0).IsTrue();
    }

    /// <summary>Tests Enumerate Window Handles Sync.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateWindowHandlesSyncAsync()
    {
        var count = 0;
        foreach (var unused in WindowsEnumerator.EnumerateWindowHandles((IInteropWindow)null))
        {
            count++;
        }

        await Assert.That(count > 0).IsTrue();
    }

    /// <summary>Tests Enumerate Windows Take10.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateWindows_Take10Async()
    {
        var count = 0;
        foreach (var unused in WindowsEnumerator.EnumerateWindows((IInteropWindow)null))
        {
            count++;
            if (count == TestValue10)
            {
                break;
            }
        }

        await Assert.That(count == TestValue10).IsTrue();
    }

    /// <summary>Tests Enumerate Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateWindowsAsync()
    {
        var windows = WindowsEnumerator.ObserveWindows();
        await Assert.That(windows).IsNotNull();
    }

    /// <summary>Tests Enumerate Window Handles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateWindowHandlesAsync()
    {
        var windows = WindowsEnumerator.ObserveWindowHandles();
        await Assert.That(windows).IsNotNull();
    }

    /// <summary>Tests Enumerate Windows Async Find.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnumerateWindowsAsync_FindAsync()
    {
        using var form = new Form { Text = Guid.NewGuid().ToString(), TopLevel = true, };
        form.Show();

        // Important, otherwise Windows doesn't have time to display the window!
        Application.DoEvents();

        var windowFound = false;
        for (var attempt = 0; attempt < MaxFindAttempts && !windowFound; attempt++)
        {
            Application.DoEvents();
            foreach (var info in WindowsEnumerator.EnumerateWindows((IInteropWindow)null))
            {
                if (info.Handle != form.Handle)
                {
                    continue;
                }

                windowFound = true;
                break;
            }
        }

        await Assert.That(windowFound).IsTrue();
    }

    /// <summary>Verifies a failing predicate ends the native enumeration and reaches the caller afterwards.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailingPredicateReachesCallerOutsideCallbackAsync()
    {
        var operations = new SingleWindowOperations();
        using var scope = WindowsEnumerator.OverrideOperationsForTesting(operations);

        await Assert.That(static () => WindowsEnumerator.EnumerateWindowHandles(null, static _ => throw new InvalidOperationException())).Throws<InvalidOperationException>();
        await Assert.That(static () => WindowsEnumerator.EnumerateWindows(null, static _ => throw new InvalidOperationException())).Throws<InvalidOperationException>();
        await Assert.That(operations.CallbackResults).IsEquivalentTo([false, false]);
    }

    /// <summary>Verifies the parent selects the enumerated windows, and a missing parent selects the top-level windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParentSelectsEnumeratedWindowsAsync()
    {
        var operations = new SingleWindowOperations();
        using var scope = WindowsEnumerator.OverrideOperationsForTesting(operations);
        var parentHandle = new IntPtr(Two);
        var parent = InteropWindowFactory.CreateFor(parentHandle);
        var handleObserver = new FailingObserver<IntPtr>();
        var windowObserver = new FailingObserver<IInteropWindow>();

        await Assert.That(WindowsEnumerator.EnumerateWindowHandles(null, null)).IsEquivalentTo([new IntPtr(One)]);
        await Assert.That(WindowsEnumerator.EnumerateWindowHandles(parent, null)).IsEquivalentTo([new IntPtr(One)]);
        IInteropWindow[] windows = [.. WindowsEnumerator.EnumerateWindows(null), .. WindowsEnumerator.EnumerateWindows(parent)];
        await Assert.That(windows.Length).IsEqualTo(Two);
        await Assert.That(windows[Zero].Handle).IsEqualTo(new(One));
        await Assert.That(windows[One].Handle).IsEqualTo(new(One));
        using var handleSubscription = WindowsEnumerator.ObserveWindowHandles(parentHandle).Subscribe(handleObserver);
        _ = await handleObserver.WaitForErrorAsync();
        using var windowSubscription = WindowsEnumerator.ObserveWindows(parentHandle).Subscribe(windowObserver);
        _ = await windowObserver.WaitForErrorAsync();

        await Assert.That(operations.ParentHandles.SequenceEqual([IntPtr.Zero, parentHandle, IntPtr.Zero, parentHandle, parentHandle, parentHandle])).IsTrue();
    }

    /// <summary>Verifies a failing observer receives the error instead of losing it on the enumeration task.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailingObserverReceivesErrorAsync()
    {
        var operations = new SingleWindowOperations();
        using var scope = WindowsEnumerator.OverrideOperationsForTesting(operations);
        var handleObserver = new FailingObserver<IntPtr>();
        var windowObserver = new FailingObserver<IInteropWindow>();

        using var handleSubscription = WindowsEnumerator.ObserveWindowHandles().Subscribe(handleObserver);
        await Assert.That(await handleObserver.WaitForErrorAsync()).IsTypeOf<InvalidOperationException>();
        using var windowSubscription = WindowsEnumerator.ObserveWindows().Subscribe(windowObserver);
        await Assert.That(await windowObserver.WaitForErrorAsync()).IsTypeOf<InvalidOperationException>();

        await Assert.That(operations.CallbackResults).IsEquivalentTo([false, false]);
    }

    /// <summary>Tests Enumerate Windows Async Take10.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public Task EnumerateWindowsAsync_Take10Async() => EnumerateWindows_Take10Async();

    /// <summary>Enumerates one window and records what its callback returns.</summary>
    private sealed class SingleWindowOperations : WindowsEnumerator.WindowsEnumeratorOperations
    {
        /// <summary>Gets the values returned by the callback.</summary>
        internal List<bool> CallbackResults { get; } = [];

        /// <summary>Gets the parent handles that were enumerated.</summary>
        internal List<IntPtr> ParentHandles { get; } = [];

        /// <inheritdoc />
        internal override bool EnumChildWindows(IntPtr parentWindowHandle, Func<IntPtr, bool> callback)
        {
            ParentHandles.Add(parentWindowHandle);
            CallbackResults.Add(callback(new(One)));
            return true;
        }
    }

    /// <summary>An observer that fails for every value and records the reported error.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    private sealed class FailingObserver<T> : IObserver<T>
    {
        /// <summary>The reported error.</summary>
        private readonly TaskCompletionSource<Exception> _error = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        public void OnError(Exception error) => _ = _error.TrySetResult(error);

        /// <inheritdoc />
        public void OnNext(T value) => throw new InvalidOperationException("The observer failed.");

        /// <summary>Waits for the reported error.</summary>
        /// <returns>The error, or null when none is reported in time.</returns>
        internal async Task<Exception> WaitForErrorAsync()
        {
            var completed = await Task.WhenAny(_error.Task, Task.Delay(TimeSpan.FromSeconds(Ten)));
            return ReferenceEquals(completed, _error.Task) ? await _error.Task : null;
        }
    }
}
