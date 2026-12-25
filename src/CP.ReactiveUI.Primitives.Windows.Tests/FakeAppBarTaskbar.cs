// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Answers the native operations of an app bar like a taskbar at the bottom of a display.</summary>
internal sealed class FakeAppBarTaskbar
{
    /// <summary>The handle of the docked window.</summary>
    internal const int WindowHandle = 0x1357;

    /// <summary>The recorded name for a move of the window.</summary>
    internal const string Move = nameof(Move);

    /// <summary>The recorded name for a change of the order of the windows.</summary>
    internal const string SetOrder = nameof(SetOrder);

    /// <summary>The name of the message with which the taskbar notifies the app bars.</summary>
    private const string CallbackMessageName = "CP.ReactiveUI.Primitives.Windows.AppBar";

    /// <summary>The bounds of a display that is not the primary one.</summary>
    private static readonly NativeRect Display = new(-One, Twenty, NineHundred, ThreeHundred);

    /// <summary>Gets the names of the calls in their order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the bounds that the window was moved to.</summary>
    internal List<NativeRect> Moves { get; } = [];

    /// <summary>Gets the places in the order of the windows.</summary>
    internal List<int> Orders { get; } = [];

    /// <summary>Gets the messages that the window allows.</summary>
    internal List<uint> AllowedMessages { get; } = [];

    /// <summary>Gets the data of the last message.</summary>
    internal AppBarData LastData { get; private set; }

    /// <summary>Gets or sets a value indicating whether the taskbar accepts a new app bar.</summary>
    internal bool IsAccepting { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether there is a display.</summary>
    internal bool HasDisplay { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the window is topmost.</summary>
    internal bool IsTopmost { get; set; }

    /// <summary>Gets or sets the height of the taskbar at the bottom of the display.</summary>
    internal int TaskbarHeight { get; set; }

    /// <summary>Gets or sets the action that runs while a position is set.</summary>
    internal Action? DuringSetPosition { get; set; }

    /// <summary>Gets the number of the message with which the taskbar notifies the app bars.</summary>
    /// <returns>The number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint GetCallbackMessage() => WindowsMessage.RegisterWindowsMessage(CallbackMessageName);

    /// <summary>Creates a message for the docked window.</summary>
    /// <param name="message">The number of the message.</param>
    /// <param name="wordParam">The word parameter.</param>
    /// <param name="longParam">The long parameter.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static WindowMessageInfo CreateMessage(uint message, long wordParam, long longParam) =>
        WindowMessageInfo.Create(WindowHandle, (int)message, wordParam, longParam);

    /// <summary>Docks a window whose messages come from the test.</summary>
    /// <param name="messages">The messages.</param>
    /// <param name="edge">The screen edge.</param>
    /// <param name="thickness">The thickness.</param>
    /// <returns>The placements.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IObservable<AppBarPlacement> Dock(IObservable<WindowMessageInfo> messages, AppBarEdges edge, int thickness) =>
        AppBarExtensions.Dock(static () => (IntPtr)WindowHandle, () => messages, edge, thickness, CreateOperations());

    /// <summary>Counts the calls with a name.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The number of calls.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int Count(AppBarMessages message) => Calls.FindAll(call => call == message.ToString()).Count;

    /// <summary>Creates the operations for a window.</summary>
    /// <returns>The operations, which use this taskbar.</returns>
    private AppBarOperations CreateOperations() => new(
        Send,
        _ => HasDisplay ? Display : null,
        _ => IsTopmost,
        (_, bounds) =>
        {
            Calls.Add(Move);
            Moves.Add(bounds);
        },
        (_, place) =>
        {
            Calls.Add(SetOrder);
            Orders.Add(place);
        },
        (_, message) =>
        {
            AllowedMessages.Add(message);
            return true;
        });

    /// <summary>Records and answers a message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="data">The data.</param>
    /// <returns>The answer.</returns>
    private (bool IsAccepted, NativeRect Bounds) Send(AppBarMessages message, AppBarData data)
    {
        Calls.Add(message.ToString());
        LastData = data;
        if (message is AppBarMessages.SetPosition)
        {
            DuringSetPosition?.Invoke();
        }

        var free = data.Bounds;
        if (message is AppBarMessages.QueryPosition && free.Bottom > Display.Bottom - TaskbarHeight)
        {
            free = new(free.Left, free.Top, free.Width, Display.Bottom - TaskbarHeight - free.Top);
        }

        return (message is not AppBarMessages.New || IsAccepting, free);
    }
}
