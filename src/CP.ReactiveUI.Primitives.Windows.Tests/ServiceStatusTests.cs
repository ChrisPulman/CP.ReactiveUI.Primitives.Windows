// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the status of one Windows service and its changes.</summary>
public sealed class ServiceStatusTests
{
    /// <summary>The service that runs on every Windows computer.</summary>
    private const string RunningService = "EventLog";

    /// <summary>The name of the fake service.</summary>
    private const string FakeService = "fixture";

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows error for a service that is not installed.</summary>
    private const int NotInstalled = 1060;

    /// <summary>The Windows error for an exit code that the service defines.</summary>
    private const uint ServiceSpecific = 1066;

    /// <summary>The notification SERVICE_NOTIFY_STOPPED.</summary>
    private const uint StoppedNotification = 0x1;

    /// <summary>The notification SERVICE_NOTIFY_DELETE_PENDING.</summary>
    private const uint DeleteNotification = 0x200;

    /// <summary>The documented size of SERVICE_STATUS_PROCESS.</summary>
    private const int NativeStatusSize = 36;

    /// <summary>A status of the fake service.</summary>
    private static readonly ServiceStatus Running = new(FakeService, ServiceState.Running, UIntTen, true, false, 0, false);

    /// <summary>Verifies the status of a running service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatus_RunningService_HasItsProcessAsync()
    {
        var status = ServiceMonitoring.GetStatus(RunningService);

        await Assert.That(status).IsNotNull();
        await Assert.That(status!.ServiceName).IsEqualTo(RunningService);
        await Assert.That(status.State).IsEqualTo(ServiceState.Running);
        await Assert.That(status.ProcessId > 0).IsTrue();
        await Assert.That(status.ExitCode).IsEqualTo(0U);
        await Assert.That(status.IsServiceSpecificExitCode).IsFalse();
    }

