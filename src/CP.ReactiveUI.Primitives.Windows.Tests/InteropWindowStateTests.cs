// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how interop windows read, correct, and forget native window state.</summary>
public sealed class InteropWindowStateTests
{
    /// <summary>The handle of the window under test.</summary>
    private static readonly IntPtr WindowHandle = new(OneThousandTwoHundredThirtyFour);

    /// <summary>The handle of a first parent window.</summary>
    private static readonly IntPtr ParentHandle = new(FourThousandThreeHundredTwentyOne);

    /// <summary>The handle of a second parent window.</summary>
    private static readonly IntPtr OtherParentHandle = new(FourThousandEightHundred);

    /// <summary>The bounds of the first parent window.</summary>
    private static readonly NativeRect ParentBounds = new(Zero, Zero, Hundred, Hundred);

    /// <summary>The bounds of the window under test, which extend beyond the parent window.</summary>
    private static readonly NativeRect WindowBounds = new(Fifty, Fifty, Hundred, Hundred);

    /// <summary>Gets a missing window.</summary>
    private static IInteropWindow MissingWindow => null;

    /// <summary>Verifies only child windows are cropped to the window that contains them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_CropsChildWindowsOnlyAsync()
    {
        var operations = new StubInteropOperations();
        operations.Parents[WindowHandle] = ParentHandle;
        operations.Infos[ParentHandle] = CreateInfo(ParentBounds, WindowStyleFlags.WS_VISIBLE);
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);

        operations.Infos[WindowHandle] = CreateInfo(WindowBounds, WindowStyleFlags.WS_POPUP);
        var popup = CreateWindow().GetInfo();
        operations.Infos[WindowHandle] = CreateInfo(WindowBounds, WindowStyleFlags.WS_CHILD);
        var child = CreateWindow().GetInfo();
        operations.Parents.Clear();
        var detached = CreateWindow().GetInfo();

