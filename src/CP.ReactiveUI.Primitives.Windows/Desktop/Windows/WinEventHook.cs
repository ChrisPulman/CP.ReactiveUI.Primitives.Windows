// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif
/// <summary>
///     The WinEventHook can register handlers to become important windows events
///     This makes it possible to know a.o. when a window is created, moved, updated and closed.
///     Make sure you have a message pump running (WinProc), otherwise the behavior is sporadic / none.
///     Windows removes a hook only on the thread that installed it. A subscription disposed on another thread stops
///     forwarding events at once and removes the hook through the synchronization context of the installing thread.
/// </summary>
#if NETFRAMEWORK
public static class WinEventHook
#else
public static partial class WinEventHook
#endif
{
    /// <summary>Keeps the callbacks of the installed hooks reachable, keyed by hook handle.</summary>
    private static readonly ConcurrentDictionary<IntPtr, WinEventDelegate> InstalledCallbacks = new();

    /// <summary>Composable native hook operations.</summary>
    private static WinEventHookOperations _operations = new();

    /// <summary>The delegate called by SetWinEventHook when an event occurs.</summary>
    /// <param name="eventHook">IntPtr with the eventhook that this call belongs to.</param>
    /// <param name="eventType">WinEvent.</param>
    /// <param name="windowHandle">IntPtr.</param>
    /// <param name="idObject">ObjectIdentifiers.</param>
    /// <param name="idChild">int.</param>
    /// <param name="eventThread">uint with EventThread.</param>
    /// <param name="eventTime">uint with EventTime.</param>
    internal delegate void WinEventDelegate(IntPtr eventHook, WinEvents eventType, IntPtr windowHandle, ObjectIdentifiers idObject, int idChild, uint eventThread, uint eventTime);

    /// <summary>Create a WinEventHook as observable.</summary>
    /// <param name="winEventStart">WinEvent "start" of which you are interested.</param>
    /// <returns>IObservable which processes WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWinEvents(WinEvents winEventStart) => ObserveWinEvents(winEventStart, winEventStart, 0, 0);

    /// <summary>Create a WinEventHook as observable.</summary>
    /// <param name="winEventStart">WinEvent "start" of which you are interested.</param>
    /// <param name="winEventEnd">WinEvent "end" of which you are interested.</param>
    /// <returns>IObservable which processes WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWinEvents(WinEvents winEventStart, WinEvents winEventEnd) => ObserveWinEvents(winEventStart, winEventEnd, 0, 0);

    /// <summary>Create a WinEventHook as observable.</summary>
    /// <param name="winEventStart">WinEvent "start" of which you are interested.</param>
    /// <param name="winEventEnd">WinEvent "end" of which you are interested.</param>
    /// <param name="process">Process identifier to monitor, or zero for all processes.</param>
    /// <returns>IObservable which processes WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWinEvents(WinEvents winEventStart, WinEvents winEventEnd, int process) => ObserveWinEvents(winEventStart, winEventEnd, process, 0);

    /// <summary>Create a WinEventHook as observable.</summary>
    /// <param name="winEventStart">WinEvent "start" of which you are interested.</param>
    /// <param name="winEventEnd">WinEvent "end" of which you are interested.</param>
    /// <param name="process">Process identifier to monitor, or zero for all processes.</param>
    /// <param name="thread">Thread identifier to monitor, or zero for all threads.</param>
    /// <returns>IObservable which processes WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWinEvents(WinEvents winEventStart, WinEvents winEventEnd, int process, int thread) =>
        ObserveWinEvents(winEventStart, winEventEnd, process, thread, WinEventHookFlags.None);

    /// <summary>Create a WinEventHook as observable.</summary>
    /// <param name="winEventStart">WinEvent "start" of which you are interested.</param>
    /// <param name="winEventEnd">WinEvent "end" of which you are interested.</param>
    /// <param name="process">Process identifier to monitor, or zero for all processes.</param>
    /// <param name="thread">Thread identifier to monitor, or zero for all threads.</param>
    /// <param name="hookFlags">
    ///     Selects the event sources to skip. Windows rejects <see cref="WinEventHookFlags.InContext" /> because the callback
    ///     is not in a native module, and the sequence then ends with an error.
    /// </param>
    /// <returns>IObservable which processes WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWinEvents(
        WinEvents winEventStart,
        WinEvents winEventEnd,
        int process,
        int thread,
        WinEventHookFlags hookFlags) => new RestartableShare<WinEventInfo>(ReactiveSignal.Create<WinEventInfo>(observer =>
        {
            HookSubscription subscription = new(observer, Volatile.Read(ref _operations));
            if (subscription.TryInstall(winEventStart, winEventEnd, process, thread, hookFlags))
            {
                return subscription;
            }

            observer.OnError(new Win32Exception(Marshal.GetLastWin32Error()));
            return Scope.Empty;
        }));

    /// <summary>Create an observable which only monitors title changes.</summary>
    /// <returns>IObservable with WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWindowTitleChanges() =>
        ObserveWindowObjects(ObserveWinEvents(WinEvents.EVENT_OBJECT_NAMECHANGE));

    /// <summary>Create an observable which only monitors created (open) and destroyed (closed) windows.</summary>
    /// <returns>IObservable with WinEventInfo.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WinEventInfo> ObserveWindowLifecycleEvents() =>
        ObserveWindowObjects(ObserveWinEvents(WinEvents.EVENT_OBJECT_CREATE, WinEvents.EVENT_OBJECT_DESTROY));

    /// <summary>
    /// Observes the window that the user works with, beginning with the current one. Subscribe and dispose on the same thread with a running
    /// message pump.
    /// </summary>
    /// <returns>The foreground windows. Moments without a foreground window are left out.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IInteropWindow> ObserveForegroundWindow() =>
        ObserveForegroundWindow(ObserveWinEvents(WinEvents.EVENT_SYSTEM_FOREGROUND), User32Api.GetForegroundWindow);

    /// <summary>Observes foreground windows of an event source.</summary>
    /// <param name="events">The foreground events. The current window follows after the subscription, so no change is lost.</param>
    /// <param name="getForegroundWindow">Gets the current foreground window.</param>
    /// <returns>The foreground windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<IInteropWindow> ObserveForegroundWindow(IObservable<WinEventInfo> events, Func<IntPtr> getForegroundWindow) =>
        ReactiveSignal.Create<IntPtr>(observer =>
            {
                var hasEnded = false;
                var subscription = events.Subscribe(
                    info => observer.OnNext(info.Window.Handle),
                    error =>
                    {
                        hasEnded = true;
                        observer.OnError(error);
                    },
                    observer.OnCompleted);
                if (hasEnded || GuardedDelivery.TryNext(observer, getForegroundWindow()))
                {
                    return subscription;
                }

                subscription.Dispose();
                return Scope.Empty;
            })
            .Where(static handle => handle != IntPtr.Zero)
            .DistinctUntilChanged()
            .Select(static handle => (IInteropWindow)InteropWindowFactory.CreateFor(handle));

    /// <summary>Filters a supplied event stream to window-object events.</summary>
    /// <param name="events">The source event stream.</param>
    /// <returns>The window-only event stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<WinEventInfo> ObserveWindowObjects(IObservable<WinEventInfo> events) => events.Where(IsWindowObject);

    /// <summary>Checks whether a WinEvent describes a window object.</summary>
    /// <param name="winEventInfo">WinEvent information to inspect.</param>
    /// <returns>true when the event object identifier is a window.</returns>
    internal static bool IsWindowObject(WinEventInfo winEventInfo) => winEventInfo.ObjectIdentifier == ObjectIdentifiers.Window;

    /// <summary>Checks whether the callback of a hook is still kept reachable.</summary>
    /// <param name="hookHandle">The event-hook handle.</param>
    /// <returns><see langword="true" /> until the hook is removed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsCallbackInstalled(IntPtr hookHandle) => InstalledCallbacks.ContainsKey(hookHandle);

    /// <summary>Replaces hook operations for a bounded deterministic test scope.</summary>
    /// <param name="operations">The operations to use while the returned scope is alive.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(WinEventHookOperations operations)
    {
        Throw.IfNull(operations);
        return Scope.Create(Interlocked.Exchange(ref _operations, operations), static previous => _ = Interlocked.Exchange(ref _operations, previous));
    }

    /// <summary>Native operations used by <see cref="WinEventHook"/>.</summary>
    internal class WinEventHookOperations
    {
        /// <summary>Installs an event hook.</summary>
        /// <param name="eventMin">The first event value.</param>
        /// <param name="eventMax">The last event value.</param>
        /// <param name="callback">The event callback.</param>
        /// <param name="processId">The process identifier.</param>
        /// <param name="threadId">The thread identifier.</param>
        /// <param name="hookFlags">The hook flags.</param>
        /// <returns>The event-hook handle, or zero when the hook was not installed.</returns>
        internal virtual IntPtr SetWinEventHook(WinEvents eventMin, WinEvents eventMax, WinEventDelegate callback, int processId, int threadId, WinEventHookFlags hookFlags) =>
            NativeMethods.SetWinEventHook(eventMin, eventMax, IntPtr.Zero, callback, processId, threadId, hookFlags);

        /// <summary>Removes an event hook.</summary>
        /// <param name="hookHandle">The event-hook handle.</param>
        /// <returns><see langword="true" /> when the hook was removed.</returns>
        internal virtual bool UnhookWinEvent(IntPtr hookHandle) => NativeMethods.UnhookWinEvent(hookHandle);
    }

    /// <summary>Contains native window-event entry points.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Unhooks a Windows event hook.</summary>
        /// <param name="winEventHookHandle">The event-hook handle.</param>
        /// <returns><see langword="true" /> when the hook was removed.</returns>
