// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using Windows.Win32;

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface;

/// <summary>Composes the native operations used by testable User32 wrappers.</summary>
internal sealed class User32Operations
{
    /// <summary>Stores the longest wait for the answer of a window in milliseconds.</summary>
    private const uint MessageTimeoutMilliseconds = 1_000U;

    /// <summary>Stores the pointer size for a 64-bit process.</summary>
    private const int WindowsX64PointerSize = 8;

    /// <summary>Initializes a new instance of the <see cref="User32Operations"/> class.</summary>
    internal User32Operations()
    {
        GetPhysicalCursorPos = User32Api.NativeMethods.GetPhysicalCursorPos;
        GetCursorPosition = InvokeGetCursorPos;
        GetMonitorInfo = User32Api.NativeMethods.GetMonitorInfo;
        OpenInputDesktop = User32Api.NativeMethods.OpenInputDesktop;
        SetThreadDesktop = User32Api.NativeMethods.SetThreadDesktop;
        GetThreadDesktop = User32Api.NativeMethods.GetThreadDesktop;
        GetCurrentThreadId = Kernel32Api.GetCurrentThreadId;
        CloseDesktop = User32Api.NativeMethods.CloseDesktop;
        GetClassLong = User32Api.NativeMethods.GetClassLong;
        GetClassLongPtr = User32Api.NativeMethods.GetClassLongPtr;
        GetWindowLong = User32Api.NativeMethods.GetWindowLong;
        GetWindowLongPtr = User32Api.NativeMethods.GetWindowLongPtr;
        SetWindowLong = User32Api.NativeMethods.SetWindowLong;
        SetWindowLongPtr = User32Api.NativeMethods.SetWindowLongPtr;
        GetWindowTextLength = User32Api.NativeMethods.GetWindowTextLength;
        GetWindowText = InvokeGetWindowText;
        GetWindowTitle = InvokeGetWindowTitle;
        SendMessage = User32Api.NativeMethods.SendMessage;
        TrySendMessage = InvokeSendMessageTimeout;
        SetFocus = User32Api.NativeMethods.SetFocus;
        GetFocus = User32Api.NativeMethods.GetFocus;
        SetCapture = User32Api.NativeMethods.SetCapture;
        GetCapture = User32Api.NativeMethods.GetCapture;
        ReleaseCapture = User32Api.NativeMethods.ReleaseCapture;
        SystemParametersInfoBuffer = InvokeSystemParametersInfoBuffer;
        LockWorkStation = User32Api.NativeMethods.LockWorkStation;
        Is64BitProcess = static () => IntPtr.Size == WindowsX64PointerSize;
    }

    /// <summary>Gets the physical cursor-position operation.</summary>
    internal GetPhysicalCursorPosOperation GetPhysicalCursorPos { get; init; }

    /// <summary>Gets the fallback cursor-position operation.</summary>
    internal Func<NativePoint> GetCursorPosition { get; init; }

    /// <summary>Gets the monitor-information operation.</summary>
    internal GetMonitorInfoOperation GetMonitorInfo { get; init; }

    /// <summary>Gets the input-desktop opening operation.</summary>
    internal Func<uint, bool, DesktopAccessRight, IntPtr> OpenInputDesktop { get; init; }

    /// <summary>Gets the thread-desktop assignment operation.</summary>
    internal Func<IntPtr, bool> SetThreadDesktop { get; init; }

    /// <summary>Gets the operation which returns the desktop of a thread.</summary>
    internal Func<int, IntPtr> GetThreadDesktop { get; init; }

    /// <summary>Gets the operation which returns the native identifier of the calling thread.</summary>
    internal Func<int> GetCurrentThreadId { get; init; }

    /// <summary>Gets the input-desktop closing operation.</summary>
    internal Func<IntPtr, bool> CloseDesktop { get; init; }

    /// <summary>Gets the 32-bit class-long operation.</summary>
    internal Func<IntPtr, ClassLongIndex, IntPtr> GetClassLong { get; init; }

    /// <summary>Gets the pointer-sized class-long operation.</summary>
    internal Func<IntPtr, ClassLongIndex, IntPtr> GetClassLongPtr { get; init; }

    /// <summary>Gets the 32-bit window-long operation.</summary>
    internal Func<IntPtr, WindowLongIndex, IntPtr> GetWindowLong { get; init; }

    /// <summary>Gets the pointer-sized window-long operation.</summary>
    internal Func<IntPtr, WindowLongIndex, IntPtr> GetWindowLongPtr { get; init; }

    /// <summary>Gets the 32-bit window-long setter.</summary>
    internal Func<IntPtr, WindowLongIndex, int, int> SetWindowLong { get; init; }

    /// <summary>Gets the pointer-sized window-long setter.</summary>
    internal Func<IntPtr, WindowLongIndex, IntPtr, IntPtr> SetWindowLongPtr { get; init; }

