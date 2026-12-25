// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows.Forms;
using TUnit.Assertions.Enums;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the calls to the taskbar of Windows with real windows, and with a window that does not exist.</summary>
public sealed class WindowsTaskbarListApiTests
{
    /// <summary>The number of slots in the method table of the taskbar object.</summary>
    private const int SlotCount = 21;

    /// <summary>The slot of the method that sets the value of the progress.</summary>
    private const int SetValueSlot = 9;

    /// <summary>The slot of the method that sets the state of the progress.</summary>
    private const int SetStateSlot = 10;

    /// <summary>The longest time to wait for the message of Explorer. It never arrives when no Explorer runs.</summary>
    private static readonly TimeSpan CreationTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The part of the window for the thumbnail.</summary>
    private static readonly NativeRect Clip = new(0, 0, Ten, Ten);

    /// <summary>Sets the value of the progress.</summary>
    /// <param name="self">The taskbar object.</param>
    /// <param name="window">The window.</param>
    /// <param name="completed">The completed part.</param>
    /// <param name="total">The value at the end.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetValueCall(IntPtr self, IntPtr window, ulong completed, ulong total);

    /// <summary>Sets the state of the progress.</summary>
    /// <param name="self">The taskbar object.</param>
    /// <param name="window">The window.</param>
    /// <param name="state">The native state.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetStateCall(IntPtr self, IntPtr window, int state);

    /// <summary>Verifies no call throws for a window that does not exist, and Windows gives the same answers in both apartments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingWindow_DoNotThrowAsync()
    {
        var singleThreaded = CallEverything(IntPtr.Zero);
        var multithreaded = await Task.Run(static () => CallEverything(IntPtr.Zero));

        await Assert.That(multithreaded).IsEquivalentTo(singleThreaded, CollectionOrdering.Matching);
    }

    /// <summary>Verifies the value comes before the state, because Windows changes the state with a value, and each state has its native value.</summary>
    /// <param name="state">The state.</param>
    /// <param name="flag">The native state.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TaskbarProgressState.None, 0)]
    [Arguments(TaskbarProgressState.Indeterminate, One)]
    [Arguments(TaskbarProgressState.Normal, Two)]
    [Arguments(TaskbarProgressState.Error, Four)]
    [Arguments(TaskbarProgressState.Paused, Eight)]
    public async Task SetProgress_State_FollowsValueAsync(TaskbarProgressState state, int flag)
    {
        List<string> calls = [];
        SetValueCall setValue = (_, window, completed, total) => Record($"{window} value {completed} of {total}");
        SetStateCall setState = (_, window, native) => Record($"{window} state {native}");
        using ComObjectStub list = new(ITaskbarList3.IID_Guid, SlotCount, (SetValueSlot, setValue), (SetStateSlot, setState));
        int status;
        unsafe
        {
            status = WindowsTaskbarListApi.SetProgress((ITaskbarList3*)list.Pointer, (HWND)(IntPtr)Six, state, Five, Ten);
        }

        await Assert.That(calls).IsEquivalentTo(["6 value 5 of 10", $"6 state {flag}"], CollectionOrdering.Matching);
        await Assert.That(status).IsEqualTo(Two);

        // The last call has the highest status.
        int Record(string call)
        {
            calls.Add(call);
            return calls.Count;
        }
    }

    /// <summary>Verifies a class that Windows does not know, which has no taskbar object to use.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Invoke_UnknownClass_ReturnsFalseAsync()
    {
        var isCalled = false;
        bool isAccepted;
        unsafe
        {
            isAccepted = WindowsTaskbarListApi.Invoke(Guid.NewGuid(), _ =>
            {
                isCalled = true;
                return default;
            });
        }

        await Assert.That(isAccepted).IsFalse();
        await Assert.That(isCalled).IsFalse();
    }

    /// <summary>Verifies the status of the call decides the answer, with the real taskbar object of Windows.</summary>
    /// <param name="status">The native status.</param>
    /// <param name="expected">The expected answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, true)]
    [Arguments(One, true)]
    [Arguments(unchecked((int)0x80004005), false)]
    public async Task Invoke_Status_DecidesAnswerAsync(int status, bool expected)
    {
        Guid taskbarList = new("56FDF344-FD6D-11D0-958A-006097C9A090");
        bool isAccepted;
        unsafe
        {
            isAccepted = WindowsTaskbarListApi.Invoke(taskbarList, _ => new(status));
        }

        await Assert.That(isAccepted).IsEqualTo(expected);
    }

