// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies disposal and failures while a sample is captured or delivered.</summary>
public sealed class PollingSubscriptionTests
{
    /// <summary>The longest wait for another thread, in seconds.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The polling interval of timer-driven tests, in milliseconds.</summary>
    private const int ShortInterval = 1;

    /// <summary>The number of samples of a timer-driven test.</summary>
    private const int SampleCount = 3;

    /// <summary>Verifies another thread can dispose the subscription while the observer waits for that thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_OnOtherThreadDuringOnNext_DoesNotWaitAsync()
    {
        var sampler = new FakeSampler();
        PollingSubscription<int>? subscription = null;
        var disposed = false;
        var observer = new DelegateObserver(_ => disposed = RunElsewhere(() => subscription!.Dispose()));
        subscription = new(() => sampler, observer, TimeSpan.FromSeconds(1));
        subscription.Tick();

        await Assert.That(disposed).IsTrue();
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
        subscription.Tick();
        subscription.Dispose();
        await Assert.That(sampler.CaptureCount).IsEqualTo(1);
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies disposal during a capture does not wait, suppresses the sample, and releases the sampler afterwards.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_DuringCapture_SuppressesSampleAsync()
    {
        PollingSubscription<int>? subscription = null;
        var disposed = false;
        var disposeCountDuringCapture = -1;
        var sampler = new FakeSampler();
        sampler.Capturing = () =>
        {
            disposed = RunElsewhere(() => subscription!.Dispose());
            disposeCountDuringCapture = sampler.DisposeCount;
        };
        var observer = new DelegateObserver(static _ => { });
        subscription = new(() => sampler, observer, TimeSpan.FromSeconds(1));
        subscription.Tick();

        await Assert.That(disposed).IsTrue();
        await Assert.That(disposeCountDuringCapture).IsEqualTo(0);
        await Assert.That(observer.NextCount).IsEqualTo(0);
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies a capture that fails because of disposal stays silent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_FailsAfterDisposal_IsSilentAsync()
    {
        PollingSubscription<int>? subscription = null;
        var sampler = new FakeSampler { Capturing = DisposeAndFail };
        var observer = new DelegateObserver(static _ => { });
        subscription = new(() => sampler, observer, TimeSpan.FromSeconds(1));
        subscription.Tick();

        await Assert.That(observer.Error).IsNull();
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);

        void DisposeAndFail()
        {
            subscription!.Dispose();
            throw new InvalidOperationException();
        }
    }

    /// <summary>Verifies the observer may dispose the subscription while it handles a sample.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_InsideOnNext_ReleasesSamplerOnceAsync()
    {
        PollingSubscription<int>? subscription = null;
        var sampler = new FakeSampler();
        var observer = new DelegateObserver(_ => subscription!.Dispose());
        subscription = new(() => sampler, observer, TimeSpan.FromSeconds(1));
        subscription.Tick();
        subscription.Tick();

        await Assert.That(observer.NextCount).IsEqualTo(1);
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies an observer exception reaches the caller, releases the sampler, and is not reported as a sampling error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnNext_ObserverThrows_SurfacesExceptionAndReleasesSamplerAsync()
    {
        var sampler = new FakeSampler();
        var observer = new DelegateObserver(static _ => throw new FormatException());
        using var subscription = new PollingSubscription<int>(() => sampler, observer, TimeSpan.FromSeconds(1));

        await Assert.That(subscription.Tick).Throws<FormatException>();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
        subscription.Tick();
        await Assert.That(observer.NextCount).IsEqualTo(1);
    }

    /// <summary>Verifies a sampler that cannot be created reports its failure once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateSampler_Fails_ReportsErrorAsync()
    {
        var observer = new DelegateObserver(static _ => { });
        using var subscription = new PollingSubscription<int>(static () => throw new NotSupportedException(), observer, TimeSpan.FromSeconds(1));
        subscription.Tick();
        subscription.Tick();

        await Assert.That(observer.Error).IsTypeOf<NotSupportedException>();
        await Assert.That(observer.NextCount).IsEqualTo(0);
    }

    /// <summary>Verifies the timer samples again after each completed sample.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Start_ArmsTimerAfterEachSampleAsync()
    {
        var completed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var sampler = new FakeSampler();
        var observer = new DelegateObserver(value =>
        {
            if (value == SampleCount)
            {
                _ = completed.TrySetResult(value);
            }
        });
        using var subscription = new PollingSubscription<int>(() => sampler, observer, TimeSpan.FromMilliseconds(ShortInterval));
        subscription.Start();

        await Assert.That(await TaskTimeout.WithinAsync(completed.Task, TimeSpan.FromSeconds(TimeoutSeconds))).IsEqualTo(SampleCount);
    }

    /// <summary>Verifies a subscription that is disposed before it starts creates no sampler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Start_AfterDisposal_DoesNothingAsync()
    {
        var sampler = new FakeSampler();
        var subscription = new PollingSubscription<int>(() => sampler, new DelegateObserver(static _ => { }), TimeSpan.FromMilliseconds(ShortInterval));
        subscription.Dispose();
        subscription.Start();
        subscription.Tick();

        await Assert.That(sampler.CaptureCount).IsEqualTo(0);
        await Assert.That(sampler.DisposeCount).IsEqualTo(0);
    }

    /// <summary>Runs an action on another thread and waits for it, as a synchronous dispatcher call does.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/> when the action finished in time.</returns>
    private static bool RunElsewhere(Action action)
    {
        var thread = new Thread(() => action()) { IsBackground = true };
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Passes samples to a delegate and records failures.</summary>
    /// <param name="next">Handles a sample.</param>
    private sealed class DelegateObserver(Action<int> next) : IObserver<int>
    {
        /// <summary>Gets the number of samples.</summary>
        internal int NextCount { get; private set; }

        /// <summary>Gets the reported failure.</summary>
        internal Exception? Error { get; private set; }

        /// <inheritdoc />
        public void OnCompleted()
        {
        }

        /// <inheritdoc />
        public void OnError(Exception error) => Error = error;

        /// <inheritdoc />
        public void OnNext(int value)
        {
            NextCount++;
            next(value);
        }
    }

    /// <summary>Counts captures and disposals.</summary>
    private sealed class FakeSampler : ISystemSampler<int>
    {
        /// <summary>Gets or sets the action that runs inside a capture.</summary>
        internal Action Capturing { get; set; } = static () => { };

        /// <summary>Gets the number of captures.</summary>
        internal int CaptureCount { get; private set; }

        /// <summary>Gets the number of disposals.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public int Capture()
        {
            CaptureCount++;
            Capturing();
            return CaptureCount;
        }

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }
}
