// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using RawInputSubscriptionSlot = global::ReactiveUI.Primitives.Disposables.AssignmentSlot;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Reactive access to RawInput.</summary>
public static class RawInputMonitor
{
    /// <summary>The bits of the WM_INPUT word parameter that hold the input code.</summary>
    private const int InputCodeMask = 0xFF;

    /// <summary>Writes the messages of this class.</summary>
    private static readonly HostLogger Log = new(typeof(RawInputMonitor));

    /// <summary>The shared raw-input streams.</summary>
    private static readonly RawInputStreamCache<RawInputEventArgs> Streams = new();

    /// <summary>
    /// Observes the raw input of the supplied devices.
    /// Subscribers that ask for the same devices share one stream. The devices are registered when the first subscriber
    /// arrives and are released when the last subscriber leaves.
    /// </summary>
    /// <param name="devices">The raw input device types to observe, in any order.</param>
    /// <returns>A shared stream of raw input events, which contains only events of the supplied devices.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="devices"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="devices"/> is empty.</exception>
    /// <exception cref="NotSupportedException"><paramref name="devices"/> contains an unknown device.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RawInputEventArgs> ObserveRawInput(params RawInputDevices[] devices) => Streams.GetOrAdd(new(devices), Subscribe);

    /// <summary>Resets the cached raw-input observables for deterministic tests.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ResetForTesting() => Streams.Clear();

