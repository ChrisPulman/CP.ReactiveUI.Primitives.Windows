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

/// <summary>Verifies the state of the taskbar and its streams.</summary>
public sealed class TaskbarMonitorTests
{
    /// <summary>The handle of a window that existed before the subscription.</summary>
    private const int ExistingWindow = 0x1234;

    /// <summary>The longest time to wait for the shared window.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The message of Explorer after it created the taskbar.</summary>
    private static readonly WindowsMessages TaskbarCreated = (WindowsMessages)WindowsMessage.RegisterWindowsMessage("TaskbarCreated");

    /// <summary>Verifies the state of this computer, which has a taskbar or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSnapshot_RealComputer_IsConsistentAsync()
    {
        var snapshot = TaskbarMonitor.GetSnapshot();

        await Assert.That(snapshot.IsPresent).IsEqualTo(snapshot.Bounds.Width > 0 && snapshot.Bounds.Height > 0);
        await Assert.That(snapshot.Edge is AppBarEdges.Left or AppBarEdges.Top or AppBarEdges.Right or AppBarEdges.Bottom).IsTrue();
    }

    /// <summary>Verifies the answers of Windows are converted, also when there is no taskbar.</summary>
    /// <param name="width">The width of the taskbar.</param>
    /// <param name="state">The native state.</param>
    /// <param name="isPresent">Whether there is a taskbar.</param>
    /// <param name="isAutoHide">Whether the taskbar hides itself.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Ten, AppBarStates.AutoHide, true, true)]
    [Arguments(Ten, AppBarStates.AlwaysOnTop, true, false)]
    [Arguments(Zero, AppBarStates.None, false, false)]
    public async Task GetSnapshot_Answers_AreConvertedAsync(int width, AppBarStates state, bool isPresent, bool isAutoHide)
    {
        TaskbarSnapshot snapshot;
        using (OverrideTaskbar(() => width, state))
        {
            snapshot = TaskbarMonitor.GetSnapshot();
        }

        await Assert.That(snapshot).IsEqualTo(new(isPresent, AppBarEdges.Right, new(0, 0, width, width), isAutoHide));
    }

    /// <summary>Verifies the state is read again only after the messages that Windows and Explorer send when the taskbar can have changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsChange_Message_IsRecognizedAsync()
    {
        await Assert.That(TaskbarMonitor.IsChange(CreateMessage(TaskbarCreated), TaskbarCreated)).IsTrue();
        await Assert.That(TaskbarMonitor.IsChange(CreateMessage(WindowsMessages.WM_SETTINGCHANGE), TaskbarCreated)).IsTrue();
        await Assert.That(TaskbarMonitor.IsChange(CreateMessage(WindowsMessages.WM_DISPLAYCHANGE), TaskbarCreated)).IsTrue();
        await Assert.That(TaskbarMonitor.IsChange(CreateMessage(WindowsMessages.WM_APP), TaskbarCreated)).IsFalse();
    }

