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
/// <param name="subscribe">Subscribes an observer to a device set.</param>
internal sealed class RawInputStreamCache<T>(Func<RawInputDeviceSet, IObserver<T>, IDisposable> subscribe)
{
    /// <summary>The shared streams by device set.</summary>
    private readonly ConcurrentDictionary<RawInputDeviceSet, RestartableShare<T>> _streams = new();

    /// <summary>Gets the shared stream for a device set, creating it when needed.</summary>
    /// <param name="devices">The observed devices.</param>
    /// <returns>The shared stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IObservable<T> GetOrAdd(RawInputDeviceSet devices) => _streams.GetOrAdd(devices, CreateStream);

    /// <summary>Forgets all streams.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Clear() => _streams.Clear();

    /// <summary>Creates the shared stream for a device set.</summary>
    /// <param name="devices">The observed devices.</param>
    /// <returns>The shared stream.</returns>
    private RestartableShare<T> CreateStream(RawInputDeviceSet devices) => new(ReactiveSignal.Create<T>(observer => subscribe(devices, observer)));
}
