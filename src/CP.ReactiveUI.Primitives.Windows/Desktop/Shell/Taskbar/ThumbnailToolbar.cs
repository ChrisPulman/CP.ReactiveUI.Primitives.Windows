// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Owns the native description of the buttons below a thumbnail and the copies of their icons. It always has the largest number of
/// buttons and hides the unused ones, because Windows accepts the number and the order of the buttons only once.
/// </summary>
internal sealed class ThumbnailToolbar : IDisposable
{
    /// <summary>
    /// The identifier of the first button. Windows Forms gives its commands numbers from 0x100 on and looks only at the number, so this
    /// range is far away from them.
    /// </summary>
    private const uint FirstId = 0xA000;

    /// <summary>The notification code of <c>WM_COMMAND</c> for a click, which is <c>THBN_CLICKED</c>.</summary>
    private const long ClickedCode = 0x1800;

    /// <summary>The number of bits that hold the identifier in the parameter of <c>WM_COMMAND</c>.</summary>
    private const int IdentifierBits = 16;

    /// <summary>The bits of the identifier.</summary>
    private const long IdentifierMask = 0xFFFF;

    /// <summary>The copies of the icons. This object holds a reference to each one, because the native buttons contain the raw handles.</summary>
    private readonly List<SafeIconHandle> _icons = [];

    /// <summary>Gets the native buttons.</summary>
    internal THUMBBUTTON[] Buttons { get; } = new THUMBBUTTON[TaskbarButton.MaximumThumbnailButtons];

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var icon in _icons)
        {
            icon.DangerousRelease();
            icon.Dispose();
        }
    }

    /// <summary>Creates the native description.</summary>
    /// <param name="buttons">The buttons from left to right.</param>
    /// <returns>The description, which the caller disposes when Windows has a newer one.</returns>
    /// <exception cref="ArgumentException">There are too many buttons, or one is null.</exception>
    /// <exception cref="NativeWin32Exception">An icon is not valid.</exception>
    internal static ThumbnailToolbar Create(IReadOnlyList<ThumbnailButton> buttons)
    {
        if (buttons.Count > TaskbarButton.MaximumThumbnailButtons)
        {
            throw new ArgumentException($"A thumbnail has at most {TaskbarButton.MaximumThumbnailButtons} buttons.", nameof(buttons));
        }

        ThumbnailToolbar toolbar = new();
        try
        {
            toolbar.Fill(buttons);
            return toolbar;
        }
        catch
        {
            toolbar.Dispose();
            throw;
        }
    }

    /// <summary>Gets the position of the button that the user clicked.</summary>
    /// <param name="wordParameter">The parameter of <c>WM_COMMAND</c>.</param>
    /// <param name="position">Receives the position, which starts at zero.</param>
    /// <returns><see langword="true"/> when the message reports a click on a thumbnail button.</returns>
    internal static bool TryGetClickedPosition(long wordParameter, out int position)
    {
        position = (int)((wordParameter & IdentifierMask) - FirstId);
        return ((wordParameter >> IdentifierBits) & IdentifierMask) == ClickedCode && position >= 0 && position < TaskbarButton.MaximumThumbnailButtons;
    }

    /// <summary>Copies an icon, because the taskbar needs it again after a restart of Explorer.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="NativeWin32Exception">The icon is not valid.</exception>
    internal static SafeIconHandle CopyIcon(SafeIconHandle icon)
    {
        var copy = Icons.NativeIconMethods.CopyIcon(icon);
        return copy.IsInvalid ? throw new NativeWin32Exception(Marshal.GetLastWin32Error()) : copy;
    }

    /// <summary>Converts the properties of a button.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The native flags.</returns>
    private static THUMBBUTTONFLAGS GetFlags(ThumbnailButton button) =>
        (button.IsEnabled ? THUMBBUTTONFLAGS.THBF_ENABLED : THUMBBUTTONFLAGS.THBF_DISABLED)
        | (button.IsHidden ? THUMBBUTTONFLAGS.THBF_HIDDEN : 0)
        | (button.ClosesThumbnail ? THUMBBUTTONFLAGS.THBF_DISMISSONCLICK : 0)
        | (button.HasNoBackground ? THUMBBUTTONFLAGS.THBF_NOBACKGROUND : 0);

    /// <summary>Fills the native buttons.</summary>
    /// <param name="buttons">The buttons from left to right.</param>
    /// <exception cref="ArgumentException">A button is null.</exception>
    private void Fill(IReadOnlyList<ThumbnailButton> buttons)
    {
        for (var index = 0; index < Buttons.Length; index++)
        {
            ref var native = ref Buttons[index];
            native.iId = FirstId + (uint)index;
            native.dwMask = THUMBBUTTONMASK.THB_FLAGS;
            native.dwFlags = THUMBBUTTONFLAGS.THBF_HIDDEN;
            if (index >= buttons.Count)
            {
                continue;
            }

            var button = buttons[index] ?? throw new ArgumentException("A thumbnail button is null.", nameof(buttons));
            var icon = CopyIcon(button.Icon);
            var isReferenced = false;
            icon.DangerousAddRef(ref isReferenced);
            _icons.Add(icon);
            native.dwMask |= THUMBBUTTONMASK.THB_ICON | THUMBBUTTONMASK.THB_TOOLTIP;
            native.hIcon = icon.UseNativeHandle(static handle => (HICON)handle);
            native.szTip = button.ToolTip;
            native.dwFlags = GetFlags(button);
        }
    }
}
