// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using TUnit.Assertions.Enums;
using Windows.Win32.UI.WindowsAndMessaging;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the menu of a notification icon with a fake taskbar.</summary>
public sealed class NotificationMenuTests
{
    /// <summary>The number of the icon.</summary>
    private const int Id = 5;

    /// <summary>The text of a menu item.</summary>
    private const string Text = "&Open";

    /// <summary>Verifies the initial values of an item, its changes and the separator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NotificationMenuItem_Properties_CanChangeAsync()
    {
        NotificationMenuItem item = new(Text);
        await Assert.That(item.Text).IsEqualTo(Text);
        await Assert.That(item.IsEnabled).IsTrue();
        await Assert.That(item.IsChecked).IsFalse();

        item.IsEnabled = false;
        item.IsChecked = true;
        await Assert.That(item.IsEnabled).IsFalse();
        await Assert.That(item.IsChecked).IsTrue();
        await Assert.That(NotificationMenuItem.Separator.Text).IsEmpty();
        await Assert.That(static () => new NotificationMenuItem(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new NotificationMenuItem(string.Empty)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Verifies the native flags of each kind of line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToLines_Items_HaveNativeFlagsAsync()
    {
        var lines = NotificationMenuConverter.ToLines(
        [
            new(Text),
            NotificationMenuItem.Separator,
            new(Text) { IsEnabled = false },
            new(Text) { IsChecked = true },
        ]);

        await Assert.That(lines).IsEquivalentTo(
            [
                (MENU_ITEM_FLAGS.MF_STRING, Text),
                (MENU_ITEM_FLAGS.MF_SEPARATOR, string.Empty),
                (MENU_ITEM_FLAGS.MF_GRAYED, Text),
                (MENU_ITEM_FLAGS.MF_CHECKED, Text),
            ],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies both sides of the menu that the user can choose.</summary>
    /// <param name="menuDropAlignment">The value of SM_MENUDROPALIGNMENT.</param>
    /// <param name="expected">The value of TPM_LEFTALIGN or TPM_RIGHTALIGN in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0x00U)]
    [Arguments(1, 0x08U)]
    public async Task GetAlignment_Setting_SelectsSideAsync(int menuDropAlignment, uint expected) =>
        await Assert.That(NotificationMenuConverter.GetAlignment(menuDropAlignment)).IsEqualTo(expected);

    /// <summary>Verifies the chosen item is reported, and a change in the request is visible in the menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContextMenu_Choice_IsReportedAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        NotificationMenuItem open = new(Text);
        NotificationMenuItem exit = new("E&xit");
        var selections = new CoreInteropCoverageTests.RecordingObserver<NotificationMenuItem>();
        using var requests = icon.ObserveContextMenuRequests().Subscribe(_ => open.IsChecked = !open.IsChecked);
        using var subscription = icon.ObserveMenuSelections().Subscribe(selections);
        icon.SetMenu([open, NotificationMenuItem.Separator, exit]);

        taskbar.Choose = static () => Three;
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU, Id, (Two << Sixteen) | Ten);
        taskbar.Choose = static () => One;
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);

        await Assert.That(selections.Values).IsEquivalentTo([exit, open], CollectionOrdering.Matching);
        await Assert.That(taskbar.Menus.Count).IsEqualTo(Two);
        await Assert.That(taskbar.Menus[Zero].Position).IsEqualTo(new(Ten, Two));
        await Assert.That(taskbar.Menus[Zero].Lines.Count).IsEqualTo(Three);
        await Assert.That(taskbar.Menus[Zero].Lines[Zero].Flags).IsEqualTo(MENU_ITEM_FLAGS.MF_CHECKED);
        await Assert.That(taskbar.Menus[One].Lines[Zero].Flags).IsEqualTo(MENU_ITEM_FLAGS.MF_STRING);
        await Assert.That(taskbar.Calls).DoesNotContain(FakeTaskbar.SetFocus);
    }

    /// <summary>
    /// Verifies the taskbar gets the focus back when the user closes the menu with ESC. After a click on another window, that window keeps
    /// the focus.
    /// </summary>
    /// <param name="isEscapePressed">Whether the user presses ESC.</param>
    /// <param name="expected">The last call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, FakeTaskbar.SetFocus)]
    [Arguments(false, FakeTaskbar.Menu)]
    public async Task ContextMenu_NoChoice_ReturnsFocusAfterEscapeAsync(bool isEscapePressed, string expected)
    {
        using var taskbar = new FakeTaskbar { IsEscapePressed = isEscapePressed };
        using var icon = CreateShownIcon(taskbar);
        var selections = new CoreInteropCoverageTests.RecordingObserver<NotificationMenuItem>();
        using var subscription = icon.ObserveMenuSelections().Subscribe(selections);
        icon.SetMenu([new(Text)]);

        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        await Assert.That(taskbar.Calls[taskbar.Calls.Count - One]).IsEqualTo(FakeTaskbar.Menu);

        taskbar.RunQueued();
        await Assert.That(taskbar.Calls[taskbar.Calls.Count - One]).IsEqualTo(expected);
        await Assert.That(selections.Values).IsEmpty();
        await Assert.That(taskbar.PostedMessages).IsEmpty();
    }

    /// <summary>Verifies an icon that was hidden after its menu was closed does not move the focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContextMenu_HiddenAfterEscape_KeepsFocusAsync()
    {
        using var taskbar = new FakeTaskbar { IsEscapePressed = true };
        using var icon = CreateShownIcon(taskbar);
        icon.SetMenu([new(Text)]);

        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        icon.Hide();
        taskbar.RunQueued();

        await Assert.That(taskbar.Calls).DoesNotContain(FakeTaskbar.SetFocus);
    }

    /// <summary>Verifies a request that arrives while the menu is open does not open a second one, and the next one opens it again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContextMenu_OpenMenu_IsNotOpenedTwiceAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        var requests = new CoreInteropCoverageTests.RecordingObserver<NotificationIconEvent>();
        using var subscription = icon.ObserveContextMenuRequests().Subscribe(requests);
        icon.SetMenu([new(Text)]);
        taskbar.Choose = () =>
        {
            if (requests.Values.Count == One)
            {
                taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
            }

            return Zero;
        };

        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        await Assert.That(requests.Values.Count).IsEqualTo(Two);
        await Assert.That(taskbar.Menus.Count).IsEqualTo(One);

        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        await Assert.That(taskbar.Menus.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies there is no menu without items, for other actions, and after an observer hid the icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContextMenu_WithoutMenu_OpensNothingAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);

        icon.SetMenu([new(Text)]);
        taskbar.Send(WindowsMessages.NIN_SELECT);

        icon.SetMenu([]);
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);

        icon.SetMenu([new(Text)]);
        using var subscription = icon.ObserveContextMenuRequests().Subscribe(_ => icon.Hide());
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);

