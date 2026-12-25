// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Collections.Concurrent;
using CP.ReactiveUI.Primitives.Windows.Native;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the state of Windows Security Center, its stream and its native registration.</summary>
public sealed class SecurityCenterTests
{
    /// <summary>The value WSC_SECURITY_PROVIDER_FIREWALL.</summary>
    private const uint Firewall = 0x1;

    /// <summary>The value WSC_SECURITY_PROVIDER_ANTIVIRUS.</summary>
    private const uint Antivirus = 0x4;

    /// <summary>A native registration.</summary>
    private const nint Registration = 42;

    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the state of this computer can be read, also on Windows Server, which has no Security Center.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_Computer_HasStateAsync()
    {
        var status = SecurityCenter.Capture();
        await Assert.That(status.IsAvailable).IsEqualTo(status.Firewall is not null);
        await Assert.That(status.Firewall is null or (>= SecurityHealth.Good and <= SecurityHealth.Snoozed)).IsTrue();
    }

    /// <summary>Verifies the stream delivers the state first, and completes only without a Security Center.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_Computer_StartsWithStateAsync()
    {
        var recorder = new SnapshotRecorder<SecurityCenterStatus>();
        using (SecurityCenter.Observe().Subscribe(recorder))
        {
            _ = await recorder.WaitForValuesAsync(1);
        }

        await Assert.That(recorder.Error).IsNull();
        await Assert.That(recorder.IsCompleted && recorder.Values[0].IsAvailable).IsFalse();
    }

    /// <summary>Verifies the release of a missing registration returns, and that a missing library gives null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Invoke_MissingLibrary_ReturnsNullAsync()
    {
        // A computer without a Security Center gives no registration, so the release gets none. The result differs between the editions of Windows.
        using var registration = new WindowsSecurityCenterApi().Register(static () => { });
        var result = registration is null ? WindowsSecurityCenterApi.Invoke<int?>(static () => SecurityCenterNative.Unregister(0)) : null;
        await Assert.That(result is null || result.Value <= 1).IsTrue();
        await Assert.That(WindowsSecurityCenterApi.Invoke<string>(static () => throw new DllNotFoundException())).IsNull();
    }

    /// <summary>Verifies every category is asked with its own value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_Categories_AreConvertedAsync()
    {
        var api = new FakeSecurityCenterApi();
        await Assert.That(SecurityCenter.Capture(api)).IsEqualTo(new(null, null, null, null, null));
        api.Health[Firewall] = 0;
        api.Health[0x2] = 1;
        api.Health[Antivirus] = Two;
        api.Health[0x10] = Three;
        api.Health[0x20] = 0;
        var status = SecurityCenter.Capture(api);
        await Assert.That(status).IsEqualTo(new(SecurityHealth.Good, SecurityHealth.Poor, SecurityHealth.NotMonitored, SecurityHealth.Snoozed, SecurityHealth.Good));
        await Assert.That(status.IsAvailable).IsTrue();
    }

    /// <summary>Verifies each change is delivered once, and that the end releases the registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_Changes_AreDeliveredOnceAsync()
    {
        var api = new FakeSecurityCenterApi { HasRegistration = true };
        api.Health[Firewall] = 0;
        var recorder = new SnapshotRecorder<SecurityCenterStatus>();
        var subscription = SecurityCenter.Watch(api, recorder);
        _ = await recorder.WaitForValuesAsync(1);

        var reads = api.Reads;
        api.Changed();
        await Assert.That(SpinWait.SpinUntil(() => api.Reads > reads, Timeout)).IsTrue();
        api.Health[Antivirus] = Two;
        api.Changed();
        var values = await recorder.WaitForValuesAsync(Two);
        await Assert.That(values.Length).IsEqualTo(Two);
        await Assert.That(values[1].Antivirus).IsEqualTo(SecurityHealth.Poor);
        await Assert.That(api.Releases).IsEqualTo(0);

        subscription.Dispose();
        subscription.Dispose();
        await Assert.That(api.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies a computer without a Security Center gives one state and the end, unless the observer fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_NoSecurityCenter_CompletesAsync()
    {
        var recorder = new SnapshotRecorder<SecurityCenterStatus>();
        SecurityCenter.Watch(new FakeSecurityCenterApi(), recorder).Dispose();
        await Assert.That(recorder.Values.Length).IsEqualTo(1);
        await Assert.That(recorder.Values[0].IsAvailable).IsFalse();
        await Assert.That(recorder.IsCompleted).IsTrue();

        var failing = new SnapshotRecorder<SecurityCenterStatus> { OnValue = static _ => throw new InvalidOperationException("observer") };
        SecurityCenter.Watch(new FakeSecurityCenterApi(), failing).Dispose();
        await Assert.That(failing.IsCompleted).IsFalse();
        await Assert.That(failing.Error).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Verifies the native callback reaches its receiver until the release.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_Callback_ReachesReceiverAsync()
    {
        var changes = 0;
        List<nint> released = [];
        nint address = 0;
        nint number = 0;
        var registration = SecurityCenterRegistration.Create(
            () => changes++,
            (nint callback, nint context, out nint handle) =>
            {
                address = callback;
                number = context;
                handle = Registration;
                return 0;
            },
            handle =>
            {
                released.Add(handle);
                return 0;
            });
        await Assert.That(registration).IsNotNull();
        await Assert.That(Call(address, number)).IsEqualTo(0U);
        await Assert.That(changes).IsEqualTo(1);

        registration!.Dispose();
        await Assert.That(Call(address, number)).IsEqualTo(0U);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(released[0]).IsEqualTo(Registration);
    }

    /// <summary>Verifies a refused registration gives null and forgets the receiver.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_Refused_IsNullAsync()
    {
        var changes = 0;
        nint address = 0;
        nint number = 0;
        var registration = SecurityCenterRegistration.Create(
            () => changes++,
            (nint callback, nint context, out nint handle) =>
            {
                address = callback;
                number = context;
                handle = 0;
                return -1;
            },
            static _ => 0);
        await Assert.That(registration).IsNull();
        await Assert.That(Call(address, number)).IsEqualTo(0U);
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>Calls the callback as Windows does.</summary>
    /// <param name="callback">The address of the callback.</param>
    /// <param name="context">The number of the registration.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe uint Call(nint callback, nint context) => ((delegate* unmanaged[Stdcall]<nint, uint>)callback)(context);

    /// <summary>Provides a Security Center that the test controls.</summary>
    private sealed class FakeSecurityCenterApi : ISecurityCenterApi
    {
        /// <summary>The number of reads.</summary>
        private int _reads;

        /// <summary>Gets the health by the value of the category.</summary>
        internal ConcurrentDictionary<uint, int> Health { get; } = new();

        /// <summary>Gets a value indicating whether a registration is possible.</summary>
        internal bool HasRegistration { get; init; }

        /// <summary>Gets the signal of a change.</summary>
        internal Action Changed { get; private set; } = static () => { };

        /// <summary>Gets the number of releases.</summary>
        internal int Releases { get; private set; }

        /// <summary>Gets the number of reads.</summary>
        internal int Reads => Volatile.Read(ref _reads);

        /// <inheritdoc />
        public int? GetHealth(uint provider)
        {
            _ = Interlocked.Increment(ref _reads);
            return Health.TryGetValue(provider, out var health) ? health : null;
        }

        /// <inheritdoc />
        public IDisposable? Register(Action changed)
        {
            Changed = changed;
            return HasRegistration ? Scope.Create(this, static api => api.Releases++) : null;
        }
    }
}