        var visibleBounds = new NativeRect(Fifty, Fifty, Fifty, Fifty);
        await Assert.That(popup.Bounds).IsEqualTo(WindowBounds);
        await Assert.That(popup.ClientBounds).IsEqualTo(WindowBounds);
        await Assert.That(child.Bounds).IsEqualTo(visibleBounds);
        await Assert.That(child.ClientBounds).IsEqualTo(visibleBounds);
        await Assert.That(detached.Bounds).IsEqualTo(WindowBounds);
    }

    /// <summary>Verifies a forced refresh reads the parent and the maximized state again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_ForcedRefreshIgnoresCachedStateAsync()
    {
        var frameBounds = new NativeRect(SixtyOne, SixtyOne, NinetyNine, NinetyNine);
        var operations = new StubInteropOperations { FrameBounds = frameBounds };
        operations.Infos[WindowHandle] = CreateInfo(WindowBounds, WindowStyleFlags.WS_VISIBLE);
        operations.Parents[WindowHandle] = ParentHandle;
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        using var version = WindowsVersion.OverrideVersionProviderForTesting(static () => new(Ten, Zero));
        using var enumeration = WindowsEnumerator.OverrideOperationsForTesting(new ChildlessOperations());
        var window = CreateWindow();

        var restored = window.GetInfo(forceUpdate: true);
        var firstParent = window.ParentWindow.Handle;
        operations.Zoomed = true;
        operations.Parents[WindowHandle] = OtherParentHandle;
        var maximized = window.GetInfo(forceUpdate: true);

        await Assert.That(restored.Bounds).IsEqualTo(frameBounds);
        await Assert.That(firstParent).IsEqualTo(ParentHandle);
        await Assert.That(maximized.Bounds).IsEqualTo(WindowBounds);
        await Assert.That(window.IsMaximized).IsTrue();
        await Assert.That(window.ParentWindow.Handle).IsEqualTo(OtherParentHandle);
    }

    /// <summary>Verifies the visible frame is used for app windows, also when they are maximized.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_UsesVisibleFrameOfAppWindowsAsync()
    {
        var operations = new StubInteropOperations { FrameBounds = ParentBounds, Zoomed = true };
        operations.Infos[WindowHandle] = CreateInfo(WindowBounds, WindowStyleFlags.WS_VISIBLE);
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        using var version = WindowsVersion.OverrideVersionProviderForTesting(static () => new(Six, Three));
        var window = new InteropWindow(WindowHandle) { Classname = AppQueryExtensions.AppWindowClass };

        await Assert.That(window.GetInfo().Bounds).IsEqualTo(ParentBounds);
    }

    /// <summary>Verifies the raw bounds stay in use before Windows 10 and without automatic correction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_KeepsRawBoundsWithoutFrameCorrectionAsync()
    {
        var operations = new StubInteropOperations { FrameBounds = ParentBounds };
        operations.Infos[WindowHandle] = CreateInfo(WindowBounds, WindowStyleFlags.WS_VISIBLE);
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        var uncorrected = CreateWindow().GetInfo(forceUpdate: false, autoCorrect: false);
        WindowInfo older;
        using (WindowsVersion.OverrideVersionProviderForTesting(static () => new(Six, One)))
        {
            older = CreateWindow().GetInfo();
        }

        await Assert.That(uncorrected.Bounds).IsEqualTo(WindowBounds);
        await Assert.That(older.Bounds).IsEqualTo(WindowBounds);
    }

    /// <summary>Verifies a forced parent lookup replaces the cached parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetParentWindow_ForcedRefreshReplacesCachedParentAsync()
    {
        var operations = new StubInteropOperations();
        operations.Parents[WindowHandle] = ParentHandle;
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        var window = CreateWindow();

        var firstParent = window.GetParent();
        operations.Parents[WindowHandle] = OtherParentHandle;

        await Assert.That(firstParent).IsEqualTo(ParentHandle);
        await Assert.That(window.GetParentWindow().Handle).IsEqualTo(ParentHandle);
        await Assert.That(window.GetParentWindow(forceUpdate: true).Handle).IsEqualTo(OtherParentHandle);
    }

    /// <summary>Verifies descendants report the window that contains them rather than the enumerated window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetChildren_AssignsActualParentsAsync()
    {
        var operations = new StubInteropOperations();
        operations.Parents[ParentHandle] = WindowHandle;
        operations.Parents[OtherParentHandle] = ParentHandle;
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        using var enumeration = WindowsEnumerator.OverrideOperationsForTesting(new DescendantOperations());
        var root = CreateWindow();

        IInteropWindow[] descendants = [.. root.GetChildren(forceUpdate: true)];

        await Assert.That(descendants[Zero].GetParentWindow()).IsSameReferenceAs(root);
        await Assert.That(descendants[Zero].HasParent).IsTrue();
        await Assert.That(descendants[One].GetParentWindow().Handle).IsEqualTo(ParentHandle);
    }

    /// <summary>Verifies one missing scroll bar does not hide the other one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetWindowScroller_RemembersOnlyWindowsWithoutScrollBarsAsync()
    {
        var operations = new StubInteropOperations();
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        using var scrollScope = WindowScroller.OverrideOperationsForTesting(new CoverageFinalWindowScrollerTests.RecordingScrollOperations());
        var window = CreateWindow();

        operations.ScrollableBars.Add(ScrollBarTypes.Horizontal);
        var missingVertical = window.GetWindowScroller();
        var horizontal = window.GetWindowScroller(ScrollBarTypes.Horizontal);

        await Assert.That(missingVertical).IsNull();
        await Assert.That(window.CanScroll).IsTrue();
        await Assert.That(horizontal.ScrollBarType).IsEqualTo(ScrollBarTypes.Horizontal);
        await Assert.That(horizontal.WheelDelta).IsEqualTo(ThreeHundredSixty);

        operations.ScrollableBars.Clear();
        operations.ScrollableBars.Add(ScrollBarTypes.Vertical);

        await Assert.That(window.GetWindowScroller(ScrollBarTypes.Horizontal)).IsNull();
        await Assert.That(window.CanScroll).IsTrue();

        operations.ScrollableBars.Clear();

        await Assert.That(window.GetWindowScroller()).IsNull();
        await Assert.That(window.CanScroll).IsFalse();

        operations.ScrollableBars.Add(ScrollBarTypes.Vertical);

        await Assert.That(window.GetWindowScroller()).IsNull();
        await Assert.That(window.GetWindowScroller(forceUpdate: true)).IsNotNull();
    }

    /// <summary>Verifies commands that move or resize a window forget the cached geometry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowStateCommands_ForgetCachedGeometryAsync()
    {
        var operations = new StubInteropOperations();
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        var window = CreateWindow();
        Func<IInteropWindow>[] commands = [window.Maximize, window.Minimize, window.Restore];

        foreach (var command in commands)
        {
            window.Info = WindowInfo.Create();
            window.Placement = WindowPlacement.Create();

            await Assert.That(command()).IsSameReferenceAs(window);
            await Assert.That(window.Info).IsNull();
            await Assert.That(window.Placement).IsNull();
        }

        window.Info = WindowInfo.Create();
        var placement = WindowPlacement.Create();
        _ = window.SetPlacement(placement);

        await Assert.That(operations.ShowCommands).IsEquivalentTo([ShowWindowCommands.Maximize, ShowWindowCommands.Minimize, ShowWindowCommands.Restore]);
        await Assert.That(window.Placement).IsEqualTo(placement);
        await Assert.That(window.Info).IsNull();
        await Assert.That(window.IsMaximized).IsNull();
        await Assert.That(window.IsMinimized).IsNull();
    }

    /// <summary>Verifies an empty window is reported as a failed capture whatever the cached bounds are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PrintWindow_EmptyWindowReturnsNullAsync()
    {
        var operations = new StubInteropOperations();
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        var window = CreateWindow();
        window.Info = CreateInfo(WindowBounds, WindowStyleFlags.WS_VISIBLE);

        var missing = window.PrintWindow();
        operations.Infos[WindowHandle] = CreateInfo(new(Zero, Zero, Hundred, Zero), WindowStyleFlags.WS_VISIBLE);
        var flat = window.PrintWindow();

        await Assert.That(missing).IsNull();
        await Assert.That(flat).IsNull();
        await Assert.That(window.Info?.Bounds).IsEqualTo(WindowBounds);
    }

    /// <summary>Verifies a capture covers the whole native window rather than the cached bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PrintWindow_CoversWholeNativeWindowAsync()
    {
        using var form = new Form { Width = ThreeHundred, Height = TwoHundred, ShowInTaskbar = false };
        form.Show();
        var window = form.AsInteropWindow();
        window.Info = CreateInfo(new(Zero, Zero, Ten, Ten), WindowStyleFlags.WS_VISIBLE);

        using var capture = window.PrintWindow();

        await Assert.That(capture.Size).IsEqualTo(form.Size);
    }

    /// <summary>Verifies the title of a window of the calling thread is read, so that the window is found as a top-level window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCaption_WindowOfCallingThread_ReadsTitleAsync()
    {
        using var form = new Form { Text = nameof(GetCaption_WindowOfCallingThread_ReadsTitleAsync), ShowInTaskbar = false };
        form.Show();
        var formHandle = form.Handle;
        var window = InteropWindowFactory.CreateFor(formHandle);

        var isOwnWindow = window.IsOwnedByCurrentThread();
        var caption = window.GetCaption();
        var isTopLevel = window.IsTopLevel();
        var isEnumerated = ContainsHandle(InteropWindowQueryExtensions.GetTopLevelWindows(), formHandle);
        form.Text = nameof(InteropWindowStateTests);
        var updatedCaption = window.GetCaption(forceUpdate: true);

        await Assert.That(isOwnWindow).IsTrue();
        await Assert.That(caption).IsEqualTo(nameof(GetCaption_WindowOfCallingThread_ReadsTitleAsync));
        await Assert.That(isTopLevel).IsTrue();
        await Assert.That(isEnumerated).IsTrue();
        await Assert.That(updatedCaption).IsEqualTo(nameof(InteropWindowStateTests));
    }

    /// <summary>Verifies the caption of an edit control of the calling process is the text that the user typed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCaption_EditControlOfThisProcess_ReadsTheCurrentTextAsync()
    {
        using var form = new Form();
        using var input = new System.Windows.Forms.TextBox();
        form.Controls.Add(input);
        _ = form.Handle;
        var window = InteropWindowFactory.CreateFor(input.Handle);

        input.Text = nameof(InteropWindowStateTests);

        await Assert.That(window.GetCaption()).IsEqualTo(nameof(InteropWindowStateTests));
        await Assert.That(window.CaptionOperation().Capture()).IsEqualTo(nameof(InteropWindowStateTests));
    }

    /// <summary>Verifies the windows of a process that does not exist cannot be enumerated.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetWindowsForProcess_MissingProcess_ThrowsDuringEnumerationAsync()
    {
        using var windows = InteropWindowQueryExtensions.GetWindowsForProcess(int.MaxValue).GetEnumerator();

        await Assert.That(() => _ = windows.MoveNext()).Throws<ArgumentException>();
    }

    /// <summary>Verifies a rejected capture returns no bitmap and logs the error that Windows gave.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PrintWindow_LogsTheWindowsErrorOfARejectedCaptureAsync()
    {
        const int captureFailedEventId = 2001;
        const int invalidWindowHandle = 1400;
        var operations = new StubInteropOperations();
        operations.Infos[IntPtr.Zero] = CreateInfo(WindowBounds, WindowStyleFlags.WS_VISIBLE);
        using var scope = InteropWindowExtensions.OverrideOperationsForTesting(operations);
        List<LoggedEntry> entries = [];
        using var loggerFactory = new RecordingLoggerFactory(entries.Add);
        WindowsLogging.LoggerFactory = loggerFactory;
        try
        {
            await Assert.That(new InteropWindow(IntPtr.Zero).PrintWindow()).IsNull();
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }

        var failure = entries.Find(static entry => entry.EventId == captureFailedEventId);
        await Assert.That(failure.Level).IsEqualTo(LogLevel.Error);
        await Assert.That((failure.Exception as Win32Exception)?.NativeErrorCode).IsEqualTo(invalidWindowHandle);
    }

    /// <summary>Verifies there is no visible frame when the desktop is not composed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultOperations_ReportNoFrameWithoutCompositionAsync()
    {
        using var form = new Form { ShowInTaskbar = false };
        form.Show();
        using var environment = DwmApi.OverrideEnvironmentForTesting(
            static () => null,
            static () => false,
            static () => true,
            static () => false,
            static () => false);

        var found = new InteropWindowExtensions.InteropWindowOperations().TryGetExtendedFrameBounds(form.Handle, out var bounds);

        await Assert.That(found).IsFalse();
        await Assert.That(bounds).IsEqualTo(NativeRect.Empty);
    }

    /// <summary>Verifies the suggested location is in the working area that was tested.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetVisibleLocation_ReturnsWorkingAreaOriginAsync()
    {
        var display = new DisplayInfo { Bounds = new(Zero, Zero, FourHundred, FourHundred), IsPrimary = true, WorkingArea = new(Zero, Forty, FourHundred, ThreeHundredSixty) };

        var found = InteropWindowExtensions.GetVisibleLocation(new(NineHundred, NineHundred, Hundred, Hundred), [display], out var location);

        await Assert.That(found).IsTrue();
        await Assert.That(location).IsEqualTo(new(Zero, Forty));
    }

    /// <summary>Verifies every window extension rejects a missing window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_RejectMissingWindowAsync()
    {
        Action[] calls =
        [
            static () => MissingWindow.Exists(),
            static () => MissingWindow.Fill(),
            static () => MissingWindow.GetCaption(),
            static () => MissingWindow.GetChildren(),
            static () => MissingWindow.GetClassname(),
            static () => MissingWindow.GetInfo(),
            static () => MissingWindow.GetParent(),
            static () => MissingWindow.GetParentWindow(),
            static () => MissingWindow.GetPlacement(),
            static () => MissingWindow.GetProcessId(),
            static () => MissingWindow.GetText(),
            static () => MissingWindow.GetWindowScroller(),
            static () => MissingWindow.GetZOrderedChildren(),
            static () => MissingWindow.IsMaximized(),
            static () => MissingWindow.IsMinimized(),
            static () => MissingWindow.IsVisible(),
            static () => MissingWindow.IsOwnedByCurrentProcess(),
            static () => MissingWindow.IsOwnedByCurrentThread(),
            static () => MissingWindow.Maximize(),
            static () => MissingWindow.Minimize(),
            static () => MissingWindow.Restore(),
            static () => MissingWindow.SetExtendedStyle(ExtendedWindowStyleFlags.None),
            static () => MissingWindow.SetStyle(WindowStyleFlags.None),
            static () => MissingWindow.SetPlacement(WindowPlacement.Create()),
            static () => MissingWindow.MoveTo(default),
            static () => MissingWindow.GetLinkedWindows(),
            static () => MissingWindow.IsDockedToLeftOf(CreateWindow()),
            static () => MissingWindow.IsDockedToRightOf(CreateWindow()),
            static () => CreateWindow().IsDockedToLeftOf(null),
            static () => CreateWindow().IsDockedToRightOf(null),
            static () => CreateWindow().IsDockedToLeftOf(CreateWindow(), null),
            static () => CreateWindow().IsDockedToRightOf(CreateWindow(), null),
        ];

        foreach (var call in calls)
        {
            await Assert.That(call).Throws<ArgumentNullException>();
        }

        await Assert.That(static async () => await MissingWindow.ToForegroundAsync()).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the extensions that use images and displays reject a missing window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImageExtensions_RejectMissingWindowAsync()
    {
        await Assert.That(static () => MissingWindow.GetRegion()).Throws<ArgumentNullException>();
        await Assert.That(static () => MissingWindow.GetVisibleLocation(out _)).Throws<ArgumentNullException>();
        await Assert.That(static () => MissingWindow.PrintWindow()).Throws<ArgumentNullException>();
        await Assert.That(static () => MissingWindow.PrintWindow(PrintWindowFlags.PW_CLIENTONLY)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the default operations report failure when there is no window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultOperations_ReportFailureForMissingWindowAsync()
    {
        var operations = new InteropWindowExtensions.InteropWindowOperations();
        var windowInfo = WindowInfo.Create();
        var placement = WindowPlacement.Create();

        await Assert.That(operations.GetWindowInfo(IntPtr.Zero, ref windowInfo)).IsFalse();
        await Assert.That(operations.TryGetExtendedFrameBounds(IntPtr.Zero, out _)).IsFalse();
        await Assert.That(operations.IsZoomed(IntPtr.Zero)).IsFalse();
        await Assert.That(operations.ShowWindow(IntPtr.Zero, ShowWindowCommands.Hide)).IsFalse();
        await Assert.That(operations.SetWindowPlacement(IntPtr.Zero, ref placement)).IsFalse();
    }

    /// <summary>Verifies the form extensions reject a missing form.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormExtensions_RejectMissingFormAsync()
    {
        Form form = null;

        await Assert.That(() => form.AsInteropWindow()).Throws<ArgumentNullException>();
        await Assert.That(() => form.ApplyPlacement(WindowPlacement.Create())).Throws<ArgumentNullException>();
        await Assert.That(() => form.RetrievePlacement()).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the WPF window extensions reject a missing window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowExtensions_RejectMissingWindowAsync()
    {
        System.Windows.Window window = null;

        await Assert.That(() => window.Handle).Throws<ArgumentNullException>();
        await Assert.That(() => window.AsInteropWindow()).Throws<ArgumentNullException>();
        await Assert.That(() => window.ApplyPlacement(WindowPlacement.Create())).Throws<ArgumentNullException>();
        await Assert.That(() => window.RetrievePlacement()).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a window without cached geometry.</summary>
    /// <returns>The window.</returns>
    private static InteropWindow CreateWindow() => new(WindowHandle) { Caption = nameof(InteropWindowStateTests), Classname = nameof(InteropWindowStateTests) };

    /// <summary>Checks whether a sequence of windows has a window with a handle.</summary>
    /// <param name="windows">The windows to search.</param>
    /// <param name="windowHandle">The handle to find.</param>
    /// <returns><see langword="true" /> when the window was found.</returns>
    private static bool ContainsHandle(IEnumerable<IInteropWindow> windows, IntPtr windowHandle)
    {
        foreach (var window in windows)
        {
            if (window.Handle == windowHandle)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates native window information.</summary>
    /// <param name="bounds">The window and client bounds.</param>
    /// <param name="style">The window style.</param>
    /// <returns>The window information.</returns>
    private static WindowInfo CreateInfo(NativeRect bounds, WindowStyleFlags style)
    {
        const int styleOffset = 36;
        var info = WindowInfo.Create();
        info.Bounds = bounds;
        info.ClientBounds = bounds;
        var nativeInfo = Marshal.AllocHGlobal(Marshal.SizeOf<WindowInfo>());
        try
        {
            Marshal.StructureToPtr(info, nativeInfo, false);
            Marshal.WriteInt32(nativeInfo, styleOffset, unchecked((int)(uint)style));
            return Marshal.PtrToStructure<WindowInfo>(nativeInfo);
        }
        finally
        {
            Marshal.FreeHGlobal(nativeInfo);
        }
    }

    /// <summary>Reports no children.</summary>
    private sealed class ChildlessOperations : WindowsEnumerator.WindowsEnumeratorOperations
    {
        /// <inheritdoc />
        internal override bool EnumChildWindows(IntPtr parentWindowHandle, Func<IntPtr, bool> callback) => true;
    }

    /// <summary>Reports a direct child and its own child.</summary>
    private sealed class DescendantOperations : WindowsEnumerator.WindowsEnumeratorOperations
    {
        /// <inheritdoc />
        internal override bool EnumChildWindows(IntPtr parentWindowHandle, Func<IntPtr, bool> callback) => callback(ParentHandle) && callback(OtherParentHandle);
    }

    /// <summary>Answers window queries from test data.</summary>
    private sealed class StubInteropOperations : InteropWindowExtensions.InteropWindowOperations
    {
        /// <summary>Gets the window information by handle.</summary>
        internal Dictionary<IntPtr, WindowInfo> Infos { get; } = [];

        /// <summary>Gets the parent handles by child handle.</summary>
        internal Dictionary<IntPtr, IntPtr> Parents { get; } = [];

        /// <summary>Gets the scroll bars that have a range.</summary>
        internal List<ScrollBarTypes> ScrollableBars { get; } = [];

        /// <summary>Gets the requested show commands.</summary>
        internal List<ShowWindowCommands> ShowCommands { get; } = [];

        /// <summary>Gets or sets the visible frame, or null when composition is disabled.</summary>
        internal NativeRect? FrameBounds { get; set; }

        /// <summary>Gets or sets a value indicating whether the window is maximized.</summary>
        internal bool Zoomed { get; set; }

        /// <inheritdoc />
        internal override bool GetWindowInfo(IntPtr windowHandle, ref WindowInfo windowInfo)
        {
            if (!Infos.TryGetValue(windowHandle, out var info))
            {
                return false;
            }

            windowInfo = info;
            return true;
        }

        /// <inheritdoc />
        internal override bool TryGetExtendedFrameBounds(IntPtr windowHandle, out NativeRect bounds)
        {
            bounds = FrameBounds.GetValueOrDefault();
            return FrameBounds.HasValue;
        }

        /// <inheritdoc />
        internal override bool IsZoomed(IntPtr windowHandle) => Zoomed;

        /// <inheritdoc />
        internal override IntPtr GetParent(IntPtr windowHandle) => Parents.TryGetValue(windowHandle, out var parent) ? parent : IntPtr.Zero;

        /// <inheritdoc />
        internal override bool ShowWindow(IntPtr windowHandle, ShowWindowCommands command)
        {
            ShowCommands.Add(command);
            return true;
        }

        /// <summary>Fails as Windows does for a window that does not exist.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <param name="deviceContext">The target device context.</param>
        /// <param name="flags">The copy flags.</param>
        /// <returns><see langword="false" />.</returns>
        internal override bool PrintWindow(IntPtr windowHandle, IntPtr deviceContext, PrintWindowFlags flags)
        {
            var windowInfo = WindowInfo.Create();
            return base.GetWindowInfo(IntPtr.Zero, ref windowInfo);
        }

        /// <inheritdoc />
        internal override bool SetWindowPlacement(IntPtr windowHandle, ref WindowPlacement placement) => true;

        /// <inheritdoc />
        internal override bool GetScrollInfo(IntPtr windowHandle, ScrollBarTypes scrollBarType, ref ScrollInfo scrollInfo)
        {
            const int maximumOffset = 12;
            const int pageSizeOffset = 16;
            if (!ScrollableBars.Contains(scrollBarType))
            {
                return false;
            }

            var nativeInfo = Marshal.AllocHGlobal(Marshal.SizeOf<ScrollInfo>());
            try
            {
                Marshal.StructureToPtr(scrollInfo, nativeInfo, false);
                Marshal.WriteInt32(nativeInfo, maximumOffset, Hundred);
                Marshal.WriteInt32(nativeInfo, pageSizeOffset, Ten);
                scrollInfo = Marshal.PtrToStructure<ScrollInfo>(nativeInfo);
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(nativeInfo);
            }
        }
    }
}
