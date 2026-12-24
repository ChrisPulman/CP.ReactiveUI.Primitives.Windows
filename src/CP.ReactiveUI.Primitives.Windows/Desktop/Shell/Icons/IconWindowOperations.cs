// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif
/// <summary>Composes window icon lookup operations.</summary>
internal sealed class IconWindowOperations
{
    /// <summary>The WM_GETICON parameter for the large icon.</summary>
    private static readonly IntPtr BigIconMessageParameter = new(1);

    /// <summary>The WM_GETICON parameter for the small icon.</summary>
    private static readonly IntPtr SmallIconMessageParameter = new(0);

    /// <summary>The WM_GETICON parameter for the secondary small icon.</summary>
    private static readonly IntPtr SmallIconSecondMessageParameter = new(2);

    /// <summary>Gets or initializes the window factory.</summary>
    internal required Func<IntPtr, IInteropWindow> CreateWindow { get; init; }

    /// <summary>Gets or initializes the class-long lookup operation.</summary>
    internal required Func<IntPtr, ClassLongIndex, IntPtr> GetClassLong { get; init; }

    /// <summary>Gets or initializes the process-by-id lookup operation.</summary>
    internal required Func<int, Process> GetProcessById { get; init; }

    /// <summary>Gets or initializes the process-id lookup operation.</summary>
    internal required Func<IInteropWindow, int> GetProcessId { get; init; }

    /// <summary>Gets or initializes the executable path lookup operation.</summary>
    internal required Func<int, string> GetProcessPath { get; init; }

    /// <summary>Gets or initializes the process-name lookup operation.</summary>
    internal required Func<string, Process[]> GetProcessesByName { get; init; }

    /// <summary>Gets or initializes the top-window lookup operation.</summary>
    internal required Func<IEnumerable<IInteropWindow>> GetTopWindows { get; init; }

    /// <summary>Gets or initializes the app-window predicate.</summary>
    internal required Func<IInteropWindow, bool> IsApp { get; init; }

    /// <summary>Gets or initializes the SendMessage operation.</summary>
    internal required TrySendIconMessage TrySendMessage { get; init; }

    /// <summary>Creates the native operations implementation.</summary>
    /// <returns>The native operations implementation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IconWindowOperations CreateNative() => new IconWindowOperations
    {
        CreateWindow = InteropWindowFactory.CreateFor,
        GetClassLong = User32Api.GetClassLongWrapper,
        GetProcessById = Process.GetProcessById,
        GetProcessId = static (window) => window.GetProcessId(),
        GetProcessPath = Kernel32Api.GetProcessPath,
        GetProcessesByName = Process.GetProcessesByName,
        GetTopWindows = InteropWindowQueryExtensions.GetTopWindows,
        IsApp = static (window) => window.IsApp(),
        TrySendMessage = User32Api.TrySendMessage,
    };

    /// <summary>Finds the best icon handle for a window.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="useLargeIcons">A value indicating whether large icons should be preferred.</param>
    /// <returns>The icon handle, or zero.</returns>
    internal IntPtr FindIconHandle(IntPtr windowHandle, bool useLargeIcons)
    {
        var iconHandle = useLargeIcons
            ? QueryIconHandle(windowHandle, BigIconMessageParameter, ClassLongIndex.IconHandle)
            : QueryIconHandle(windowHandle, SmallIconSecondMessageParameter, ClassLongIndex.SmallIconHandle);

        if (iconHandle == IntPtr.Zero)
        {
            iconHandle = QueryIconHandle(windowHandle, SmallIconMessageParameter, ClassLongIndex.SmallIconHandle);
        }

        if (iconHandle == IntPtr.Zero)
        {
            iconHandle = QueryIconHandle(windowHandle, BigIconMessageParameter, ClassLongIndex.IconHandle);
        }

        return iconHandle;
    }

    /// <summary>Gets an icon handle from a window, or from its window class when the window does not answer or has no icon.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="iconMessageParameter">The WM_GETICON parameter that selects the icon.</param>
    /// <param name="classIconIndex">The window-class value that holds the matching class icon.</param>
    /// <returns>The icon handle, or zero.</returns>
    private IntPtr QueryIconHandle(IntPtr windowHandle, IntPtr iconMessageParameter, ClassLongIndex classIconIndex) =>
        TrySendMessage(
            windowHandle,
            WindowsMessages.WM_GETICON,
            iconMessageParameter,
            out var iconHandle)
        && iconHandle != IntPtr.Zero
            ? iconHandle
            : GetClassLong(windowHandle, classIconIndex);
}
