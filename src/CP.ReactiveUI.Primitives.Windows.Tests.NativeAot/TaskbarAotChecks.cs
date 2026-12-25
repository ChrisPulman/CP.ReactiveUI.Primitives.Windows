// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features of the taskbar: progress, overlays, thumbnail buttons, jump lists and application identities.</summary>
internal static class TaskbarAotChecks
{
    /// <summary>The ID of the jump list and of the window. No application has it.</summary>
    private const string Identifier = "CP.ReactiveUI.Primitives.Windows.NativeAot";

    /// <summary>The first parameter of the message about a click on the second thumbnail button.</summary>
    private const long SecondButtonClick = 0x1800A001;

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Taskbar", ReadTaskbar),
        new("Taskbar button", static () => UseWindow(UseTaskbarButton)),
        new("Window identity", static () => UseWindow(ChangeIdentity)),
        new("Jump list", UpdateJumpList),
    ];

    /// <summary>Reads the taskbar and receives its state from the stream.</summary>
    /// <returns>The result.</returns>
    private static string ReadTaskbar()
    {
        using var received = new ManualResetEventSlim();
        using var subscription = TaskbarMonitor.ObserveChanges().Subscribe(_ => received.Set());
        Wait(received, "taskbar");
        var taskbar = TaskbarMonitor.GetSnapshot();
        return $"present: {taskbar.IsPresent}, edge: {taskbar.Edge}, hides: {taskbar.IsAutoHide}";
    }

    /// <summary>Runs a check with a real window.</summary>
    /// <param name="check">The check, which gets the window handle.</param>
    /// <returns>The result.</returns>
    private static string UseWindow(Func<IntPtr, string> check)
    {
        using var created = new ManualResetEventSlim();
        using var messages = SharedMessageWindow.ObserveWindowMessages(_ => created.Set(), static _ => { }).Subscribe(static _ => { });
        Wait(created, "window");
        return check((IntPtr)SharedMessageWindow.Handle);
    }

    /// <summary>Uses every function of the taskbar object. Windows refuses them for a window without a taskbar button. Then it receives a click.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <returns>The result.</returns>
    private static string UseTaskbarButton(IntPtr windowHandle)
    {
        var clicked = -1;
        using var messages = new Signal<WindowMessageInfo>();
        using var button = TaskbarButton.Create(windowHandle, messages);
        using var subscription = button.ObserveThumbnailButtonClicks().Subscribe(position => clicked = position);
        var isShown = button.SetProgress(TaskbarProgressState.Paused, 1);
        _ = button.ClearOverlayIcon();
        _ = button.SetThumbnailToolTip("Native AOT");
        _ = button.ClearThumbnailClip();
        _ = button.SetThumbnailButtons([]);
        messages.OnNext(WindowMessageInfo.Create(windowHandle, (int)WindowsMessages.WM_COMMAND, SecondButtonClick, 0));
        return $"progress: {isShown}, clicked button: {Expect("1", clicked.ToString())}";
    }

    /// <summary>Gives a window its own ID and removes it.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <returns>The result.</returns>
    private static string ChangeIdentity(IntPtr windowHandle)
    {
        string own;
        using (AppUserModelId.SetForWindow(windowHandle, new(Identifier) { PreventsPinning = true }))
        {
            own = Expect(Identifier, AppUserModelId.GetForWindow(windowHandle) ?? "none");
        }

        _ = Expect("none", AppUserModelId.GetForWindow(windowHandle) ?? "none");
        return $"window: {own}, process: {AppUserModelId.GetForProcess() ?? "none"}";
    }

    /// <summary>Creates a jump list and deletes it.</summary>
    /// <returns>The result.</returns>
    private static string UpdateJumpList()
    {
        JumpListContent content = new() { ApplicationId = Identifier, Documents = JumpListDocuments.Recent };
        content.Tasks.Add(new("New window", "/new"));
        content.Tasks.Add(JumpListItem.Separator);
        content.Tasks.Add(new("Compose", "/compose"));
        content.Categories.Add(new("Projects", [new("One", "/open one")]));
        try
        {
            var update = JumpList.Update(content);
            return $"categories: {update.AreCategoriesShown}, removed: {update.RemovedItems.Count}";
        }
        finally
        {
            JumpList.Delete(Identifier);
        }
    }
}
