// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Describes one line of the menu of a notification icon.</summary>
[DebuggerDisplay("{Text}, enabled: {IsEnabled}, checked: {IsChecked}")]
public sealed class NotificationMenuItem
{
    /// <summary>Initializes a new instance of the <see cref="NotificationMenuItem"/> class.</summary>
    /// <param name="text">The text. An ampersand marks the access key, and two ampersands show one.</param>
    /// <exception cref="ArgumentNullException">The text is null.</exception>
    /// <exception cref="ArgumentException">The text is empty.</exception>
    public NotificationMenuItem(string text)
    {
        Throw.IfNullOrEmpty(text, nameof(text));
        Text = text;
    }

    /// <summary>Initializes a new instance of the <see cref="NotificationMenuItem"/> class for a separator.</summary>
    private NotificationMenuItem() => Text = string.Empty;

    /// <summary>Gets a line that separates groups of items. It can be used more than once.</summary>
    public static NotificationMenuItem Separator { get; } = new();

    /// <summary>Gets the text, which is empty for a separator.</summary>
    public string Text { get; }

    /// <summary>Gets or sets a value indicating whether the user can choose the item. The initial value is <see langword="true"/>.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the item has a check mark.</summary>
    public bool IsChecked { get; set; }
}
