// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records the calls to the taskbar functions of Windows as text.</summary>
internal sealed class FakeTaskbarListApi : ITaskbarListApi
{
    /// <summary>Gets or sets a value indicating whether Windows accepts the calls.</summary>
    internal bool IsAccepting { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether Windows accepts new thumbnail buttons.</summary>
    internal bool IsAcceptingNewButtons { get; set; } = true;

    /// <summary>Gets the calls in their order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the small icon of the last call.</summary>
    internal IntPtr OverlayIcon { get; private set; }

    /// <summary>Gets the thumbnail buttons of the last call.</summary>
    internal IReadOnlyList<THUMBBUTTON> Buttons { get; private set; } = [];

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AllowMessage(IntPtr windowHandle, uint message) =>
        Record($"{windowHandle} allow {(message == (uint)WindowsMessages.WM_COMMAND ? "command" : WindowsMessage.GetWindowsMessage(message))}");

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetProgress(IntPtr windowHandle, TaskbarProgressState state, ulong completed, ulong total) =>
        Record($"{windowHandle} progress {state} {completed}/{total}");

    /// <inheritdoc />
    public bool SetOverlayIcon(IntPtr windowHandle, IntPtr iconHandle, string description)
    {
        OverlayIcon = iconHandle;
        return Record($"{windowHandle} overlay {(iconHandle == IntPtr.Zero ? "none" : "icon")} '{description}'");
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AddThumbnailButtons(IntPtr windowHandle, THUMBBUTTON[] buttons) =>
        RecordButtons($"{windowHandle} add", buttons) && IsAcceptingNewButtons;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool UpdateThumbnailButtons(IntPtr windowHandle, THUMBBUTTON[] buttons) => RecordButtons($"{windowHandle} update", buttons);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetThumbnailToolTip(IntPtr windowHandle, string? toolTip) => Record($"{windowHandle} tooltip {toolTip ?? "none"}");

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetThumbnailClip(IntPtr windowHandle, NativeRect? clip) => Record($"{windowHandle} clip {(clip.HasValue ? clip.Value.Width : 0)}");

    /// <summary>Records thumbnail buttons, with the tooltip of each visible one.</summary>
    /// <param name="call">The window and the name of the call.</param>
    /// <param name="buttons">The buttons.</param>
    /// <returns>Whether Windows accepts the call.</returns>
    private bool RecordButtons(string call, THUMBBUTTON[] buttons)
    {
        Buttons = [.. buttons];
        var visible = Array.FindAll(buttons, static button => (button.dwFlags & THUMBBUTTONFLAGS.THBF_HIDDEN) == 0);
        return Record($"{call} {buttons.Length}: {string.Join(" ", Array.ConvertAll(visible, static button => button.szTip.ToString()))}");
    }

    /// <summary>Records a call.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Whether Windows accepts the call.</returns>
    private bool Record(string call)
    {
        Calls.Add(call);
        return IsAccepting;
    }
}
