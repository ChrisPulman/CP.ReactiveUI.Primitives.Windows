// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Shares one stream between all subscribers that ask for the same raw input devices.</summary>
/// <typeparam name="T">The event type.</typeparam>
internal sealed class RawInputStreamCache<T>
{
    /// <summary>Synchronizes access to the streams.</summary>
    private readonly Lock _gate = new();

    /// <summary>The shared streams by device set.</summary>
    private readonly Dictionary<RawInputDeviceSet, IObservable<T>> _streams = [];

    /// <summary>Gets the shared stream for a device set, creating it when needed.</summary>
    /// <param name="devices">The observed devices.</param>
    /// <param name="subscribe">Subscribes an observer to the devices. The last argument releases the shared stream and must run when the subscription stops.</param>
    /// <returns>The shared stream.</returns>
    internal IObservable<T> GetOrAdd(RawInputDeviceSet devices, Func<RawInputDeviceSet, IObserver<T>, Action, IDisposable> subscribe)
    {
        lock (_gate)
        {
            if (_streams.TryGetValue(devices, out var existing))
            {
                return existing;
            }

            IObservable<T> stream = null;
            stream = ReactiveSignal.CreateSafe<T>(observer => subscribe(devices, observer, () => Remove(devices, stream))).Publish().RefCount();
            _streams.Add(devices, stream);
            return stream;
        }
    }

    /// <summary>Forgets all streams.</summary>
    internal void Clear()
    {
        lock (_gate)
        {
            _streams.Clear();
        }
    }

    /// <summary>Forgets a stream unless another one has taken its place.</summary>
    /// <param name="devices">The observed devices.</param>
    /// <param name="stream">The stream that stopped.</param>
    private void Remove(RawInputDeviceSet devices, IObservable<T> stream)
    {
        lock (_gate)
        {
            if (_streams.TryGetValue(devices, out var current) && ReferenceEquals(current, stream))
            {
                _ = _streams.Remove(devices);
            }
        }
    }
}