    /// <summary>Verifies a service that is not installed has no status, and that other errors are reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatus_MissingService_IsNullAsync()
    {
        await Assert.That(ServiceMonitoring.GetStatus(CreateName())).IsNull();

        var failure = await Assert.That(static () => ServiceMonitoring.GetStatus(FakeService, static _ => throw new Win32Exception(AccessDenied))).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies names without text are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ServiceName_WithoutText_IsRejectedAsync()
    {
        await Assert.That(static () => ServiceMonitoring.GetStatus(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ServiceMonitoring.GetStatus(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ServiceMonitoring.ObserveStatus(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ServiceMonitoring.ObserveStatus(string.Empty)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Verifies the stream of a service that is not installed ends with the Windows error during the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveStatus_MissingService_EndsWithErrorAsync()
    {
        var recorder = new SnapshotRecorder<ServiceStatus>();
        using var subscription = ServiceMonitoring.ObserveStatus(CreateName()).Subscribe(recorder);

        await Assert.That((recorder.Error as Win32Exception)?.NativeErrorCode).IsEqualTo(NotInstalled);
        await Assert.That(recorder.Values.Length).IsEqualTo(0);
    }

    /// <summary>Verifies the native callback reaches the receiver of the source, with the documented arguments of the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_NativeCallback_ReachesReceiverAsync()
    {
        (int EventType, nint Callback, nint Context) registration = default;
        List<uint> notifications = [];
        using (var source = ServiceStatusSource.Open(RunningService, ServiceNativeMethods.ServiceQueryStatus, Subscribe))
        {
            source.Start(notifications.Add);
            Notify(registration.Callback, registration.Context, StoppedNotification);
            Notify(registration.Callback, registration.Context, DeleteNotification);
        }

        await Assert.That(registration.EventType).IsEqualTo(Two);
        await Assert.That(notifications).IsEquivalentTo([StoppedNotification, DeleteNotification], CollectionOrdering.Matching);

        int Subscribe(ServiceControlHandle service, int eventType, nint callback, nint context, out ServiceNotificationHandle subscription)
        {
            registration = (eventType, callback, context);
            subscription = new();
            return service.IsInvalid ? AccessDenied : 0;
        }
    }

    /// <summary>Verifies the stream goes on after a garbage collection when the caller does not keep the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_DroppedSubscription_GoesOnAfterCollectionAsync()
    {
        (nint Callback, nint Context) registration = default;
        var recorder = new SnapshotRecorder<ServiceStatus>();
        var source = WatchAndDrop(recorder, (_, _, callback, context, out subscription) =>
        {
            registration = (callback, context);
            subscription = new();
            return 0;
        });
        _ = await recorder.WaitForValuesAsync(One);

        AllocationPressure.CollectUnreachableObjects();

        // A call of a collected callback ends the process, so this check comes first.
        await Assert.That(source.IsAlive).IsTrue();
        Notify(registration.Callback, registration.Context, DeleteNotification);
        await recorder.WaitForEndAsync();
        await Assert.That(recorder.IsCompleted).IsTrue();
    }

    /// <summary>Verifies a source that ended does not keep the receiver of its notifications in memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_Disposed_ReleasesReceiverAsync()
    {
        // A collection that starts before the disposal can keep a receiver for longer, so each attempt has its own.
        var isCollected = SpinWait.SpinUntil(
            static () =>
            {
                var receiver = StartAndDispose();
                AllocationPressure.CollectUnreachableObjects();
                return !receiver.IsAlive;
            },
            TimeSpan.FromSeconds(Ten));

        await Assert.That(isCollected).IsTrue();
    }

    /// <summary>Verifies a refused subscription gives the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_RefusedSubscription_ReportsErrorAsync()
    {
        using var source = ServiceStatusSource.Open(RunningService, ServiceNativeMethods.ServiceQueryStatus, static (_, _, _, _, out subscription) =>
        {
            subscription = new();
            return AccessDenied;
        });

        var failure = await Assert.That(() => source.Start(static _ => { })).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies the conversion of the native status.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_NativeStatus_ConvertsEveryFieldAsync()
    {
        await Assert.That(ServiceStatusSource.Create(FakeService, new(One, Four, One, 0, Seven, 0, 0, UIntTen, 0))).IsEqualTo(Running);
        await Assert.That(ServiceStatusSource.Create(FakeService, new(One, Seven, Two, ServiceSpecific, Seven, 0, 0, 0, 0)))
            .IsEqualTo(new(FakeService, ServiceState.Paused, null, false, true, Seven, true));
        await Assert.That(ServiceStatusSource.Create(FakeService, new(One, Eight, 0, AccessDenied, Seven, 0, 0, 0, 0)))
            .IsEqualTo(new(FakeService, ServiceState.Unknown, null, false, false, AccessDenied, false));
        await Assert.That(Marshal.SizeOf<ServiceStatusProcess>()).IsEqualTo(NativeStatusSize);
    }

    /// <summary>Verifies a changed status is delivered and an equal one is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_ChangedStatus_IsDeliveredOnceAsync()
    {
        using var source = new FakeSource();
        var recorder = new SnapshotRecorder<ServiceStatus>();
        using (ServiceMonitoring.Watch(FakeService, source.Open, recorder))
        {
            _ = await recorder.WaitForValuesAsync(One);
            source.Notify(StoppedNotification);
            source.Status = Running with { State = ServiceState.StopPending };
            source.Notify(0);
            _ = await recorder.WaitForValuesAsync(Two);
            await Assert.That(source.Releases).IsEqualTo(0);
        }

        source.Notify(StoppedNotification);
        await Assert.That(recorder.Values).IsEquivalentTo([Running, source.Status], CollectionOrdering.Matching);
        await Assert.That(source.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies the notification about the deletion completes the stream and releases the source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_DeletedService_CompletesAsync()
    {
        using var source = new FakeSource();
        var recorder = new SnapshotRecorder<ServiceStatus>();
        using var subscription = ServiceMonitoring.Watch(FakeService, source.Open, recorder);
        source.Notify(StoppedNotification | DeleteNotification);
        await recorder.WaitForEndAsync();

        await Assert.That(recorder.IsCompleted).IsTrue();
        await Assert.That(source.Releases).IsEqualTo(1);
    }

    /// <summary>Verifies failures of the source reach the observer, and that the source is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_FailedStart_EndsWithErrorAsync()
    {
        Exception[] failures = [new Win32Exception(AccessDenied), new EntryPointNotFoundException()];
        List<Exception?> errors = [];
        foreach (var failure in failures)
        {
            using var source = new FakeSource { OnStart = () => throw failure };
            var recorder = new SnapshotRecorder<ServiceStatus>();
            using var subscription = ServiceMonitoring.Watch(FakeService, source.Open, recorder);
            errors.Add(recorder.Error);
            await Assert.That(source.Releases).IsEqualTo(1);
        }

        await Assert.That(errors[0]).IsSameReferenceAs(failures[0]);
        await Assert.That(errors[1]).IsTypeOf<PlatformNotSupportedException>();
        await Assert.That(errors[1]!.InnerException).IsSameReferenceAs(failures[1]);
    }

    /// <summary>Verifies a stream that ends while the source still starts releases the source only afterwards.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_EndDuringStart_ReleasesTheSourceAfterwardsAsync()
    {
        using var source = new FakeSource();
        var recorder = new SnapshotRecorder<ServiceStatus>();
        var releasesDuringStart = -1;
        source.OnStart = () =>
        {
            source.Notify(DeleteNotification);
            _ = SpinWait.SpinUntil(() => recorder.IsCompleted, TimeSpan.FromSeconds(Ten));
            releasesDuringStart = source.Releases;
        };
        using var subscription = ServiceMonitoring.Watch(FakeService, source.Open, recorder);

        await Assert.That(recorder.IsCompleted).IsTrue();
        await Assert.That(releasesDuringStart).IsEqualTo(0);
        await Assert.That(source.Releases).IsEqualTo(1);
    }

    /// <summary>Creates a service name that no computer uses.</summary>
    /// <returns>The name.</returns>
    private static string CreateName() => $"CP.ReactiveUI.Primitives.Windows.Tests.{Guid.NewGuid():N}";

    /// <summary>Watches a service and drops the subscription. No local variable of the caller can keep the objects.</summary>
    /// <param name="observer">The observer.</param>
    /// <param name="subscribe">Subscribes to the changes.</param>
    /// <returns>The source, which this reference does not keep.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference WatchAndDrop(IObserver<ServiceStatus> observer, ServiceStatusSubscribe subscribe)
    {
        var source = ServiceStatusSource.Open(RunningService, ServiceNativeMethods.ServiceQueryStatus, subscribe);
        _ = ServiceMonitoring.Watch(RunningService, _ => source, observer);
        return new(source);
    }

    /// <summary>Starts and ends a source. No local variable of the caller can keep the objects.</summary>
    /// <returns>The receiver, which this reference does not keep.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference StartAndDispose()
    {
        using var source = ServiceStatusSource.Open(RunningService, ServiceNativeMethods.ServiceQueryStatus, static (_, _, _, _, out subscription) =>
        {
            subscription = new();
            return 0;
        });
        List<uint> notifications = [];
        source.Start(notifications.Add);
        return new(notifications);
    }

    /// <summary>Calls the native callback as Windows does.</summary>
    /// <param name="callback">The function pointer.</param>
    /// <param name="context">The context of the registration.</param>
    /// <param name="notification">The SERVICE_NOTIFY mask.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void Notify(nint callback, nint context, uint notification) =>
        ((delegate* unmanaged[Stdcall]<uint, nint, void>)callback)(notification, context);

    /// <summary>Provides a status without Windows.</summary>
    private sealed class FakeSource : IServiceStatusSource
    {
        /// <summary>The receiver of the notifications.</summary>
        private Action<uint> _changed = static _ => { };

        /// <summary>Gets or sets the current status.</summary>
        internal ServiceStatus Status { get; set; } = Running;

        /// <summary>Gets or sets what happens during the start.</summary>
        internal Action OnStart { get; set; } = static () => { };

        /// <summary>Gets the number of releases.</summary>
        internal int Releases { get; private set; }

        /// <inheritdoc />
        public void Dispose() => Releases++;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ServiceStatus Query() => Status;

        /// <inheritdoc />
        public void Start(Action<uint> changed)
        {
            _changed = changed;
            OnStart();
        }

        /// <summary>Returns this source for the fake service.</summary>
        /// <param name="serviceName">The service name.</param>
        /// <returns>The source.</returns>
        /// <exception cref="ArgumentException">The name is not the name of the fake service.</exception>
        internal FakeSource Open(string serviceName) => serviceName == FakeService ? this : throw new ArgumentException(serviceName, nameof(serviceName));

        /// <summary>Reports a change.</summary>
        /// <param name="notification">The SERVICE_NOTIFY mask.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Notify(uint notification) => _changed(notification);
    }
}