    /// <summary>Composes message observation with registration and input reads.</summary>
    /// <typeparam name="T">The observed input event type.</typeparam>
    /// <param name="source">The message and handle source.</param>
    /// <param name="messageKind">The input message to process.</param>
    /// <param name="register">Registers the first available handle.</param>
    /// <param name="read">Reads one input message.</param>
    /// <param name="onStopped">Releases the cached stream on termination.</param>
    /// <returns>The owned input observation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<T> CreateObservation<T>(
        IRawInputMessageSource source,
        WindowsMessages messageKind,
        Action<long> register,
        Func<WindowMessage, T> read,
        Action onStopped) => ReactiveSignal.CreateSafe<T>(observer =>
        {
            var subscription = new InputSubscription<T>(observer, messageKind, register, read, onStopped);
            try
            {
                subscription.Attach(source);
                return subscription;
            }
            catch (Exception error)
            {
                if (!subscription.CanReportSetupFailure)
                {
                    subscription.Dispose();
                    throw;
                }

                subscription.OnError(error);
                return subscription;
            }
        });

    /// <summary>Subscribes an observer to the raw input of a device set.</summary>
    /// <param name="devices">The observed devices.</param>
    /// <param name="observer">The raw input observer.</param>
    /// <param name="onStopped">Releases the shared stream.</param>
    /// <returns>The owned subscription.</returns>
    private static IDisposable Subscribe(RawInputDeviceSet devices, IObserver<RawInputEventArgs> observer, Action onStopped)
    {
        var registration = new RawInputRegistration(RawInputDeviceFlags.InputSink | RawInputDeviceFlags.DeviceNotify, devices);
        return CreateObservation(
            Infrastructure.MessageSource,
            WindowsMessages.WM_INPUT,
            registration.Register,
            message => ReadInput(message, devices),
            () =>
            {
                onStopped();
                registration.Release();
            }).Subscribe(observer);
    }

    /// <summary>Reads a raw-input message while its native payload is valid.</summary>
    /// <param name="message">The native input message.</param>
    /// <param name="devices">The observed devices.</param>
    /// <returns>The input record, or null when it cannot be read or comes from another device.</returns>
    /// <remarks>The message is not marked as handled, because the default window procedure has to release the native input.</remarks>
    private static RawInputEventArgs ReadInput(WindowMessage message, RawInputDeviceSet devices)
    {
        try
        {
            var data = RawInputApi.ReadRawInput((nint)message.LParam, out var hidData);
            return devices.Selects(data.Header)
                ? new RawInputEventArgs { IsForeground = (message.WParam & InputCodeMask) == 0, RawInput = data, HidData = hidData }
                : null;
        }
        catch (Win32Exception error)
        {
            Log.RawInputReadFailed(error);
            return null;
        }
    }

    /// <summary>Raw-input monitor infrastructure shared by the raw-input monitor types.</summary>
    internal static class Infrastructure
    {
        /// <summary>The default shared message source.</summary>
        private static readonly IRawInputMessageSource DefaultMessageSource = new SharedRawInputMessageSource();

        /// <summary>The active message source.</summary>
        private static IRawInputMessageSource _messageSource = DefaultMessageSource;

        /// <summary>Gets the active raw-input message source.</summary>
        internal static IRawInputMessageSource MessageSource => _messageSource;

        /// <summary>Overrides the raw-input message source for deterministic tests.</summary>
        /// <param name="messageSource">The replacement source.</param>
        /// <returns>A scope that restores the previous source.</returns>
        internal static IDisposable OverrideMessageSourceForTesting(IRawInputMessageSource messageSource)
        {
            Throw.IfNull(messageSource);
            var messageSource2 = _messageSource;
            _messageSource = messageSource;
            ResetMonitorCaches();
            return Scope.Create(messageSource2, static source =>
            {
                _messageSource = source;
                ResetMonitorCaches();
            });
        }

        /// <summary>Resets raw-input monitor caches.</summary>
        private static void ResetMonitorCaches()
        {
            ResetForTesting();
            RawInputDeviceMonitor.ResetForTesting();
        }
    }

    /// <summary>Serializes native callbacks with disposal and owns both source subscriptions.</summary>
    /// <typeparam name="T">The input event type.</typeparam>
    /// <param name="observer">The downstream input observer.</param>
    /// <param name="messageKind">The input message to process.</param>
    /// <param name="register">The native registration operation.</param>
    /// <param name="read">The native input read.</param>
    /// <param name="onStopped">The stream cache cleanup.</param>
    private sealed class InputSubscription<T>(
        IObserver<T> observer,
        WindowsMessages messageKind,
        Action<long> register,
        Func<WindowMessage, T> read,
        Action onStopped) : IObserver<WindowMessage>, IDisposable
    {
        /// <summary>Serializes callback execution and termination.</summary>
#if NET9_0_OR_GREATER
        private readonly System.Threading.Lock _gate = new();
#else
        private readonly object _gate = new();
#endif

        /// <summary>Owns the message subscription, including late assignment.</summary>
        private readonly RawInputSubscriptionSlot _messages = new();

        /// <summary>Owns the handle subscription, including late assignment.</summary>
        private readonly RawInputSubscriptionSlot _handles = new();

        /// <summary>Tracks terminal state under the callback gate.</summary>
        private bool _stopped;

        /// <summary>Tracks a downstream callback exception that must retain its propagation.</summary>
        private bool _observerFailed;

        /// <summary>Gets whether an attachment exception can become an observable error.</summary>
        internal bool CanReportSetupFailure
        {
            get
            {
                lock (_gate)
                {
                    return !_stopped && !_observerFailed;
                }
            }
        }

        /// <inheritdoc />
        public void OnNext(WindowMessage value)
        {
            lock (_gate)
            {
                if (_stopped || value.Msg != messageKind)
                {
                    return;
                }

                T input;
                try
                {
                    input = read(value);
                }
                catch (Exception error)
                {
                    OnError(error);
                    return;
                }

                if (!_stopped && input is not null)
                {
                    try
                    {
                        observer.OnNext(input);
                    }
                    catch
                    {
                        _observerFailed = true;
                        throw;
                    }
                }
            }
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
            lock (_gate)
            {
                if (_stopped)
                {
                    return;
                }

                Dispose();
                observer.OnError(error);
            }
        }

        /// <inheritdoc />
        public void OnCompleted()
        {
            lock (_gate)
            {
                if (_stopped)
                {
                    return;
                }

                Dispose();
                observer.OnCompleted();
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            lock (_gate)
            {
                if (_stopped)
                {
                    return;
                }

                _stopped = true;
            }

            onStopped();
            _handles.Dispose();
            _messages.Dispose();
        }

        /// <summary>Attaches sources and transfers their ownership.</summary>
        /// <param name="source">The raw-input source.</param>
        internal void Attach(IRawInputMessageSource source)
        {
            _messages.Create(source.Messages.Subscribe(this));
            lock (_gate)
            {
                if (_stopped)
                {
                    return;
                }
            }

            _handles.Create(source.ObserveHandleChanges().Where(static handle => handle != 0).Take(1)
                .Subscribe(Register, OnError));
        }

        /// <summary>Registers a handle only while observation remains active.</summary>
        /// <param name="handle">The available message-window handle.</param>
        private void Register(long handle)
        {
            lock (_gate)
            {
                if (_stopped)
                {
                    return;
                }

                try
                {
                    register(handle);
                }
                catch (Exception error)
                {
                    OnError(error);
                }
            }
        }
    }

    /// <summary>Production raw-input message source backed by the shared message window.</summary>
    private sealed class SharedRawInputMessageSource : IRawInputMessageSource
    {
        /// <inheritdoc />
        public IObservable<WindowMessage> Messages => SharedMessageWindow.WindowMessageEvents;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IObservable<long> ObserveHandleChanges() => SharedMessageWindow.ObserveHandleChanges();
    }
}
