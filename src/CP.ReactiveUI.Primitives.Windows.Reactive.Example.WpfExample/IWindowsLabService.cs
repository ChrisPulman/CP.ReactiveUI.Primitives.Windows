// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Abstracts the Windows-specific edge so the view model remains independent of WPF controls and native types.</summary>
internal interface IWindowsLabService
{
    /// <summary>Observes selected messages of the laboratory window.</summary>
    /// <returns>The event stream.</returns>
    IObservable<LabEvent> ObserveLocalWindowEvents();

    /// <summary>Observes DPI changes of the laboratory window.</summary>
    /// <returns>The event stream.</returns>
    IObservable<LabEvent> ObserveDpiChanges();

    /// <summary>Observes display topology changes.</summary>
    /// <returns>The event stream.</returns>
    IObservable<LabEvent> ObserveDisplayChanges();

    /// <summary>Observes global window lifecycle and title events.</summary>
    /// <returns>The event stream.</returns>
    IObservable<LabEvent> ObserveWindowEvents();

    /// <summary>Observes global key presses.</summary>
    /// <returns>The event stream.</returns>
    IObservable<LabEvent> ObserveKeyboardEvents();

    /// <summary>Observes sampled global mouse events.</summary>
    /// <returns>The event stream.</returns>
    IObservable<LabEvent> ObserveMouseEvents();

    /// <summary>Creates a guard that is active while subscribed.</summary>
    /// <param name="mode">The interaction to block.</param>
    /// <returns>The guard stream.</returns>
    IObservable<Unit> CreateWindowGuard(WindowGuardMode mode);

    /// <summary>Reads the window, display and foreground metrics.</summary>
    /// <returns>The metrics.</returns>
    EnvironmentSnapshot GetEnvironment();

    /// <summary>Lists top-level windows. Call on the UI thread; inspection runs in the background.</summary>
    /// <returns>The window snapshots.</returns>
    Task<IReadOnlyList<WindowSnapshot>> DiscoverWindowsAsync();

    /// <summary>Gets the foreground window.</summary>
    /// <returns>The snapshot, or null when there is none.</returns>
    WindowSnapshot GetForegroundWindow();

    /// <summary>Captures the current cursor image.</summary>
    /// <returns>The cursor snapshot.</returns>
    CursorSnapshot CaptureCursor();

    /// <summary>Remembers the placement of the laboratory window.</summary>
    void SavePlacement();

    /// <summary>Applies the remembered placement.</summary>
    /// <returns>Whether a placement was restored.</returns>
    bool RestorePlacement();

    /// <summary>Centers the laboratory window in the work area.</summary>
    void CenterWindow();

    /// <summary>Requests foreground for a window.</summary>
    /// <param name="window">The window, or null to do nothing.</param>
    /// <returns>A task that completes when the request has been made.</returns>
    Task BringToForegroundAsync(WindowSnapshot window);
}
