// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Observes the window messages that Windows sends when the user changed a color, a theme or an accessibility setting.</summary>
internal static class AppearanceMessages
{
    /// <summary>The messages that report a changed setting.</summary>
    private static readonly WindowsMessages[] Identifiers =
    [
        WindowsMessages.WM_SETTINGCHANGE,
        WindowsMessages.WM_SYSCOLORCHANGE,
        WindowsMessages.WM_THEMECHANGED,
        WindowsMessages.WM_DWMCOLORIZATIONCOLORCHANGED,
    ];

    /// <summary>Observes the messages of the shared window, which also receives the messages above in an elevated process.</summary>
    /// <returns>All messages of the shared window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<WindowMessage> Observe() => Observe(TaskbarCreatedMessage.Allow);

    /// <summary>
    /// Observes the messages of the shared window. A window of an elevated process must be allowed to receive the messages from the Settings app, which
    /// is not elevated. Windows does not document which messages need this. A message that another program forged is harmless, because it only causes
    /// one more read.
    /// </summary>
    /// <param name="allow">Allows a window to receive a message from programs that are not elevated.</param>
    /// <returns>All messages of the shared window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<WindowMessage> Observe(Func<IntPtr, uint, bool> allow) => SharedMessageWindow.ObserveWindowMessages(
        windowHandle =>
        {
            foreach (var identifier in Identifiers)
            {
                _ = allow((IntPtr)windowHandle, (uint)identifier);
            }
        },
        static _ => { });
}
