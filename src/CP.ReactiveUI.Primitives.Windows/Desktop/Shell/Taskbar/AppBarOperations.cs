// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>The native operations of an app bar, which tests replace.</summary>
/// <param name="Send">Sends a message about an app bar, and returns whether the taskbar accepted it and the bounds that it returned.</param>
/// <param name="GetDisplay">Gets the bounds of the display of a window, or null when there is none.</param>
/// <param name="IsTopmost">Gets whether a window is above all windows that are not topmost.</param>
/// <param name="Move">Moves and resizes a window.</param>
/// <param name="SetOrder">Changes the place of a window in the order of the windows.</param>
/// <param name="AllowMessage">Allows a window to receive a message from a process that is not elevated.</param>
internal sealed record AppBarOperations(
    Func<AppBarMessages, AppBarData, (bool IsAccepted, NativeRect Bounds)> Send,
    Func<IntPtr, NativeRect?> GetDisplay,
    Func<IntPtr, bool> IsTopmost,
    Action<IntPtr, NativeRect> Move,
    Action<IntPtr, int> SetOrder,
    Func<IntPtr, uint, bool> AllowMessage)
{
    /// <summary>Gets the operations that call Windows.</summary>
    internal static AppBarOperations Native { get; } = new(
        AppBarNative.Send,
        AppBarNative.GetDisplay,
        AppBarNative.IsTopmost,
        AppBarNative.Move,
        AppBarNative.SetOrder,
        TaskbarCreatedMessage.Allow);
}
