// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>A taskbar and a shared message window for the tests of notification icons. It records every call of an icon.</summary>
internal sealed class FakeTaskbar : IDisposable
{
    /// <summary>The handle of the shared window.</summary>
    internal const int WindowHandle = 0x2468;

    /// <summary>The recorded name of NIM_ADD.</summary>
    internal const string Add = nameof(Add);

    /// <summary>The recorded name of NIM_MODIFY.</summary>
    internal const string Modify = nameof(Modify);

    /// <summary>The recorded name of NIM_DELETE.</summary>
    internal const string Delete = nameof(Delete);

    /// <summary>The recorded name of NIM_SETFOCUS.</summary>
    internal const string SetFocus = nameof(SetFocus);

    /// <summary>The recorded name of NIM_SETVERSION.</summary>
    internal const string SetVersion = nameof(SetVersion);

    /// <summary>The recorded name of a changed message filter.</summary>
    internal const string Allow = nameof(Allow);

    /// <summary>The recorded name of a menu.</summary>
    internal const string Menu = nameof(Menu);

    /// <summary>The names of the NIM operations by their number.</summary>
    private static readonly string[] Names = [Add, Modify, Delete, SetFocus, SetVersion];

    /// <summary>The actions that wait for another thread.</summary>
    private readonly Queue<Action> _queued = new();

    /// <summary>Restores the shared window.</summary>
    private readonly IDisposable _scope;

    /// <summary>Initializes a new instance of the <see cref="FakeTaskbar"/> class, with a window that exists already.</summary>
    internal FakeTaskbar()
        : this(WindowHandle)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FakeTaskbar"/> class.</summary>
    /// <param name="windowHandle">The handle of the shared window at the first subscription.</param>
    internal FakeTaskbar(int windowHandle)
    {
        Handles = new(windowHandle);
        _scope = SharedMessageWindow.OverrideStreamsForTesting(Messages, Handles, windowHandle);
    }

    /// <summary>Gets the messages of the shared window.</summary>
    internal ManualObservable<WindowMessage> Messages { get; } = new();

    /// <summary>Gets the handles of the shared window.</summary>
    internal BehaviorSignal<nint> Handles { get; }

    /// <summary>Gets the names of the calls in their order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the requests of the calls that have one, in their order.</summary>
    internal List<NotificationIconRequest> Requests { get; } = [];

    /// <summary>Gets the message numbers that the window may receive from processes that are not elevated.</summary>
    internal List<uint> AllowedMessages { get; } = [];

    /// <summary>Gets the names of the operations that the taskbar refuses.</summary>
    internal HashSet<string> Refused { get; } = [];

    /// <summary>Gets or sets the answer for the position of the icon.</summary>
    internal (int Status, NativeRect Bounds) Bounds { get; set; }

    /// <summary>Gets or sets a method that gets the name of each operation while the icon calls the taskbar.</summary>
    internal Action<string>? Notified { get; set; }

    /// <summary>Gets the lines and the position of the menus that were opened.</summary>
    internal List<(IReadOnlyList<(MENU_ITEM_FLAGS Flags, string Text)> Lines, NativePoint Position)> Menus { get; } = [];

    /// <summary>Gets or sets the choice of the user in a menu, which is the one-based number of a line or zero.</summary>
    internal Func<int> Choose { get; set; } = static () => Zero;

    /// <summary>Gets or sets a value indicating whether the user presses the ESC key.</summary>
    internal bool IsEscapePressed { get; set; }

    /// <summary>Gets the windows and the numbers of the messages that the icons posted.</summary>
    internal List<(IntPtr Window, WindowsMessages Message)> PostedMessages { get; } = [];

    /// <summary>Gets the last request.</summary>
    internal NotificationIconRequest Last => Requests[Requests.Count - One];

    /// <inheritdoc />
    public void Dispose()
    {
        _scope.Dispose();
        Handles.Dispose();
        Messages.Dispose();
    }

    /// <summary>Creates a handle of an icon.</summary>
    /// <returns>The handle.</returns>
    internal static SafeIconHandle CreateHandle()
    {
        using var bitmap = new Bitmap(Sixteen, Sixteen);
        return new(bitmap);
    }

    /// <summary>Creates an icon that uses this taskbar.</summary>
    /// <param name="id">The number of the icon.</param>
    /// <returns>The icon.</returns>
    internal NotificationIcon CreateIcon(uint id)
    {
        using var icon = CreateHandle();
        return new(icon, Guid.Empty, id, CreateOperations());
    }

    /// <summary>Creates the operations for an icon.</summary>
    /// <returns>The operations, which use this taskbar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal NotificationIconOperations CreateOperations() => new(
        Notify,
        GetBounds,
        AllowMessage,
        PostMessage,
        ShowMenu,
        () => IsEscapePressed,
        _queued.Enqueue);

    /// <summary>Runs the actions that the icons queued for another thread.</summary>
    internal void RunQueued()
    {
        while (_queued.Count > Zero)
        {
            _queued.Dequeue()();
        }
    }

    /// <summary>Sends the message of a new taskbar. The icons queue their answer.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void CreateTaskbar() => Messages.OnNext(new(WindowHandle, (WindowsMessages)TaskbarCreatedMessage.GetIdentifier(), Zero, Zero));

    /// <summary>Sends an action of the user to the last icon that called the taskbar.</summary>
    /// <param name="action">The action.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Send(WindowsMessages action) => Send(action, (int)Last.Id, Zero);

    /// <summary>Sends an action of the user.</summary>
    /// <param name="action">The action.</param>
    /// <param name="id">The number of the icon.</param>
    /// <param name="wordParam">The position.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Send(WindowsMessages action, int id, int wordParam) => Messages.OnNext(new(
        WindowHandle,
        (WindowsMessages)Last.CallbackMessage,
        wordParam,
        unchecked((id << Sixteen) | (int)action)));

    /// <summary>Records a request.</summary>
    /// <param name="operation">The NIM operation.</param>
    /// <param name="request">The values.</param>
    /// <returns>Whether the taskbar accepts the request.</returns>
    private bool Notify(uint operation, NotificationIconRequest request)
    {
        var name = Names[operation];
        Calls.Add(name);
        Requests.Add(request);
        Notified?.Invoke(name);
        return !Refused.Contains(name);
    }

    /// <summary>Gets the position.</summary>
    /// <param name="request">The values that identify the icon.</param>
    /// <returns>The answer.</returns>
    private (int Status, NativeRect Bounds) GetBounds(NotificationIconRequest request)
    {
        Requests.Add(request);
        return Bounds;
    }

    /// <summary>Records a change of the message filter.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <returns><see langword="true"/> for the shared window.</returns>
    private bool AllowMessage(IntPtr window, uint message)
    {
        Calls.Add(Allow);
        AllowedMessages.Add(message);
        return window == (IntPtr)WindowHandle;
    }

    /// <summary>Records a menu and answers like the user.</summary>
    /// <param name="window">The window.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="alignment">The side of the menu at the position.</param>
    /// <param name="position">The position.</param>
    /// <returns>The choice.</returns>
    private int ShowMenu(IntPtr window, IReadOnlyList<(MENU_ITEM_FLAGS Flags, string Text)> lines, uint alignment, NativePoint position)
    {
        Calls.Add(Menu);
        Menus.Add((lines, position));
        return Choose();
    }

    /// <summary>Remembers a posted message.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void PostMessage(IntPtr window, uint message) => PostedMessages.Add((window, (WindowsMessages)message));
}