    /// <summary>Verifies the stream starts with the current state, reads it after the three messages, and delivers equal states once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_Messages_DeliverDistinctStatesAsync()
    {
        using ManualObservable<WindowMessage> messages = new();
        using BehaviorSignal<nint> handles = new(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        var width = One;
        var reads = Zero;
        using var taskbar = OverrideTaskbar(GetWidth, AppBarStates.None);
        StreamRecorder<TaskbarSnapshot> observer = new();
        using (TaskbarMonitor.ObserveChanges().Subscribe(observer))
        {
            messages.OnNext(CreateMessage(TaskbarCreated));
            var isReadAgain = SpinWait.SpinUntil(() => Volatile.Read(ref reads) == Two, Timeout);
            await Assert.That(isReadAgain).IsTrue();

            await ChangeAsync(Two, TaskbarCreated);
            await ChangeAsync(Three, WindowsMessages.WM_SETTINGCHANGE);
            await ChangeAsync(Four, WindowsMessages.WM_DISPLAYCHANGE);
        }

        var widths = observer.Values.ConvertAll(static snapshot => snapshot.Bounds.Width);
        await Assert.That(widths).IsEquivalentTo([One, Two, Three, Four], CollectionOrdering.Matching);
        await Assert.That(messages.HasObservers).IsFalse();

        int GetWidth()
        {
            var current = Volatile.Read(ref width);
            _ = Interlocked.Increment(ref reads);
            return current;
        }

        async Task ChangeAsync(int newWidth, WindowsMessages message)
        {
            Volatile.Write(ref width, newWidth);
            messages.OnNext(CreateMessage(message));
            _ = await observer.WaitForAsync(snapshot => snapshot.Bounds.Width == newWidth);
        }
    }

    /// <summary>Verifies a taskbar that does not answer does not stop the shared window, and the later state arrives on a thread pool thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_BusyTaskbar_DoesNotStopTheWindowAsync()
    {
        using ManualObservable<WindowMessage> messages = new();
        using BehaviorSignal<nint> handles = new(ExistingWindow);
        using var streams = SharedMessageWindow.OverrideStreamsForTesting(messages, handles, ExistingWindow);
        using ManualResetEventSlim continued = new();
        var isBusy = false;
        using var taskbar = OverrideTaskbar(GetWidth, AppBarStates.None);
        SnapshotRecorder<TaskbarSnapshot> observer = new();
        using var subscription = TaskbarMonitor.ObserveChanges().Subscribe(observer);
        var first = (observer.Values.Length, observer.IsThreadPoolThread);
        Volatile.Write(ref isBusy, true);
        messages.OnNext(CreateMessage(WindowsMessages.WM_SETTINGCHANGE));
        continued.Set();
        var states = await observer.WaitForValuesAsync(Two);

        await Assert.That(first).IsEqualTo((One, false));
        await Assert.That(states[One].Bounds.Width).IsEqualTo(Two);
        await Assert.That(observer.IsThreadPoolThread).IsTrue();

        int GetWidth()
        {
            if (!Volatile.Read(ref isBusy))
            {
                return One;
            }

            return continued.Wait(Timeout) ? Two : Zero;
        }
    }

    /// <summary>Verifies only the message of Explorer reports a new taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateCreated_Messages_SelectsNewTaskbarAsync()
    {
        var count = 0;
        using ManualObservable<WindowMessage> messages = new();
        using var subscription = TaskbarMonitor.CreateCreated(messages, TaskbarCreated).Subscribe(_ => count++);
        messages.OnNext(CreateMessage(WindowsMessages.WM_SETTINGCHANGE));
        messages.OnNext(CreateMessage(TaskbarCreated));

        await Assert.That(count).IsEqualTo(One);
    }

    /// <summary>Verifies the message reaches the observers through the real shared window. Explorer is not restarted for this.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveCreated_RealWindow_ReportsNewTaskbarAsync()
    {
        TaskCompletionSource<bool> first = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> second = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using var firstSubscription = TaskbarMonitor.ObserveCreated().Subscribe(_ => first.TrySetResult(true));
        using var secondSubscription = TaskbarMonitor.ObserveCreated().Subscribe(_ => second.TrySetResult(true));
        var hasWindow = SpinWait.SpinUntil(static () => SharedMessageWindow.Handle != 0, Timeout);
        _ = User32Api.SendMessage((IntPtr)SharedMessageWindow.Handle, TaskbarCreated, IntPtr.Zero, IntPtr.Zero);

        await Assert.That(hasWindow).IsTrue();
        await Assert.That(await TaskTimeout.WithinAsync(first.Task, Timeout)).IsTrue();
        await Assert.That(await TaskTimeout.WithinAsync(second.Task, Timeout)).IsTrue();
    }

    /// <summary>Creates a message of the shared window.</summary>
    /// <param name="message">The message number.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessage CreateMessage(WindowsMessages message) => new(ExistingWindow, message, 0, 0);

    /// <summary>Replaces the answers of Windows about the taskbar.</summary>
    /// <param name="getWidth">Gets the width and the height. Zero means there is no taskbar.</param>
    /// <param name="state">The state.</param>
    /// <returns>A scope that restores the function of Windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable OverrideTaskbar(Func<int> getWidth, AppBarStates state) =>
        Shell32Api.OverrideAppBarMessageOperationForTesting((AppBarMessages message, ref AppBarData.NativeAppBarData data) =>
        {
            if (message == AppBarMessages.GetState)
            {
                return (IntPtr)(int)state;
            }

            var width = getWidth();
            data = new(IntPtr.Zero, 0, AppBarEdges.Right, new(0, 0, width, width), 0);
            return (IntPtr)width;
        });
}
