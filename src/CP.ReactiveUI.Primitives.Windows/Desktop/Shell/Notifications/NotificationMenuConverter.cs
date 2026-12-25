// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Converts the menu of a notification icon to the values of the native functions.</summary>
internal static class NotificationMenuConverter
{
    /// <summary>TPM_RIGHTALIGN, which puts the right side of the menu at the position. TPM_LEFTALIGN is zero.</summary>
    private const uint RightAlignFlag = 0x08;

    /// <summary>Gets the native flags and the text of each line. They are read now, so a change of an item is visible the next time.</summary>
    /// <param name="items">The items from top to bottom.</param>
    /// <returns>The lines.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IReadOnlyList<(MENU_ITEM_FLAGS Flags, string Text)> ToLines(NotificationMenuItem[] items) =>
        Array.ConvertAll(items, static item => (GetFlags(item), item.Text));

    /// <summary>Gets the side of the menu that is at the position of the icon, which the user chooses for tablets.</summary>
    /// <param name="menuDropAlignment">The value of SM_MENUDROPALIGNMENT.</param>
    /// <returns>TPM_RIGHTALIGN or TPM_LEFTALIGN.</returns>
    internal static uint GetAlignment(int menuDropAlignment) => menuDropAlignment != 0 ? RightAlignFlag : 0;

    /// <summary>Gets the flags of one line.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The flags.</returns>
    private static MENU_ITEM_FLAGS GetFlags(NotificationMenuItem item) => item.Text.Length == 0
        ? MENU_ITEM_FLAGS.MF_SEPARATOR
        : MENU_ITEM_FLAGS.MF_STRING
          | (item.IsEnabled ? MENU_ITEM_FLAGS.MF_ENABLED : MENU_ITEM_FLAGS.MF_GRAYED)
          | (item.IsChecked ? MENU_ITEM_FLAGS.MF_CHECKED : MENU_ITEM_FLAGS.MF_UNCHECKED);
}
