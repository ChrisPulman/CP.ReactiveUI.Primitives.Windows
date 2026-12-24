// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>Reads and observes the input languages and keyboard layouts of the user.</summary>
/// <remarks>This class needs neither a window nor a message loop. It needs a user session, so it is of no use in a service.</remarks>
public static class KeyboardLayouts
{
    /// <summary>The time between two checks.</summary>
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromMilliseconds(250D);

    /// <summary>The native operations.</summary>
    private static KeyboardLayoutOperations _operations =
        new(KeyboardLayoutNative.GetForegroundThread, KeyboardLayoutNative.GetLayout, KeyboardLayoutNative.GetInstalledLayouts);

    /// <summary>Gets the keyboard layouts that the user can choose from.</summary>
    /// <returns>The layouts, in the order of Windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<KeyboardLayout> GetInstalled() => Array.ConvertAll(_operations.GetInstalledLayouts(), static handle => new KeyboardLayout(handle));

    /// <summary>Gets the keyboard layout of the application that the user works with.</summary>
    /// <param name="layout">The layout, or the default value.</param>
    /// <returns>
    /// <see langword="true"/> when Windows reports a layout. It reports none when no window is in the foreground, and possibly for the window of
    /// a console.
    /// </returns>
    public static bool TryGetActive(out KeyboardLayout layout)
    {
        var threadId = _operations.GetForegroundThread();
        layout = new(threadId == 0U ? 0L : _operations.GetLayout(threadId));
        return layout.Handle != 0L;
    }

    /// <summary>Observes the keyboard layout of the application that the user works with, and checks it four times a second.</summary>
    /// <returns>A stream with the current layout and each change, on a thread pool thread. It never completes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<KeyboardLayout> ObserveActive() => ObserveActive(DefaultInterval);

    /// <summary>
    /// Observes the keyboard layout of the application that the user works with. A check without a result is no value, and the same layout after it
    /// is no change.
    /// </summary>
    /// <param name="interval">The time between two checks.</param>
    /// <returns>A stream with the current layout and each change, on a thread pool thread. It never completes.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The interval is shorter than one millisecond or too long for a timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<KeyboardLayout> ObserveActive(TimeSpan interval) =>
        SystemPolling.Observe(static () => new DelegateSampler<KeyboardLayout>(GetActiveOrDefault), interval)
            .Where(static layout => layout.Handle != 0L)
            .DistinctUntilChanged();

    /// <summary>Replaces the native operations for deterministic tests.</summary>
    /// <param name="operations">The replacement operations.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(KeyboardLayoutOperations operations)
    {
        Throw.IfNull(operations);
        var previous = _operations;
        _operations = operations;
        return Scope.Create(previous, static previousOperations => _operations = previousOperations);
    }

    /// <summary>Gets the active layout.</summary>
    /// <returns>The layout, or the default value.</returns>
    private static KeyboardLayout GetActiveOrDefault()
    {
        _ = TryGetActive(out var layout);
        return layout;
    }
}
