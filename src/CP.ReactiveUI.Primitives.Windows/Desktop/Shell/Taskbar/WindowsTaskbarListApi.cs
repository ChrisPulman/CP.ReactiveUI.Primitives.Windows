// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Calls <c>ITaskbarList3</c> in a single-threaded apartment. Each call uses an own COM object, because the taskbar keeps the values
/// and an object for a longer time would tie the caller to one thread.
/// </summary>
internal sealed unsafe class WindowsTaskbarListApi : ITaskbarListApi
{
    /// <summary>The class identifier of the taskbar object.</summary>
    private static readonly Guid TaskbarListClass = new("56FDF344-FD6D-11D0-958A-006097C9A090");

    /// <summary>Uses the taskbar object.</summary>
    /// <param name="list">The taskbar object.</param>
    /// <returns>The native status.</returns>
    internal delegate HRESULT TaskbarListCall(ITaskbarList3* list);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllowMessage(IntPtr windowHandle, uint message) => TaskbarCreatedMessage.Allow(windowHandle, message);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetProgress(IntPtr windowHandle, TaskbarProgressState state, ulong completed, ulong total) =>
        Invoke(TaskbarListClass, list => SetProgress(list, (HWND)windowHandle, state, completed, total));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetOverlayIcon(IntPtr windowHandle, IntPtr iconHandle, string description) => Invoke(TaskbarListClass, list =>
    {
        // A string ends with a null character, which the native function needs. The span avoids a check for a null string.
        fixed (char* text = description.AsSpan())
        {
            return list->SetOverlayIcon((HWND)windowHandle, (HICON)iconHandle, text);
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AddThumbnailButtons(IntPtr windowHandle, THUMBBUTTON[] buttons) =>
        Invoke(TaskbarListClass, list => list->ThumbBarAddButtons((HWND)windowHandle, buttons));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool UpdateThumbnailButtons(IntPtr windowHandle, THUMBBUTTON[] buttons) =>
        Invoke(TaskbarListClass, list => list->ThumbBarUpdateButtons((HWND)windowHandle, buttons));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetThumbnailToolTip(IntPtr windowHandle, string? toolTip) => Invoke(TaskbarListClass, list =>
    {
        fixed (char* text = toolTip)
        {
            return list->SetThumbnailTooltip((HWND)windowHandle, text);
        }
    });

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetThumbnailClip(IntPtr windowHandle, NativeRect? clip) => Invoke(TaskbarListClass, list =>
    {
        var bounds = clip.GetValueOrDefault();
        RECT rectangle = new(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        return list->SetThumbnailClip((HWND)windowHandle, clip.HasValue ? &rectangle : null);
    });

    /// <summary>Sends the value and the state. The value comes first, because it ends the state without a value.</summary>
    /// <param name="list">The taskbar object.</param>
    /// <param name="window">The window.</param>
    /// <param name="state">The state. TBPFLAG has zero for no progress, and one bit for each other state.</param>
    /// <param name="completed">The completed part.</param>
    /// <param name="total">The value of <paramref name="completed"/> at the end.</param>
    /// <returns>The native status of the state.</returns>
    internal static HRESULT SetProgress(ITaskbarList3* list, HWND window, TaskbarProgressState state, ulong completed, ulong total)
    {
        _ = list->SetProgressValue(window, completed, total);
        return list->SetProgressState(window, (TBPFLAG)((1 << (int)state) >> 1));
    }

    /// <summary>Creates the taskbar object, uses it, and releases it.</summary>
    /// <param name="classId">The class to create. A test passes one that does not exist.</param>
    /// <param name="call">Uses the taskbar object.</param>
    /// <returns><see langword="true"/> when Windows created the object and accepted the call.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Invoke(Guid classId, TaskbarListCall call) => ComApartment.Run(ApartmentState.STA, () =>
    {
        if (PInvoke.CoCreateInstance<ITaskbarList3>(classId, null, CLSCTX.CLSCTX_INPROC_SERVER, out var list).Failed)
        {
            return false;
        }

        try
        {
            _ = list->HrInit();
            return call(list).Succeeded;
        }
        finally
        {
            _ = list->Release();
        }
    });
}
