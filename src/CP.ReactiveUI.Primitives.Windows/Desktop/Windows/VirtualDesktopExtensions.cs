// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Interop.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif

/// <summary>Relates windows to the virtual desktops of Windows 10 and later.</summary>
public static class VirtualDesktopExtensions
{
    /// <summary>The class identifier of the virtual desktop manager.</summary>
    private static readonly Guid VirtualDesktopManagerClass = new("AA509086-5CA9-4C25-8F95-589D3C07B48A");

    /// <summary>Creates a COM object.</summary>
    private static Func<Guid, object> _createInstance = ComObjects.CreateInstance;

    /// <summary>The operation that asks the virtual desktop manager about one window.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="manager">The virtual desktop manager.</param>
    /// <param name="value">The result.</param>
    /// <returns>The native HRESULT.</returns>
    private delegate int DesktopQuery<T>(IVirtualDesktopManager manager, out T value);

    /// <summary>Provides virtual desktop members for a top-level window.</summary>
    /// <param name="window">The window.</param>
    extension(IInteropWindow window)
    {
        /// <summary>Determines whether the window is on the virtual desktop that the user sees.</summary>
        /// <param name="isOnCurrentDesktop">The result, which is <see langword="true" /> on a Windows version without virtual desktops.</param>
        /// <returns><see langword="true" /> when the result is known; <see langword="false" /> for a window that has no virtual desktop.</returns>
        public bool TryIsOnCurrentVirtualDesktop(out bool isOnCurrentDesktop)
        {
            Throw.IfNull(window);
            if (!WindowsVersion.IsWindows10OrLater)
            {
                isOnCurrentDesktop = true;
                return true;
            }

            return TryQuery((IVirtualDesktopManager manager, out bool value) => manager.IsWindowOnCurrentVirtualDesktop(window.Handle, out value), out isOnCurrentDesktop);
        }

        /// <summary>Gets the virtual desktop of the window. Use it to open a second window next to this one.</summary>
        /// <param name="desktopId">The identifier of the virtual desktop.</param>
        /// <returns><see langword="true" /> when the window is on a virtual desktop.</returns>
        public bool TryGetVirtualDesktopId(out Guid desktopId)
        {
            Throw.IfNull(window);
            return TryQuery((IVirtualDesktopManager manager, out Guid value) => manager.GetWindowDesktopId(window.Handle, out value), out desktopId)
                && desktopId != Guid.Empty;
        }

        /// <summary>Moves a window of this process to a virtual desktop, normally to that of another window of the app.</summary>
        /// <param name="desktopId">The identifier from <see cref="TryGetVirtualDesktopId" />.</param>
        /// <returns><see langword="true" /> when the window was moved; <see langword="false" /> for a window of another process.</returns>
        public bool TryMoveToVirtualDesktop(Guid desktopId)
        {
            Throw.IfNull(window);
            return TryQuery(
                (IVirtualDesktopManager manager, out bool value) =>
                {
                    value = true;
                    return manager.MoveWindowToDesktop(window.Handle, ref desktopId);
                },
                out bool _);
        }

        /// <summary>
        /// Observes whether Windows cloaks the window, which happens when the user goes to another virtual desktop. Subscribe and dispose on one thread
        /// with a running message pump.
        /// </summary>
        /// <returns>Changed values without an initial one. <see langword="true" /> means that the user cannot see the window.</returns>
        public IObservable<bool> ObserveCloakedChanges()
        {
            Throw.IfNull(window);
            return window.ObserveCloakedChanges(WinEventHook.ObserveWinEvents(WinEvents.EVENT_OBJECT_CLOAKED, WinEvents.EVENT_OBJECT_UNCLOAKED));
        }

        /// <summary>Converts cloak events of the window.</summary>
        /// <param name="events">The cloak events of all windows.</param>
        /// <returns>Whether the window is cloaked after each change.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IObservable<bool> ObserveCloakedChanges(IObservable<WinEventInfo> events) =>
            window.ObserveEvents(events).Select(static info => info.WinEvent == WinEvents.EVENT_OBJECT_CLOAKED).DistinctUntilChanged();
    }

    /// <summary>Replaces COM activation for a test.</summary>
    /// <param name="createInstance">The replacement.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideActivationForTesting(Func<Guid, object> createInstance) =>
        Scope.Create(Interlocked.Exchange(ref _createInstance, createInstance), static previous => Volatile.Write(ref _createInstance, previous));

    /// <summary>Asks the virtual desktop manager. The object is created for every call, because one that is kept stops working when Explorer restarts.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="query">The question.</param>
    /// <param name="value">The result.</param>
    /// <returns><see langword="true" /> when the manager answered.</returns>
    private static bool TryQuery<T>(DesktopQuery<T> query, out T value)
        where T : struct
    {
        value = default;
        if (!WindowsVersion.IsWindows10OrLater)
        {
            return false;
        }

        try
        {
            using var manager = DisposableCom.Create((IVirtualDesktopManager)Volatile.Read(ref _createInstance)(VirtualDesktopManagerClass));
            if (query(manager.ComObject, out value) >= 0)
            {
                return true;
            }

            value = default;
            return false;
        }
        catch
        {
            value = default;
            return false;
        }
    }
}
