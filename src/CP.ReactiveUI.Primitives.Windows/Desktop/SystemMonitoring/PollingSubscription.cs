// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns a timer and sampler and prevents overlapping reads or notifications after disposal.</summary>
/// <typeparam name="T">The snapshot type.</typeparam>
/// <param name="createSampler">Creates the sampler on the first tick.</param>
/// <param name="observer">Receives snapshots.</param>
/// <param name="interval">The delay after a completed sample.</param>
internal sealed class PollingSubscription<T>(Func<ISystemSampler<T>> createSampler, IObserver<T> observer, TimeSpan interval) : IDisposable
{
    /// <summary>Guards the state only, so disposal never waits for a capture or an observer.</summary>
    private readonly Lock _gate = new();

    /// <summary>The sampler, which belongs to the running tick, or to the last party that stops.</summary>
    private ISystemSampler<T>? _sampler;

    /// <summary>The one-shot timer, which is armed again only after a tick completes.</summary>
    private Timer? _timer;

    /// <summary>Whether a tick is using the sampler.</summary>
    private bool _sampling;

    /// <summary>Whether sampling has stopped.</summary>
    private bool _stopped;

    /// <summary>Gets a value indicating whether sampling has stopped.</summary>
    private bool IsStopped
    {
        get
        {
            lock (_gate)
            {
                return _stopped;
            }
        }
    }

    /// <inheritdoc />
    public void Dispose() => _ = TryStop();

    /// <summary>Starts asynchronous sampling.</summary>
    internal void Start()
    {
        lock (_gate)
        {
            if (_stopped)
            {
                return;
            }

            _timer = new(static state => ((PollingSubscription<T>)state!).Tick(), this, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _ = _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Captures and delivers one sample. An exception from the observer stops sampling and reaches the caller.</summary>
    internal void Tick()
    {
        lock (_gate)
        {
            if (_stopped)
            {
                return;
            }

            _sampling = true;
        }

        T sample;
        try
        {
            _sampler ??= createSampler();
            sample = _sampler.Capture();
        }
        catch (Exception error)
        {
            var wasActive = TryStop();
            EndTick();
            if (wasActive)
            {
                observer.OnError(error);
            }

            return;
        }

        Deliver(sample);
    }

    /// <summary>Delivers a sample unless sampling stopped during the capture.</summary>
    /// <param name="sample">The captured sample.</param>
    private void Deliver(T sample)
    {
        var delivered = false;
        try
        {
            if (!IsStopped)
            {
                observer.OnNext(sample);
            }

            delivered = true;
        }
        finally
        {
            if (!delivered)
            {
                Dispose();
            }

            EndTick();
        }
    }

    /// <summary>Schedules the next tick, or releases the sampler when sampling stopped during this one.</summary>
    private void EndTick()
    {
        lock (_gate)
        {
            _sampling = false;
            if (!_stopped)
            {
                _ = _timer?.Change(interval, Timeout.InfiniteTimeSpan);
                return;
            }
        }

        _sampler?.Dispose();
    }

    /// <summary>Stops sampling once, and releases the sampler unless a running tick still uses it.</summary>
    /// <returns><see langword="true"/> when this call stopped sampling.</returns>
    private bool TryStop()
    {
        bool isIdle;
        lock (_gate)
        {
            if (_stopped)
            {
                return false;
            }

            _stopped = true;
            _timer?.Dispose();
            isIdle = !_sampling;
        }

        if (isIdle)
        {
            _sampler?.Dispose();
        }

        return true;
    }
}
