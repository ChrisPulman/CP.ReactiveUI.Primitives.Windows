// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the text, message and thread wrappers of User32.</summary>
public sealed class User32ApiMessageTests
{
    /// <summary>Defines the wallpaper path which the native fake returns.</summary>
    private const string WallpaperPath = @"C:\Users\Public\Pictures\wallpaper-with-a-long-name.jpg";

    /// <summary>Defines a synthetic handle value.</summary>
    private const int HandleValue = 0x1234;

    /// <summary>Defines a parameter which must keep its sign.</summary>
    private const int NegativeParameter = -65_536;

    /// <summary>Defines the title-bar bounds which a test window reports.</summary>
    private static readonly NativeRect TitleBarBounds = new(One, Two, Three, Four);

    /// <summary>Verifies that the copied character count, not the reported length, defines the text.</summary>
    /// <param name="textLength">The length of the text.</param>
    /// <param name="reportedLength">The length which the window reports.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(5, 5)]
    [Arguments(5, 15)]
    [Arguments(300, 310)]
    public async Task GetTextFromWindow_ReturnsTheCopiedTextAsync(int textLength, int reportedLength)
    {
        var expected = new string('x', textLength);
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            SendMessage = (_, message, wordParameter, longParameter) => message == WindowsMessages.WM_GETTEXTLENGTH
                ? new(reportedLength)
                : new(CopyText(expected, longParameter, wordParameter.ToInt32())),
        });

        await Assert.That(User32Api.GetTextFromWindow(new(HandleValue))).IsEqualTo(expected);
    }

    /// <summary>Verifies that a window without text gives null, also when it reports a length.</summary>
    /// <param name="reportedLength">The length which the window reports.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(10)]
    [Arguments(300)]
    public async Task GetTextFromWindow_WithoutCopiedText_ReturnsNullAsync(int reportedLength)
    {
        using var overrides = User32Api.OverrideOperationsForTesting(new() { SendMessage = (_, message, _, _) => message == WindowsMessages.WM_GETTEXTLENGTH ? new(reportedLength) : IntPtr.Zero });

        await Assert.That(User32Api.GetTextFromWindow(new(HandleValue))).IsNull();
    }

    /// <summary>Verifies that a control which returns a larger count than its buffer cannot make the wrapper read past it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTextFromWindow_WithATooLargeCount_ReturnsTheReportedLengthAsync()
    {
        const string Text = "text";
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            SendMessage = static (_, message, wordParameter, longParameter) =>
            {
                if (message == WindowsMessages.WM_GETTEXTLENGTH)
                {
                    return new(Four);
                }

                var length = CopyText(Text, longParameter, wordParameter.ToInt32());
                return new(length + ThreeHundred);
            },
        });

        await Assert.That(User32Api.GetTextFromWindow(new(HandleValue))).IsEqualTo(Text);
    }

    /// <summary>Verifies that a window whose reported length is too large still gives its real text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task GetTextFromWindow_WithAnOverreportingWindow_ReturnsTheRealTextAsync()
    {
        using var window = new OverreportingWindow("short");
        var shortText = User32Api.GetTextFromWindow(window.Handle);
        window.Text = new('y', ThreeHundred);
        var longText = User32Api.GetTextFromWindow(window.Handle);

        await Assert.That(shortText).IsEqualTo("short");
        await Assert.That(longText).IsEqualTo(window.Text);
    }

    /// <summary>Verifies that a window whose thread does not read messages cannot block the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTextFromWindow_WhenTheWindowDoesNotAnswer_ReturnsNullAsync()
    {
        using var window = new UnresponsiveWindow();
        var limit = TimeSpan.FromSeconds(Sixty);
        var handle = await TaskTimeout.WithinAsync(window.Handle, limit);

        var text = await TaskTimeout.WithinAsync(Task.Run(() => User32Api.GetTextFromWindow(handle)), limit);

        await Assert.That(text).IsNull();
        await Assert.That(User32Api.IsWindow(handle)).IsTrue();
    }

    /// <summary>Verifies that the caller answers a window which needs an answer from the caller before it gives its text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTextFromWindow_WhenTheWindowAsksTheCaller_ReturnsTheTextAsync()
    {
        using var owner = new RespondingWindow();
        var window = await TaskTimeout.WithinAsync(owner.Window, TimeSpan.FromSeconds(Sixty));

        // Only the thread which reads the text can answer for its own window.
        using var callerWindow = new OverreportingWindow("caller");
        window.AskedWindow = callerWindow.Handle;
        string text = null;

        // A busy computer can exceed the time limit of one call.
        for (var attempt = 0; attempt < Ten && text is null; attempt++)
        {
            text = User32Api.GetTextFromWindow(window.Handle);
        }

        await Assert.That(callerWindow.WordParameter).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(text).IsEqualTo(window.Text);
    }

    /// <summary>Verifies that a window which copies its text after the time limit still writes to valid memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTextFromWindow_WhenTheTextIsLate_KeepsTheBufferAsync()
    {
        const string Text = "late text";
        var buffer = IntPtr.Zero;
        var capacity = Zero;
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            TrySendMessage = (IntPtr _, WindowsMessages message, IntPtr wordParameter, IntPtr longParameter, out IntPtr result) =>
            {
                buffer = longParameter;
                capacity = wordParameter.ToInt32();
                var isAnswered = message == WindowsMessages.WM_GETTEXTLENGTH;
                result = isAnswered ? new(Text.Length) : IntPtr.Zero;
                return isAnswered;
            },
        });

        var text = User32Api.GetTextFromWindow(new(HandleValue));
        AllocationPressure.CollectUnreachableObjects();
        var copiedLength = CopyText(Text, buffer, capacity);
        AllocationPressure.CollectUnreachableObjects();

        await Assert.That(text).IsNull();
        await Assert.That(copiedLength).IsEqualTo(Text.Length);
        await Assert.That(Marshal.PtrToStringUni(buffer)).IsEqualTo(Text);
    }

    /// <summary>Verifies that the information which a window writes is returned.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task GetTitleBarInfoEx_ReturnsTheInformationOfTheWindowAsync()
    {
        using var window = new TitleBarWindow();

        var information = User32Api.GetTitleBarInfoEx(window.Handle);

        await Assert.That(information.Bounds).IsEqualTo(TitleBarBounds);
        await Assert.That(window.ReceivedSize).IsEqualTo(Marshal.SizeOf<TitleBarInfoEx>());
    }

    /// <summary>Verifies that a window whose thread does not read messages cannot block the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTitleBarInfoEx_WhenTheWindowDoesNotAnswer_ReturnsEmptyInformationAsync()
    {
        using var window = new UnresponsiveWindow();
        var limit = TimeSpan.FromSeconds(Sixty);
        var handle = await TaskTimeout.WithinAsync(window.Handle, limit);

        var information = await TaskTimeout.WithinAsync(Task.Run(() => User32Api.GetTitleBarInfoEx(handle)), limit);

        await Assert.That(information).IsEqualTo(TitleBarInfoEx.Create());
        await Assert.That(User32Api.IsWindow(handle)).IsTrue();
    }

    /// <summary>Verifies that a window of this process which writes its information after the time limit still writes to valid memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task GetTitleBarInfoEx_WhenTheInformationIsLate_KeepsTheBufferAsync()
    {
        var buffer = IntPtr.Zero;
        using var window = new TitleBarWindow();
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            TrySendMessage = (IntPtr _, WindowsMessages _, IntPtr _, IntPtr longParameter, out IntPtr result) =>
            {
                buffer = longParameter;
                result = IntPtr.Zero;
                return false;
            },
        });

        var information = User32Api.GetTitleBarInfoEx(window.Handle);
        AllocationPressure.CollectUnreachableObjects();
        Marshal.StructureToPtr(TitleBarBounds, buffer, false);
        AllocationPressure.CollectUnreachableObjects();

        await Assert.That(information).IsEqualTo(TitleBarInfoEx.Create());
        await Assert.That(Marshal.PtrToStructure<NativeRect>(buffer)).IsEqualTo(TitleBarBounds);
    }

    /// <summary>Verifies that no memory stays in use for a request which fails and cannot be answered later.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTitleBarInfoEx_WhenThereIsNoWindow_KeepsNoMemoryAsync()
    {
        const int RequestCount = 100_000;
        const long LargestGrowth = 4_000_000;
        var before = GC.GetTotalMemory(true);

        for (var request = 0; request < RequestCount; request++)
        {
            _ = User32Api.GetTitleBarInfoEx(IntPtr.Zero);
        }

        await Assert.That(GC.GetTotalMemory(true) - before).IsLessThan(LargestGrowth);
    }

    /// <summary>Verifies that a caption is returned whole for every length.</summary>
    /// <param name="length">The caption length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(10)]
    [Arguments(259)]
    [Arguments(260)]
    [Arguments(300)]
    public async Task GetText_ReturnsTheWholeCaptionAsync(int length)
    {
        var expected = new string('x', length);
        using var overrides = User32Api.OverrideOperationsForTesting(new() { GetWindowTextLength = _ => length, GetWindowText = (_, buffer, capacity) => CopyText(expected, buffer, capacity) });

        await Assert.That(User32Api.GetText(new(HandleValue))).IsEqualTo(expected);
    }

    /// <summary>Verifies that a caption which grows after its length is read is not cut to the old length.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetText_WhenTheCaptionGrows_ReturnsTheNewCaptionAsync()
    {
        const string Caption = "a longer caption";
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            GetWindowTextLength = static _ => One,
            GetWindowText = static (_, buffer, capacity) => CopyText(Caption, buffer, capacity),
        });

        await Assert.That(User32Api.GetText(new(HandleValue))).IsEqualTo(Caption);
    }

    /// <summary>Verifies the caption of a real window which is longer than the standard buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task GetText_WithALongManagedCaption_RoundTripsAsync()
    {
        var expected = new string('z', ThreeHundred);
        using var window = new Form { Text = expected };

        await Assert.That(User32Api.GetText(window.Handle)).IsEqualTo(expected);
    }

    /// <summary>Verifies that every integer overload keeps the sign of its parameters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SendMessage_WithIntegers_KeepsTheSignAsync()
    {
        var parameters = new List<(IntPtr Word, IntPtr Long)>();
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            SendMessage = (_, _, wordParameter, longParameter) =>
            {
                parameters.Add((wordParameter, longParameter));
                return new(-One);
            },
        });

        var integerResult = User32Api.SendMessage(new(HandleValue), WindowsMessages.WM_APP, -One, NegativeParameter);
        var scrollResult = User32Api.SendMessage(new(HandleValue), WindowsMessages.WM_VSCROLL, ScrollBarCommands.SB_LINEDOWN, NegativeParameter);
        var systemResult = User32Api.SendMessage(new(HandleValue), WindowsMessages.WM_SYSCOMMAND, SysCommands.SC_CLOSE, new(NegativeParameter));

        await Assert.That(integerResult).IsEqualTo(new(-One));
        await Assert.That(scrollResult).IsEqualTo(-One);
        await Assert.That(systemResult).IsEqualTo(new(-One));
        await Assert.That(parameters[0]).IsEqualTo((new(-One), new(NegativeParameter)));
        await Assert.That(parameters[1]).IsEqualTo((new((int)ScrollBarCommands.SB_LINEDOWN), new(NegativeParameter)));
        await Assert.That(parameters[Two]).IsEqualTo((new((int)SysCommands.SC_CLOSE), new(NegativeParameter)));
    }

    /// <summary>Verifies that a real window procedure receives negative parameters unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task SendMessage_WithNegativeIntegers_ReachesTheWindowProcedureAsync()
    {
        using var window = new OverreportingWindow(string.Empty);

        _ = User32Api.SendMessage(window.Handle, WindowsMessages.WM_APP, -One, NegativeParameter);

        await Assert.That(window.WordParameter).IsEqualTo(new(-One));
        await Assert.That(window.LongParameter).IsEqualTo(new(NegativeParameter));
    }

    /// <summary>Verifies that the wallpaper buffer is as large as the size which is passed to Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemParametersInfo_ForTheWallpaper_SizesTheBufferFromTheParameterAsync()
    {
        const uint BufferLength = 260U;
        var value = new StringBuilder();
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            SystemParametersInfoBuffer = static (_, parameterValue, buffer, _) =>
                ClearText(buffer, checked((int)parameterValue))
                && CopyText(WallpaperPath, buffer, checked((int)parameterValue)) > Zero,
        });

        var succeeded = User32Api.SystemParametersInfo(
            SystemParametersInfoActions.SPI_GETDESKWALLPAPER,
            BufferLength,
            value,
            SystemParametersInfoBehaviors.None);

        await Assert.That(succeeded).IsTrue();
        await Assert.That(value.ToString()).IsEqualTo(WallpaperPath);
    }

    /// <summary>Verifies that the parameter of another action does not change the size of the buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemParametersInfo_ForAnotherAction_KeepsTheBufferSizeAsync()
    {
        var value = new StringBuilder(WallpaperPath, OneHundredTwentyEight);
        using var overrides = User32Api.OverrideOperationsForTesting(new() { SystemParametersInfoBuffer = static (_, _, buffer, _) => ClearText(buffer, OneHundredTwentyEight) });

        var succeeded = User32Api.SystemParametersInfo(
            SystemParametersInfoActions.SPI_SETDESKWALLPAPER,
            ThreeHundred,
            value,
            SystemParametersInfoBehaviors.None);

        await Assert.That(succeeded).IsTrue();
        await Assert.That(value.Capacity).IsEqualTo(OneHundredTwentyEight);
        await Assert.That(value.Length).IsEqualTo(Zero);
    }

    /// <summary>Verifies the wrappers which read the state of a thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThreadStateGetters_ReturnTheNativeHandlesAsync()
    {
        var threadIds = new List<int>();
        using var overrides = User32Api.OverrideOperationsForTesting(new()
        {
            GetCurrentThreadId = static () => Nine,
            GetThreadDesktop = threadId =>
            {
                threadIds.Add(threadId);
                return new(HandleValue);
            },
            GetFocus = static () => new(One),
            GetCapture = static () => new(Two),
        });

        await Assert.That(User32Api.GetThreadDesktop(Seven)).IsEqualTo(new(HandleValue));
        await Assert.That(User32Api.GetCurrentThreadDesktop()).IsEqualTo(new(HandleValue));
        await Assert.That(User32Api.GetFocus()).IsEqualTo(new(One));
        await Assert.That(User32Api.GetCapture()).IsEqualTo(new(Two));
        await Assert.That(threadIds).IsEquivalentTo([Seven, Nine]);
    }

    /// <summary>Verifies the native getters against the state which the setters change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task ThreadStateGetters_ReadTheStateOfTheCallingThreadAsync()
    {
        using var window = new OverreportingWindow(string.Empty);
        _ = User32Api.SetCapture(window.Handle);
        var capture = User32Api.GetCapture();
        var released = User32Api.ReleaseCapture();
        var captureAfterRelease = User32Api.GetCapture();
        var focus = User32Api.GetFocus();
        var desktop = User32Api.GetThreadDesktop(Kernel32Api.GetCurrentThreadId());
        var cursorPosition = new User32Operations().GetCursorPosition();
        var expectedCursorPosition = System.Windows.Forms.Cursor.Position;

        await Assert.That(capture).IsEqualTo(window.Handle);
        await Assert.That(released).IsTrue();
        await Assert.That(captureAfterRelease).IsEqualTo(IntPtr.Zero);
        await Assert.That(focus).IsEqualTo(IntPtr.Zero);
        await Assert.That(desktop).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(cursorPosition).IsEqualTo(expectedCursorPosition);
    }

    /// <summary>Verifies that window enumeration rejects a missing callback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowEnumeration_WithoutACallback_ThrowsAsync()
    {
        await Assert.That(static () => User32Api.EnumWindows(null, IntPtr.Zero)).Throws<ArgumentNullException>();
        await Assert.That(static () => User32Api.EnumChildWindows(IntPtr.Zero, null, IntPtr.Zero)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the callback receives the child of a real window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task EnumChildWindows_WithARealWindow_VisitsTheChildAsync()
    {
        using var window = new Form();
        var parentHandle = window.Handle;
        using var child = new System.Windows.Forms.Label { Parent = window };
        var childHandle = child.Handle;
        var visited = new List<IntPtr>();

        _ = User32Api.EnumChildWindows(
            parentHandle,
            (windowHandle, _) =>
            {
                visited.Add(windowHandle);
                return true;
            },
            IntPtr.Zero);

        await Assert.That(visited).Contains(childHandle);
    }

    /// <summary>Verifies that a child window is found by its caption and class, and that the search continues after it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [TestExecutor<STAThreadExecutor>]
    public async Task FindWindowEx_WithARealWindow_FindsTheChildAsync()
    {
        const string Caption = "child caption";
        using var window = new Form();
        var parentHandle = window.Handle;
        using var child = new System.Windows.Forms.Label { Parent = window, Text = Caption };
        var childHandle = child.Handle;
        var className = User32Api.GetClassname(childHandle);

        var foundByCaption = User32Api.FindWindowEx(parentHandle, IntPtr.Zero, null, Caption);
        var foundByClass = User32Api.FindWindowEx(parentHandle, IntPtr.Zero, className, null);
        var foundAfterChild = User32Api.FindWindowEx(parentHandle, childHandle, className, Caption);
        var foundByOtherCaption = User32Api.FindWindowEx(parentHandle, IntPtr.Zero, className, "another caption");

        await Assert.That(foundByCaption).IsEqualTo(childHandle);
        await Assert.That(foundByClass).IsEqualTo(childHandle);
        await Assert.That(foundAfterChild).IsEqualTo(IntPtr.Zero);
        await Assert.That(foundByOtherCaption).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Copies text to a native buffer the way Windows does: cut to the capacity and always terminated.</summary>
    /// <param name="text">The text to copy.</param>
    /// <param name="buffer">The native buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>The number of copied characters without the terminating null character.</returns>
    private static int CopyText(string text, IntPtr buffer, int capacity)
    {
        var length = Math.Min(text.Length, capacity - One);
        Marshal.Copy(text.ToCharArray(), Zero, buffer, length);
        Marshal.WriteInt16(buffer, length * sizeof(char), Zero);
        return length;
    }

    /// <summary>Writes null characters to a whole native buffer.</summary>
    /// <param name="buffer">The native buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>Always true, the result of a successful native call.</returns>
    private static bool ClearText(IntPtr buffer, int capacity)
    {
        Marshal.Copy(new char[capacity], Zero, buffer, capacity);
        return true;
    }

    /// <summary>Owns a window whose thread does not read messages until the window is disposed.</summary>
    private sealed class UnresponsiveWindow : IDisposable
    {
        /// <summary>Provides the handle after the window is created.</summary>
        private readonly TaskCompletionSource<IntPtr> _handle = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Ends the wait of the window thread.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Stores the thread which owns the window.</summary>
        private readonly Thread _thread;

        /// <summary>Initializes a new instance of the <see cref="UnresponsiveWindow"/> class.</summary>
        internal UnresponsiveWindow()
        {
            _thread = new(Run) { IsBackground = true, Name = "User32 test window without message loop" };

            // A wait on a single-threaded apartment would answer sent messages.
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        /// <summary>Gets the window handle.</summary>
        internal Task<IntPtr> Handle => _handle.Task;

        /// <inheritdoc />
        public void Dispose()
        {
            _release.Set();
            _thread.Join();
            _release.Dispose();
        }

        /// <summary>Creates the window and keeps its thread busy.</summary>
        private void Run()
        {
            using var window = new OverreportingWindow("text");
            _handle.SetResult(window.Handle);
            _release.Wait();
        }
    }

    /// <summary>Answers the request for title-bar information with known bounds.</summary>
    private sealed class TitleBarWindow : System.Windows.Forms.NativeWindow, IDisposable
    {
        /// <summary>Defines the offset of the bounds in the native information, which starts with its size.</summary>
        private const int BoundsOffset = sizeof(uint);

        /// <summary>Initializes a new instance of the <see cref="TitleBarWindow"/> class.</summary>
        internal TitleBarWindow() => CreateHandle(new());

        /// <summary>Gets the size which the caller stored in the requested structure.</summary>
        internal int ReceivedSize { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => DestroyHandle();

        /// <inheritdoc />
        protected override void WndProc(ref FormsMessage m)
        {
            if ((WindowsMessages)m.Msg != WindowsMessages.WM_GETTITLEBARINFOEX)
            {
                base.WndProc(ref m);
                return;
            }

            ReceivedSize = Marshal.ReadInt32(m.LParam);
            Marshal.StructureToPtr(TitleBarBounds, IntPtr.Add(m.LParam, BoundsOffset), false);
        }
    }

    /// <summary>Owns a window whose thread reads messages until the window is disposed.</summary>
    private sealed class RespondingWindow : IDisposable
    {
        /// <summary>Provides the window after it is created.</summary>
        private readonly TaskCompletionSource<OverreportingWindow> _window = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Stores the thread which owns the window.</summary>
        private readonly Thread _thread;

        /// <summary>Stores the message loop of the window thread.</summary>
        private System.Windows.Threading.Dispatcher _dispatcher;

        /// <summary>Initializes a new instance of the <see cref="RespondingWindow"/> class.</summary>
        internal RespondingWindow()
        {
            _thread = new(Run) { IsBackground = true, Name = "User32 test window with message loop" };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }

        /// <summary>Gets the window.</summary>
        internal Task<OverreportingWindow> Window => _window.Task;

        /// <inheritdoc />
        public void Dispose()
        {
            _dispatcher.BeginInvokeShutdown(System.Windows.Threading.DispatcherPriority.Send);
            _thread.Join();
        }

        /// <summary>Creates the window and reads its messages.</summary>
        private void Run()
        {
            _dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            using var window = new OverreportingWindow("text");
            _window.SetResult(window);
            System.Windows.Threading.Dispatcher.Run();
        }
    }

    /// <summary>Reports a text length which is larger than its text, and records the parameters of application messages.</summary>
    private sealed class OverreportingWindow : System.Windows.Forms.NativeWindow, IDisposable
    {
        /// <summary>Defines the number of characters which are reported in excess.</summary>
        private const int ExcessLength = 10;

        /// <summary>Initializes a new instance of the <see cref="OverreportingWindow"/> class.</summary>
        /// <param name="text">The window text.</param>
        internal OverreportingWindow(string text)
        {
            Text = text;
            CreateHandle(new());
        }

        /// <summary>Gets or sets the window text.</summary>
        internal string Text { get; set; }

        /// <summary>Gets or sets the window which has to answer an application message before the text is copied, or zero.</summary>
        internal IntPtr AskedWindow { get; set; }

        /// <summary>Gets the word parameter of the last application message.</summary>
        internal IntPtr WordParameter { get; private set; }

        /// <summary>Gets the long parameter of the last application message.</summary>
        internal IntPtr LongParameter { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => DestroyHandle();

        /// <inheritdoc />
        protected override void WndProc(ref FormsMessage m)
        {
            switch ((WindowsMessages)m.Msg)
            {
                case WindowsMessages.WM_GETTEXTLENGTH:
                {
                    m.Result = new(Text.Length + ExcessLength);
                    return;
                }

                case WindowsMessages.WM_GETTEXT:
                {
                    if (AskedWindow != IntPtr.Zero)
                    {
                        _ = User32Api.SendMessage(AskedWindow, WindowsMessages.WM_APP, m.WParam, IntPtr.Zero);
                    }

                    m.Result = new(CopyText(Text, m.LParam, m.WParam.ToInt32()));
                    return;
                }

                case WindowsMessages.WM_APP:
                {
                    WordParameter = m.WParam;
                    LongParameter = m.LParam;
                    return;
                }

                default:
                {
                    base.WndProc(ref m);
                    return;
                }
            }
        }
    }
}