    /// <summary>
    /// Verifies every setting on a visible form. Windows reports the taskbar button only when Explorer runs, so the test sends the same
    /// message too. The window procedure of the form reports the clicks, also after the form created its handle again.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateTaskbarButton_Form_AppliesSettingsAndReportsClicksAsync()
    {
        var createdMessage = (WindowsMessages)WindowsMessage.RegisterWindowsMessage("TaskbarButtonCreated");
        List<int> clicks = [];
        var isCreated = false;
        using Form form = new() { Text = "Taskbar button", ShowInTaskbar = true };
        var button = form.CreateTaskbarButton();
        using var clickSubscription = button.ObserveThumbnailButtonClicks().Subscribe(clicks.Add);
        using var messageSubscription = form.ObserveWindowMessages().Subscribe(message => isCreated |= message.Message == createdMessage);
        await Assert.That(button.SetProgress(HalfFloat)).IsFalse();

        form.Show();
        _ = SpinWait.SpinUntil(
            () =>
            {
                FormsApplication.DoEvents();
                return isCreated;
            },
            CreationTimeout);
        SetEverything(button);
        _ = User32Api.SendMessage(form.Handle, createdMessage, IntPtr.Zero, IntPtr.Zero);
        SendClick(form.Handle, One);
        form.ShowInTaskbar = false;
        form.ShowInTaskbar = true;
        SendClick(form.Handle, Two);
        ClearEverything(button);
        button.Dispose();
        SendClick(form.Handle, Three);

        await Assert.That(clicks).IsEquivalentTo([One, Two]);
    }

    /// <summary>Verifies the controller of a WPF window works before the window has a handle and after that, until the window closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateTaskbarButton_Window_FollowsHandleAsync()
    {
        CoreInteropCoverageTests.RecordingObserver<int> clicks = new();
        System.Windows.Window window = new();
        using var button = window.CreateTaskbarButton();
        using var subscription = button.ObserveThumbnailButtonClicks().Subscribe(clicks);
        var isAccepted = button.SetProgress(HalfFloat);
        WindowInteropHelper helper = new(window);
        SendClick(helper.EnsureHandle(), Six);
        SetEverything(button);
        window.Close();

        await Assert.That(isAccepted).IsFalse();
        await Assert.That(clicks.Values).IsEquivalentTo([Six]);
        await Assert.That(clicks.Completed).IsTrue();
    }

    /// <summary>Verifies a form that already has a handle, and forms and windows that cannot be used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateTaskbarButton_OtherWindows_AreCheckedAsync()
    {
        List<int> clicks = [];
        using (Form form = new())
        {
            var windowHandle = form.Handle;
            using var button = form.CreateTaskbarButton();
            using var subscription = button.ObserveThumbnailButtonClicks().Subscribe(clicks.Add);
            _ = button.SetProgress(HalfFloat);
            SendClick(windowHandle, Four);
        }

        Form disposed = new();
        disposed.Dispose();

        await Assert.That(clicks).IsEquivalentTo([Four]);
        await Assert.That(static () => ((Form)null!).CreateTaskbarButton()).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ((System.Windows.Window)null!).CreateTaskbarButton()).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => disposed.CreateTaskbarButton()).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Calls every function once.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <returns>The answers of Windows.</returns>
    private static bool[] CallEverything(IntPtr windowHandle)
    {
        WindowsTaskbarListApi api = new();
        using var toolbar = ThumbnailToolbar.Create([]);
        return
        [
            api.AllowMessage(windowHandle, (uint)WindowsMessages.WM_COMMAND),
            api.SetProgress(windowHandle, TaskbarProgressState.Paused, One, Two),
            api.SetOverlayIcon(windowHandle, IntPtr.Zero, string.Empty),
            api.SetThumbnailToolTip(windowHandle, "Text"),
            api.SetThumbnailToolTip(windowHandle, null),
            api.SetThumbnailClip(windowHandle, Clip),
            api.SetThumbnailClip(windowHandle, null),
            api.AddThumbnailButtons(windowHandle, toolbar.Buttons),
            api.UpdateThumbnailButtons(windowHandle, toolbar.Buttons),
        ];
    }

    /// <summary>Changes every setting. Windows can refuse each one, because the computer can have no taskbar.</summary>
    /// <param name="button">The taskbar button.</param>
    private static void SetEverything(TaskbarButton button)
    {
        using var icon = Icons.NativeIconMethods.CopyIcon(SystemIcons.Information.Handle);
        _ = button.SetThumbnailButtons([new(icon, "Play"), new(icon, "Next")]);
        _ = button.SetThumbnailButtons([new(icon, "Play") { IsEnabled = false }]);
        _ = button.SetProgress(TaskbarProgressState.Indeterminate, 0);
        _ = button.SetProgress(TaskbarProgressState.Error, HalfFloat);
        _ = button.SetOverlayIcon(icon, "Busy");
        _ = button.SetThumbnailToolTip("Player");
        _ = button.SetThumbnailClip(Clip);
    }

    /// <summary>Removes the settings.</summary>
    /// <param name="button">The taskbar button.</param>
    private static void ClearEverything(TaskbarButton button)
    {
        _ = button.ClearProgress();
        _ = button.ClearOverlayIcon();
        _ = button.SetThumbnailToolTip(null);
        _ = button.ClearThumbnailClip();
    }

    /// <summary>Sends the message that Explorer sends after a click on a thumbnail button.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="position">The position of the button.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SendClick(IntPtr windowHandle, int position) =>
        _ = User32Api.SendMessage(windowHandle, WindowsMessages.WM_COMMAND, (IntPtr)(0x1800A000 + position), IntPtr.Zero);
}
