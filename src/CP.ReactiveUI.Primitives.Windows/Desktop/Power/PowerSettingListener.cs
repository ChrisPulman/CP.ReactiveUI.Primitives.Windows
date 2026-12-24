// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

using global::Windows.Win32;

using PowerSubscriptionSlot = global::ReactiveUI.Primitives.Disposables.AssignmentSlot;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Observes documented power-setting broadcasts without polling.</summary>
public static class PowerSettingListener
{
    /// <summary>The AC/DC/short-term power source setting.</summary>
    public static readonly Guid PowerSourceSetting = new("5D3E9A59-E9D5-4B00-A6BD-FF34FF516548");

    /// <summary>The remaining battery percentage setting.</summary>
    public static readonly Guid BatteryPercentageSetting = new("A7AD8041-B45A-4CAE-87A3-EECBB468A9E1");

    /// <summary>The battery saver status setting, delivered on systems supporting this setting.</summary>
    public static readonly Guid BatterySaverSetting = new("E00958C0-C213-4ACE-AC77-FECCED2EEEA5");

    /// <summary>Registers for source, battery percentage and battery saver notifications.</summary>
    /// <returns>A per-subscription stream of owned setting values.</returns>
    /// <remarks>Windows provides initial values after registration. Battery saver availability depends on the OS.
    /// Unsubscribing releases every native registration before releasing the message window.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<PowerSettingChange> Observe() => ObserveCore(
        SharedMessageWindow.ObserveWindowMessages(),
        SharedMessageWindow.ObserveHandleChanges(),
        PowerSettingNative.Register,
        PowerSettingNative.Unregister);

    /// <summary>Creates an injectable registration stream.</summary>
    /// <param name="messages">The synchronous message stream.</param>
    /// <param name="handles">The current and subsequent window handles.</param>
    /// <param name="register">The registration operation.</param>
    /// <param name="unregister">The cleanup operation.</param>
    /// <returns>The setting stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<PowerSettingChange> ObserveCore(IObservable<WindowMessage> messages, IObservable<long> handles, Func<nint, Guid, nint> register, Action<nint> unregister) =>
        ReactiveSignal.Create<PowerSettingChange>(observer =>
        {
            var state = new Subscription(observer, register, unregister);
            try
            {
                // Ignore replayed raw messages until registrations belong to a live window.
                state.Messages.Create(messages.Subscribe(state));
                state.Handles.Create(handles.Subscribe(state.UpdateHandle, state.OnError, state.OnCompleted));
                return state;
            }
            catch
            {
                state.Dispose();
                throw;
            }
        });

    /// <summary>Owns registrations, their window and synchronous payload decoding.</summary>
    /// <param name="observer">The notification recipient.</param>
    /// <param name="register">The native registration operation.</param>
    /// <param name="unregister">The native cleanup operation.</param>
    private sealed class Subscription(IObserver<PowerSettingChange> observer, Func<nint, Guid, nint> register, Action<nint> unregister) : IObserver<WindowMessage>, IDisposable
    {
        /// <summary>The settings registered for each live window.</summary>
        private static readonly Guid[] Settings = [PowerSourceSetting, BatteryPercentageSetting, BatterySaverSetting];

        /// <summary>Serializes registration, delivery and cleanup.</summary>
        private readonly Lock _gate = new();

        /// <summary>The successfully acquired native registration tokens.</summary>
        private readonly List<nint> _registrations = new();

        /// <summary>The window owning the active registrations.</summary>
        private long _window;

        /// <summary>Whether this subscription has terminated.</summary>
        private bool _disposed;

        /// <summary>Gets the message subscription slot.</summary>
        public PowerSubscriptionSlot Messages { get; } = new();

        /// <summary>Gets the handle subscription slot.</summary>
        public PowerSubscriptionSlot Handles { get; } = new();

        /// <summary>Changes the registered window, cleaning up any previous registrations.</summary>
        /// <param name="window">The current window.</param>
        /// <exception cref="NativeWin32Exception">A native registration fails; the error is delivered to the observer.</exception>
        public void UpdateHandle(long window)
        {
            Exception failure = null;
            lock (_gate)
            {
                if (_disposed || window == _window)
                {
                    return;
                }

                ReleaseRegistrations();
                if (window == 0)
                {
                    return;
                }

                try
                {
                    foreach (var setting in Settings)
                    {
                        var registration = register(checked((nint)window), setting);
                        if (registration == 0)
                        {
                            throw new NativeWin32Exception(Marshal.GetLastWin32Error());
                        }

                        _registrations.Add(registration);
                    }

                    _window = window;
                }
                catch (Exception error)
                {
                    failure = error;
                }
            }

            if (failure is not null)
            {
                OnError(failure);
            }
        }

        /// <summary>Copies recognized DWORD payloads before the native window procedure returns. An exception of the observer ends the subscription.</summary>
        /// <param name="value">The live Windows message.</param>
        public void OnNext(WindowMessage value)
        {
            PowerSettingChange change;
            lock (_gate)
            {
                if (_disposed || _window == 0 || value.Hwnd != _window || !IsSettingMessage(value))
                {
                    return;
                }

                if (!PowerSettingNative.TryReadValue(checked((nint)value.LParam), out var setting, out var data)
                    || Array.IndexOf(Settings, setting) < 0)
                {
                    return;
                }

                change = new(setting, data);
            }

            if (!GuardedDelivery.TryNext(observer, change))
            {
                Dispose();
            }
        }

        /// <summary>Ends the stream and releases native resources.</summary>
        /// <param name="error">The terminal error.</param>
        public void OnError(Exception error)
        {
            if (TryDispose())
            {
                observer.OnError(error);
            }
        }

        /// <summary>Completes the stream and releases native resources.</summary>
        public void OnCompleted()
        {
            if (TryDispose())
            {
                observer.OnCompleted();
            }
        }

        /// <summary>Releases registrations before releasing the shared window subscriptions.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => TryDispose();

        /// <summary>Identifies a power setting message containing native data.</summary>
        /// <param name="value">The incoming Windows message.</param>
        /// <returns>Whether it contains power setting data.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsSettingMessage(WindowMessage value) =>
            value.Msg == WindowsMessages.WM_POWERBROADCAST
            && value.WParam == PInvoke.PBT_POWERSETTINGCHANGE
            && value.LParam != 0;

        /// <summary>Terminates once without holding the state lock while disposing upstream subscriptions.</summary>
        /// <returns>Whether this call terminated the subscription.</returns>
        private bool TryDispose()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return false;
                }

                _disposed = true;
                ReleaseRegistrations();
            }

            Handles.Dispose();
            Messages.Dispose();
            return true;
        }

        /// <summary>Releases every successfully acquired native registration.</summary>
        private void ReleaseRegistrations()
        {
            _window = 0;
            foreach (var registration in _registrations)
            {
                unregister(registration);
            }

            _registrations.Clear();
        }
    }
}
