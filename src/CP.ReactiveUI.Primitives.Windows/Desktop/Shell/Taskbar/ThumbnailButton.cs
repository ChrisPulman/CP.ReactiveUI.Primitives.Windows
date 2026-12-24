// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Describes a button below the thumbnail that Windows shows for a taskbar button. Pass it to <see cref="TaskbarButton.SetThumbnailButtons"/>.</summary>
[DebuggerDisplay("{ToolTip}, enabled: {IsEnabled}, hidden: {IsHidden}")]
public sealed class ThumbnailButton
{
    /// <summary>The number of characters of a tooltip that Windows can show.</summary>
    public static readonly int MaximumToolTipLength = 259;

    /// <summary>Initializes a new instance of the <see cref="ThumbnailButton"/> class.</summary>
    /// <param name="icon">The icon. <see cref="TaskbarButton.SetThumbnailButtons"/> copies it, so it must stay open only until then.</param>
    /// <param name="toolTip">The tooltip, which screen readers read too. Only the first 259 characters are kept.</param>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> or <paramref name="toolTip"/> is <see langword="null"/>.</exception>
    public ThumbnailButton(SafeIconHandle icon, string toolTip)
    {
        Throw.IfNull(icon, nameof(icon));
        Throw.IfNull(toolTip, nameof(toolTip));
        Icon = icon;
        ToolTip = Cut(toolTip);
    }

    /// <summary>Gets the icon.</summary>
    public SafeIconHandle Icon { get; }

    /// <summary>Gets the tooltip.</summary>
    public string ToolTip { get; }

    /// <summary>Gets a value indicating whether the user can click the button. The initial value is <see langword="true"/>.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Gets a value indicating whether the button is hidden.</summary>
    public bool IsHidden { get; init; }

    /// <summary>Gets a value indicating whether a click closes the thumbnail.</summary>
    public bool ClosesThumbnail { get; init; }

    /// <summary>Gets a value indicating whether Windows draws only the icon, without a border.</summary>
    public bool HasNoBackground { get; init; }

    /// <summary>Cuts a tooltip that is too long, but never between the two halves of a character.</summary>
    /// <param name="toolTip">The tooltip.</param>
    /// <returns>The text that fits.</returns>
    private static string Cut(string toolTip)
    {
        if (toolTip.Length <= MaximumToolTipLength)
        {
            return toolTip;
        }

        var length = char.IsHighSurrogate(toolTip[MaximumToolTipLength - 1]) ? MaximumToolTipLength - 1 : MaximumToolTipLength;
        return SpanText.Create(toolTip.AsSpan(0, length));
    }
}
