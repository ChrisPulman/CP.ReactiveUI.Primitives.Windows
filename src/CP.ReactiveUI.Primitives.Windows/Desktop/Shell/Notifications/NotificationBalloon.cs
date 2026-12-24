// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Describes a balloon of a notification icon, which Windows 10 and later show as a banner.</summary>
[DebuggerDisplay("{Title}: {Text}")]
public sealed class NotificationBalloon
{
    /// <summary>The number of characters of a title that Windows can show. A longer title is cut.</summary>
    public static readonly int MaximumTitleLength = 63;

    /// <summary>The number of characters of a text that Windows can show. A longer text is cut.</summary>
    public static readonly int MaximumTextLength = 255;

    /// <summary>Initializes a new instance of the <see cref="NotificationBalloon"/> class.</summary>
    /// <param name="title">The title, which can be empty. Windows shows no icon in a balloon without a title.</param>
    /// <param name="text">The text. It is required, because an empty text removes the balloon.</param>
    /// <exception cref="ArgumentNullException">A value is null.</exception>
    /// <exception cref="ArgumentException">The text is empty.</exception>
    public NotificationBalloon(string title, string text)
    {
        Throw.IfNull(title, nameof(title));
        Throw.IfNullOrEmpty(text, nameof(text));
        Title = title;
        Text = text;
    }

    /// <summary>Gets the title.</summary>
    public string Title { get; }

    /// <summary>Gets the text.</summary>
    public string Text { get; }

    /// <summary>Gets the icon in the balloon.</summary>
    public NotificationBalloonIcon Icon { get; init; }

    /// <summary>Gets the icon for <see cref="NotificationBalloonIcon.Custom"/>. The notification icon copies it when it shows the balloon.</summary>
    public SafeIconHandle? CustomIcon { get; init; }

    /// <summary>
    /// Gets a value indicating whether Windows shows the large size of the icon. A custom icon then has the size SM_CXICON x SM_CYICON,
    /// and otherwise SM_CXSMICON x SM_CYSMICON.
    /// </summary>
    public bool IsLargeIcon { get; init; }

    /// <summary>Gets a value indicating whether Windows shows the balloon without a sound.</summary>
    public bool IsSilent { get; init; }

    /// <summary>Gets a value indicating whether the balloon is dropped when it cannot be shown immediately. Use it for information that is soon out of date.</summary>
    public bool IsRealTime { get; init; }

    /// <summary>
    /// Gets a value indicating whether Windows does not show the balloon during quiet time, which is the first hour after a user
    /// signed in for the first time or after an upgrade of Windows. The initial value is <see langword="true"/>.
    /// </summary>
    public bool RespectsQuietTime { get; init; } = true;
}