    /// <summary>Gets the operation which returns the caption length of a window.</summary>
    internal Func<IntPtr, int> GetWindowTextLength { get; init; }

    /// <summary>Gets the operation which copies the caption of a window to a buffer with a capacity.</summary>
    internal Func<IntPtr, IntPtr, int, int> GetWindowText { get; init; }

    /// <summary>Gets the operation which copies the title of a window to a buffer with a capacity, without a message to the window.</summary>
    internal Func<IntPtr, IntPtr, int, int> GetWindowTitle { get; init; }

    /// <summary>Gets the message-sending operation, which waits until the window answers. Setting it also sets <see cref="TrySendMessage"/>.</summary>
    internal Func<IntPtr, WindowsMessages, IntPtr, IntPtr, IntPtr> SendMessage
    {
        get;
        init
        {
            field = value;
            TrySendMessage = (IntPtr windowHandle, WindowsMessages message, IntPtr wordParameter, IntPtr longParameter, out IntPtr result) =>
            {
                result = value(windowHandle, message, wordParameter, longParameter);
                return true;
            };
        }
    }

    /// <summary>Gets the message-sending operation, which stops waiting for a window that does not answer.</summary>
    internal TrySendMessageOperation TrySendMessage { get; init; }

    /// <summary>Gets the focus operation.</summary>
    internal Func<IntPtr, IntPtr> SetFocus { get; init; }

    /// <summary>Gets the operation which returns the focus window.</summary>
    internal Func<IntPtr> GetFocus { get; init; }

    /// <summary>Gets the capture operation.</summary>
    internal Func<IntPtr, IntPtr> SetCapture { get; init; }

    /// <summary>Gets the operation which returns the capture window.</summary>
    internal Func<IntPtr> GetCapture { get; init; }

    /// <summary>Gets the release-capture operation.</summary>
    internal Func<bool> ReleaseCapture { get; init; }

    /// <summary>Gets the system-parameters buffer operation.</summary>
    internal SystemParametersInfoBufferOperation SystemParametersInfoBuffer { get; init; }

    /// <summary>Gets the workstation-lock operation.</summary>
    internal Func<bool> LockWorkStation { get; init; }

    /// <summary>Gets the process pointer-width predicate.</summary>
    internal Func<bool> Is64BitProcess { get; init; }

    /// <summary>Invokes the native cursor-position operation.</summary>
    /// <returns>The cursor position, or the origin when it is not available.</returns>
    private static NativePoint InvokeGetCursorPos()
    {
        _ = User32Api.NativeMethods.GetCursorPos(out var cursorPosition);
        return cursorPosition;
    }

    /// <summary>Invokes the native window-caption operation.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="text">The mutable UTF-16 buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>The number of copied characters.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe int InvokeGetWindowText(IntPtr windowHandle, IntPtr text, int capacity) =>
        User32Api.NativeMethods.GetWindowText(windowHandle, (char*)text, capacity);

    /// <summary>Invokes the native window-title operation. Windows itself uses it for GetWindowText with a window of another process.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="text">The mutable UTF-16 buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>The number of copied characters.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe int InvokeGetWindowTitle(IntPtr windowHandle, IntPtr text, int capacity) =>
        PInvoke.InternalGetWindowText(new(windowHandle), (char*)text, capacity);

    /// <summary>Invokes the native message-sending operation with a time limit. The caller answers messages of other threads while it waits.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="message">The window message.</param>
    /// <param name="wordParameter">The message word parameter.</param>
    /// <param name="longParameter">The message long parameter.</param>
    /// <param name="result">The answer of the window, or zero when it does not answer.</param>
    /// <returns>True when the window answered.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool InvokeSendMessageTimeout(
        IntPtr windowHandle,
        WindowsMessages message,
        IntPtr wordParameter,
        IntPtr longParameter,
        out IntPtr result) =>
        User32Api.NativeMethods.SendMessageTimeout(
            windowHandle,
            unchecked((uint)message),
            wordParameter,
            longParameter,
            SendMessageTimeoutFlags.AbortIfHung | SendMessageTimeoutFlags.ErrorOnExit,
            MessageTimeoutMilliseconds,
            out result);

    /// <summary>Invokes the native system-parameters buffer operation.</summary>
    /// <param name="action">The system parameter action.</param>
    /// <param name="parameterValue">The parameter value.</param>
    /// <param name="value">The mutable UTF-16 buffer.</param>
    /// <param name="behavior">The update behavior.</param>
    /// <returns>True when the operation succeeded.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe bool InvokeSystemParametersInfoBuffer(
        SystemParametersInfoActions action,
        uint parameterValue,
        IntPtr value,
        SystemParametersInfoBehaviors behavior) =>
        User32Api.NativeMethods.SystemParametersInfo(action, parameterValue, (char*)value, behavior);
}
