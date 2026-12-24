// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>
/// Reads and observes the light or dark mode, the accent color, transparency and contrast themes. It needs no window, no message loop and
/// no particular apartment. It is of no use in a service, because the settings belong to the user who is signed in.
/// </summary>
public static class ThemeMonitor
{
    /// <summary>Reads the current settings.</summary>
    private static Func<ThemeSnapshot> _read = ReadCurrent;

    /// <summary>Reads the current settings.</summary>
    /// <returns>The current settings. A setting that Windows does not have gets the default of that Windows version.</returns>
    /// <exception cref="System.Security.SecurityException">The process must not read the settings in the registry.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThemeSnapshot GetSnapshot() => Volatile.Read(ref _read)();

    /// <summary>
    /// Observes the settings, beginning with the current ones. The first value arrives on the subscribing thread, later ones on the thread
    /// of the shared message window or, once at the start, on a thread pool thread. One action of the user can give several values,
    /// because Windows writes the settings one after the other.
    /// </summary>
    /// <returns>A stream of distinct settings. It does not complete, and it fails when Windows cannot create the shared message window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ThemeSnapshot> ObserveChanges() =>
        StateSignal.CreateFromMessages(AppearanceMessages.Observe(), IsChange, GetSnapshot, EqualityComparer<ThemeSnapshot>.Default);

    /// <summary>Determines whether the settings can differ after a message.</summary>
    /// <param name="message">The window message.</param>
    /// <returns><see langword="true" /> when the settings must be read again.</returns>
    internal static bool IsChange(WindowMessage message) =>
        message.Msg is WindowsMessages.WM_SETTINGCHANGE or WindowsMessages.WM_SYSCOLORCHANGE or WindowsMessages.WM_THEMECHANGED or WindowsMessages.WM_DWMCOLORIZATIONCOLORCHANGED;

    /// <summary>Replaces the read operation for a test.</summary>
    /// <param name="read">The replacement.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideReadForTesting(Func<ThemeSnapshot> read) =>
        Scope.Create(Interlocked.Exchange(ref _read, read), static previous => Volatile.Write(ref _read, previous));

    /// <summary>Reads the settings with the native functions.</summary>
    /// <returns>The current settings.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ThemeSnapshot ReadCurrent() => AppearanceReader.ReadTheme(new WindowsSystemSettingsApi(), new WindowsUserInterfaceSettingsApi());
}
