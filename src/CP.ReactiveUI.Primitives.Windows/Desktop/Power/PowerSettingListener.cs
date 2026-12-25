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

    /// <summary>The energy saver mode of Windows 11, version 24H2 and later, which also exists without a battery.</summary>
    /// <remarks>
    /// An older version can refuse the registration, which ends the stream, or never send a value. Observe this setting in a stream of
    /// its own when your application also runs there.
    /// </remarks>
    public static readonly Guid EnergySaverSetting = new("550E8400-E29B-41D4-A716-446655440000");

    /// <summary>The display of the session of this process. Services do not get it.</summary>
    public static readonly Guid SessionDisplaySetting = new("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");

    /// <summary>The display of the computer.</summary>
    public static readonly Guid ConsoleDisplaySetting = new("6FE69556-704A-47A0-8F24-C28D936FDA47");

    /// <summary>The presence of the user in the session of this process. Services do not get it.</summary>
    public static readonly Guid SessionUserPresenceSetting = new("3C0F4548-C03F-4C4D-B9F2-237EDE686376");

    /// <summary>The presence of a user in any session. Only services get it.</summary>
    public static readonly Guid GlobalUserPresenceSetting = new("786E8A1D-B427-4344-9207-09E70BDCBEA9");

    /// <summary>The lid of a laptop. A computer without a lid does not send a value.</summary>
    public static readonly Guid LidSetting = new("BA3E0F4D-B817-4094-A2D1-D56379E6A0F3");

    /// <summary>The settings of the method without parameters.</summary>
    private static readonly Guid[] DefaultSettings = [PowerSourceSetting, BatteryPercentageSetting, BatterySaverSetting];

    /// <summary>Registers for source, battery percentage and battery saver notifications.</summary>
    /// <returns>A per-subscription stream of owned setting values.</returns>
    /// <remarks>Windows provides initial values after registration. Battery saver availability depends on the OS.
    /// Unsubscribing releases every native registration before releasing the message window.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<PowerSettingChange> Observe() => Observe(DefaultSettings);

    /// <summary>Registers for the selected settings, for example the display, the presence of the user, or energy saver.</summary>
    /// <param name="settings">The settings, such as <see cref="EnergySaverSetting"/>. Each setting of Windows with a DWORD value works.</param>
    /// <returns>
    /// A stream of the values. Each subscription has its own registrations. Windows sends the current value of each setting first. The
    /// values arrive on the thread of the shared message window. The stream ends with a <see cref="NativeWin32Exception"/> when Windows
    /// refuses a registration. This error arrives on a thread pool thread.
    /// </returns>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    /// <remarks>
    /// The same value can arrive more than once. For example, all subscriptions of a process use one window, so each of them also gets the
    /// value that Windows sends when another one starts to observe the same setting.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<PowerSettingChange> Observe(params Guid[] settings) => ObserveCore(
        SharedMessageWindow.ObserveWindowMessages(),
        SharedMessageWindow.ObserveHandleChanges(),
        PowerSettingNative.Register,
        PowerSettingNative.Unregister,
        settings);

    /// <summary>Creates an injectable registration stream for the selected settings.</summary>
    /// <param name="messages">The synchronous message stream.</param>
    /// <param name="handles">The current and subsequent window handles.</param>
    /// <param name="register">The registration operation.</param>
    /// <param name="unregister">The cleanup operation.</param>
    /// <param name="settings">The settings. The stream keeps a copy with each setting once.</param>
    /// <returns>The setting stream.</returns>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    internal static IObservable<PowerSettingChange> ObserveCore(
        IObservable<WindowMessage> messages,
        IObservable<long> handles,
        Func<nint, Guid, nint> register,
        Action<nint> unregister,
        Guid[] settings)
    {
        Throw.IfNull(settings, nameof(settings));
        if (settings.Length == 0)
        {
            throw new ArgumentException("The list of settings is empty.", nameof(settings));
        }

        Guid[] selected = [.. new HashSet<Guid>(settings)];
        return ReactiveSignal.Create<PowerSettingChange>(observer =>
        {
            var state = new Subscription(observer, register, unregister, selected);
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
    }

    /// <summary>Owns registrations, their window and synchronous payload decoding.</summary>
    /// <param name="observer">The notification recipient.</param>
    /// <param name="register">The native registration operation.</param>
    /// <param name="unregister">The native cleanup operation.</param>
    /// <param name="settings">The settings registered for each live window.</param>
    private sealed class Subscription(IObserver<PowerSettingChange> observer, Func<nint, Guid, nint> register, Action<nint> unregister, Guid[] settings) : IObserver<WindowMessage>, IDisposable
    {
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
                    foreach (var setting in settings)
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
                // The window publishes its handle under a lock, which an observer must not hold.
                _ = ThreadPool.UnsafeQueueUserWorkItem(_ => OnError(failure), null);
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
                    || Array.IndexOf(settings, setting) < 0)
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

        /// <summary>Ends the stream and releases native resources. An exception of the error handler is logged, because no caller can handle it.</summary>
        /// <param name="error">The terminal error.</param>
        public void OnError(Exception error)
        {
            if (TryDispose())
            {
                GuardedDelivery.Error(observer, error);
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