        await Assert.That(taskbar.Menus).IsEmpty();
        await Assert.That(taskbar.PostedMessages).IsEmpty();
    }

    /// <summary>Verifies the icon can be disposed by the choice, and while the menu is open. The open menu is then closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_OpenMenu_EndsIconAsync()
    {
        using var taskbar = new FakeTaskbar();
        var chosen = CreateShownIcon(taskbar);
        chosen.SetMenu([new(Text)]);
        var selections = new CoreInteropCoverageTests.RecordingObserver<NotificationMenuItem>();
        using var completion = chosen.ObserveMenuSelections().Subscribe(selections);
        using var subscription = chosen.ObserveMenuSelections().Subscribe(_ => chosen.Dispose());
        taskbar.Choose = static () => One;
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        await Assert.That(chosen.IsShown).IsFalse();
        await Assert.That(selections.Values.Count).IsEqualTo(One);
        await Assert.That(selections.Completed).IsTrue();
        await Assert.That(taskbar.PostedMessages).IsEmpty();

        var cancelled = CreateShownIcon(taskbar);
        cancelled.SetMenu([new(Text)]);
        taskbar.Choose = () =>
        {
            cancelled.Dispose();
            return Zero;
        };
        taskbar.IsEscapePressed = true;
        taskbar.Send(WindowsMessages.WM_CONTEXTMENU);
        taskbar.RunQueued();

        await Assert.That(taskbar.Menus.Count).IsEqualTo(Two);
        await Assert.That(taskbar.PostedMessages).IsEquivalentTo([((IntPtr)FakeTaskbar.WindowHandle, WindowsMessages.WM_CANCELMODE)]);
        await Assert.That(taskbar.Calls).DoesNotContain(FakeTaskbar.SetFocus);
    }

    /// <summary>Verifies the arguments of the menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetMenu_InvalidItems_ThrowAsync()
    {
        using var taskbar = new FakeTaskbar();
        var icon = taskbar.CreateIcon(Id);
        try
        {
            await Assert.That(() => icon.SetMenu(null!)).ThrowsExactly<ArgumentNullException>();
            await Assert.That(() => icon.SetMenu([new(Text), null!])).ThrowsExactly<ArgumentException>();
        }
        finally
        {
            icon.Dispose();
        }

        await Assert.That(() => icon.SetMenu([])).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Verifies an observer that throws loses only its own subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveMenuSelections_ThrowingObservers_EndAloneAsync()
    {
        using var taskbar = new FakeTaskbar();
        using var icon = CreateShownIcon(taskbar);
        icon.SetMenu([new(Text)]);
        taskbar.Choose = static () => One;

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(icon.ObserveMenuSelections(), () => taskbar.Send(WindowsMessages.WM_CONTEXTMENU));
    }

    /// <summary>Creates an icon that the taskbar shows.</summary>
    /// <param name="taskbar">The taskbar.</param>
    /// <returns>The icon.</returns>
    private static NotificationIcon CreateShownIcon(FakeTaskbar taskbar)
    {
        var icon = taskbar.CreateIcon(Id);
        icon.Show();
        taskbar.RunQueued();
        return icon;
    }
}
