// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using DisplaySubscriptionSlot = global::ReactiveUI.Primitives.Disposables.AssignmentSlot;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display;
#endif
/// <summary>Provides current display topology snapshots and change notifications.</summary>
public static class DisplayTopology
{
    /// <summary>Creates the shared display-change message stream.</summary>
    private static Func<IObservable<WindowMessage>> _windowMessages = SharedMessageWindow.ObserveWindowMessages;

    /// <summary>Retrieves the current display snapshot.</summary>
    private static Func<IReadOnlyList<DisplayInfo>> _snapshotProvider = User32Api.EnumDisplays;

    /// <summary>Gets the bounds of the complete virtual desktop.</summary>
    public static NativeRect ScreenBounds => CalculateScreenBounds(GetSnapshot());

    /// <summary>Gets a fresh snapshot of all displays known to Windows.</summary>
    /// <returns>The current display snapshot.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<DisplayInfo> GetSnapshot() => _snapshotProvider();

    /// <summary>Gets each active source-to-target connection, preserving mirrored targets.</summary>
    /// <returns>The active paths with device names and exact refresh rates.</returns>
    /// <exception cref="System.ComponentModel.Win32Exception">Windows could not retrieve a complete topology.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<DisplayPath> GetPaths() => WindowsDisplayPaths.GetPaths();

    /// <summary>Observes display topology, beginning with the current snapshot.</summary>
    /// <returns>A stream containing the current and subsequent display snapshots.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<DisplayInfo>> ObserveChanges() =>
        ObserveChangesCore(_windowMessages(), _snapshotProvider);

    /// <summary>Gets the bounds of the display that contains the specified point.</summary>
    /// <param name="point">The virtual-desktop point.</param>
    /// <returns>
    /// The bounds of the display that contains the point, or of the primary display when no display contains it. The rectangle is empty
    /// when there is no display.
    /// </returns>
    public static NativeRect GetBounds(NativePoint point)
    {
        DisplayInfo candidate = null;
        foreach (var display in GetSnapshot())
        {
            if (display.IsPrimary && candidate is null)
            {
                candidate = display;
            }

            if (display.Bounds.Contains(point))
            {
                return display.Bounds;
            }
        }

        return candidate?.Bounds ?? NativeRect.Empty;
    }

    /// <summary>Calculates virtual-desktop bounds for a display snapshot.</summary>
    /// <param name="displays">The display snapshot.</param>
    /// <returns>The virtual-desktop bounds.</returns>
    internal static NativeRect CalculateScreenBounds(IReadOnlyList<DisplayInfo> displays)
    {
        if (displays.Count == 0)
        {
            return NativeRect.Empty;
        }

        var left = displays[0].Bounds.Left;
        var top = displays[0].Bounds.Top;
        var right = displays[0].Bounds.Right;
        var bottom = displays[0].Bounds.Bottom;
        checked
        {
            for (var index = 1; index < displays.Count; index++)
            {
                var bounds = displays[index].Bounds;
                left = Math.Min(left, bounds.Left);
                top = Math.Min(top, bounds.Top);
                right = Math.Max(right, bounds.Right);
                bottom = Math.Max(bottom, bounds.Bottom);
            }

            return new(left, top, right - left, bottom - top);
        }
    }

    /// <summary>Creates a topology stream from deterministic message and snapshot sources.</summary>
    /// <param name="windowMessages">The source window messages.</param>
    /// <param name="snapshotProvider">The display snapshot provider.</param>
    /// <returns>A stream containing the current and subsequent display snapshots.</returns>
    internal static IObservable<IReadOnlyList<DisplayInfo>> ObserveChangesCore(
        IObservable<WindowMessage> windowMessages,
        Func<IReadOnlyList<DisplayInfo>> snapshotProvider)
    {
        Throw.IfNull(windowMessages);
        Throw.IfNull(snapshotProvider);
        return ReactiveSignal.Create<IReadOnlyList<DisplayInfo>>(observer =>
        {
            var subscription = new TopologyObserver(observer, snapshotProvider);
            try
            {
                subscription.Assign(windowMessages.Subscribe(subscription));
            }
            catch
            {
                subscription.Dispose();
                throw;
            }

            subscription.Capture();
            return subscription;
        });
    }

    /// <summary>Exchanges topology sources for deterministic tests.</summary>
    /// <param name="windowMessages">The replacement message-source factory.</param>
    /// <param name="snapshotProvider">The replacement snapshot provider.</param>
    /// <returns>A scope that restores the original sources.</returns>
    internal static IDisposable ExchangeSources(
        Func<IObservable<WindowMessage>> windowMessages,
        Func<IReadOnlyList<DisplayInfo>> snapshotProvider)
    {
        Throw.IfNull(windowMessages);
        Throw.IfNull(snapshotProvider);
        var previousWindowMessages = _windowMessages;
        var previousSnapshotProvider = _snapshotProvider;
        _windowMessages = windowMessages;
        _snapshotProvider = snapshotProvider;
        return Scope.Create(
            Tuple.Create(previousWindowMessages, previousSnapshotProvider),
            static previous => (_windowMessages, _snapshotProvider) = (previous.Item1, previous.Item2));
    }

    /// <summary>Owns serialized topology messages and terminates their subscription when snapshot retrieval fails.</summary>
    /// <param name="observer">The snapshot observer.</param>
    /// <param name="snapshotProvider">The current snapshot query.</param>
    private sealed class TopologyObserver(IObserver<IReadOnlyList<DisplayInfo>> observer, Func<IReadOnlyList<DisplayInfo>> snapshotProvider) : IObserver<WindowMessage>, IDisposable
    {
        /// <summary>Owns source disposal, including assignments after synchronous termination.</summary>
        private readonly DisplaySubscriptionSlot _upstream = new();

        /// <summary>Assigns ownership after attaching the message source.</summary>
        /// <param name="subscription">The source subscription.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void Assign(IDisposable subscription) => _upstream.Create(subscription);

        /// <summary>Reads and publishes a snapshot while the source remains attached. An exception of the observer ends the subscription.</summary>
        public void Capture()
        {
            if (_upstream.IsDisposed)
            {
                return;
            }

            IReadOnlyList<DisplayInfo> snapshot;
            try
            {
                snapshot = snapshotProvider();
            }
            catch (Exception error)
            {
                OnError(error);
                return;
            }

            if (!_upstream.IsDisposed && !GuardedDelivery.TryNext(observer, snapshot))
            {
                Dispose();
            }
        }

        /// <summary>Captures a new snapshot for a topology change message.</summary>
        /// <param name="value">The source window message.</param>
        public void OnNext(WindowMessage value)
        {
            if (value.Msg == WindowsMessages.WM_DISPLAYCHANGE)
            {
                Capture();
            }
        }

        /// <summary>Releases message ownership and reports a source or snapshot failure. An exception of the error handler is logged.</summary>
        /// <param name="error">The failure.</param>
        public void OnError(Exception error)
        {
            if (_upstream.IsDisposed)
            {
                return;
            }

            Dispose();
            GuardedDelivery.Error(observer, error);
        }

        /// <summary>Releases message ownership and completes snapshot observation.</summary>
        public void OnCompleted()
        {
            if (_upstream.IsDisposed)
            {
                return;
            }

            Dispose();
            observer.OnCompleted();
        }

        /// <summary>Releases the source subscription once.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _upstream.Dispose();
    }
}