#if NETFRAMEWORK
        [DllImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnhookWinEvent(IntPtr winEventHookHandle);
#else
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool UnhookWinEvent(IntPtr winEventHookHandle);
#endif

        /// <summary>Installs a Windows event hook.</summary>
        /// <param name="eventMin">The first event value.</param>
        /// <param name="eventMax">The last event value.</param>
        /// <param name="eventProcedureModule">The event procedure module.</param>
        /// <param name="eventProcedure">The event callback.</param>
        /// <param name="processId">The process identifier.</param>
        /// <param name="threadId">The thread identifier.</param>
        /// <param name="winEventHookFlags">The hook flags.</param>
        /// <returns>The event-hook handle.</returns>
#if NETFRAMEWORK
        [DllImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr SetWinEventHook(
            WinEvents eventMin,
            WinEvents eventMax,
            IntPtr eventProcedureModule,
            WinEventDelegate eventProcedure,
            int processId,
            int threadId,
            WinEventHookFlags winEventHookFlags);
#else
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr SetWinEventHook(
            WinEvents eventMin,
            WinEvents eventMax,
            IntPtr eventProcedureModule,
            WinEventDelegate eventProcedure,
            int processId,
            int threadId,
            WinEventHookFlags winEventHookFlags);
#endif
    }

    /// <summary>Owns one installed event hook and forwards its events to an observer.</summary>
    /// <param name="observer">The observer that receives the events. It must not throw, because Windows calls it.</param>
    /// <param name="operations">The hook operations.</param>
    private sealed class HookSubscription(IObserver<WinEventInfo> observer, WinEventHookOperations operations) : IDisposable
    {
        /// <summary>The context that runs work on the installing thread; the thread pool when that thread has none.</summary>
        private readonly SynchronizationContext _context = SynchronizationContext.Current ?? new SynchronizationContext();

        /// <summary>The installing thread.</summary>
        private readonly int _threadId = Environment.CurrentManagedThreadId;

        /// <summary>The installed hook.</summary>
        private IntPtr _hookHandle;

        /// <summary>A value indicating whether event delivery has ended.</summary>
        private volatile bool _hasEnded;

        /// <summary>Ends event delivery and removes the hook on the installing thread. The shared stream calls it once.</summary>
        public void Dispose()
        {
            _hasEnded = true;
            if (Environment.CurrentManagedThreadId == _threadId)
            {
                Unhook();
                return;
            }

            _context.Post(static state => ((HookSubscription)state).Unhook(), this);
        }

        /// <summary>Installs the hook and keeps its callback reachable.</summary>
        /// <param name="eventMin">The first event value.</param>
        /// <param name="eventMax">The last event value.</param>
        /// <param name="processId">The process identifier.</param>
        /// <param name="threadId">The thread identifier.</param>
        /// <param name="hookFlags">The hook flags.</param>
        /// <returns><see langword="true" /> when the hook was installed.</returns>
        internal bool TryInstall(WinEvents eventMin, WinEvents eventMax, int processId, int threadId, WinEventHookFlags hookFlags)
        {
            WinEventDelegate callback = OnWinEvent;
            _hookHandle = operations.SetWinEventHook(eventMin, eventMax, callback, processId, threadId, hookFlags);
            if (_hookHandle == IntPtr.Zero)
            {
                return false;
            }

            InstalledCallbacks[_hookHandle] = callback;
            return true;
        }

        /// <summary>Forwards an event.</summary>
        /// <param name="eventHook">The hook that reports the event.</param>
        /// <param name="winEvent">The event.</param>
        /// <param name="windowHandle">The window that raised the event.</param>
        /// <param name="idObject">The object that raised the event.</param>
        /// <param name="idChild">The child element that raised the event.</param>
        /// <param name="eventThread">The thread that raised the event.</param>
        /// <param name="eventTime">The time of the event.</param>
        private void OnWinEvent(
            IntPtr eventHook,
            WinEvents winEvent,
            IntPtr windowHandle,
            ObjectIdentifiers idObject,
            int idChild,
            uint eventThread,
            uint eventTime)
        {
            if (_hasEnded)
            {
                return;
            }

            observer.OnNext(
                WinEventInfo.Create(
                    eventHook,
                    winEvent,
                    windowHandle,
                    idObject,
                    idChild,
                    eventThread,
                    eventTime));
        }

        /// <summary>Removes the hook and releases its callback. The callback stays reachable while Windows keeps the hook.</summary>
        private void Unhook()
        {
            if (operations.UnhookWinEvent(_hookHandle))
            {
                _ = InstalledCallbacks.TryRemove(_hookHandle, out _);
            }
        }
    }
}
