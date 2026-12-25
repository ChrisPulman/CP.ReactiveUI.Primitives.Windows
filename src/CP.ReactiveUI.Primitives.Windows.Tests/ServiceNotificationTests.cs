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

/// <summary>Verifies the notifications of Windows about a service, and the access rights that they need.</summary>
public sealed class ServiceNotificationTests
{
    /// <summary>The service that runs on every Windows computer.</summary>
    private const string RunningService = "EventLog";

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The access right READ_CONTROL, which does not allow to read the status.</summary>
    private const uint ReadControl = 0x20000;

    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the stream of a running service starts with its status on a thread pool thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveStatus_RunningService_StartsWithItsStatusAsync()
    {
        var recorder = new SnapshotRecorder<ServiceStatus>();
        using (ServiceMonitoring.ObserveStatus(RunningService).Subscribe(recorder))
        {
            var values = await recorder.WaitForValuesAsync(One);
            await Assert.That(values[0].State).IsEqualTo(ServiceState.Running);
            await Assert.That(recorder.IsThreadPoolThread).IsTrue();
        }

        await Assert.That(recorder.Error).IsNull();
        await Assert.That(recorder.IsCompleted).IsFalse();
    }

    /// <summary>
    /// Verifies the stream completes when its service is deleted, so that Windows can remove the service. The test creates its own
    /// service, which needs an administrator. Without this right only the refusal is checked.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveStatus_DeletedService_CompletesAsync()
    {
        var name = $"CP.ReactiveUI.Primitives.Windows.Tests.{Guid.NewGuid():N}";
        var created = ControlServices($"create {name} binPath= \"{Environment.SystemDirectory}\\cmd.exe\" start= demand");
        if (created == AccessDenied)
        {
            await Assert.That(ServiceMonitoring.GetStatus(name)).IsNull();
            return;
        }

        try
        {
            await Assert.That(created).IsEqualTo(0);
            var recorder = new SnapshotRecorder<ServiceStatus>();
            using var subscription = ServiceMonitoring.ObserveStatus(name).Subscribe(recorder);
            var values = await recorder.WaitForValuesAsync(One);
            await Assert.That(values[0].State).IsEqualTo(ServiceState.Stopped);
            await Assert.That(values[0].ProcessId).IsNull();
            await Assert.That(values[0].CanStop).IsFalse();

            await Assert.That(ControlServices($"delete {name}")).IsEqualTo(0);
            await recorder.WaitForEndAsync();
            await Assert.That(recorder.IsCompleted).IsTrue();

            // Windows removes the service with the last handle, and another program can have one for a moment.
            await Assert.That(SpinWait.SpinUntil(() => ServiceMonitoring.GetStatus(name) is null, Timeout)).IsTrue();
        }
        finally
        {
            _ = ControlServices($"delete {name}");
        }
    }

    /// <summary>Verifies a handle without the needed right gives the Windows error for the status and for the notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_WithoutQueryRight_ReportsAccessDeniedAsync()
    {
        using var source = ServiceStatusSource.Open(RunningService, ReadControl, ServiceNativeMethods.NativeMethods.SubscribeServiceChangeNotifications);

        var query = await Assert.That(source.Query).ThrowsExactly<Win32Exception>();
        await Assert.That(query!.NativeErrorCode).IsEqualTo(AccessDenied);
        var start = await Assert.That(() => source.Start(static _ => { })).ThrowsExactly<Win32Exception>();
        await Assert.That(start!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Runs the service control program of Windows.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code, which is the Windows error.</returns>
    private static int ControlServices(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"), arguments) { UseShellExecute = false, CreateNoWindow = true })!;
#if NET11_0_OR_GREATER
        return process.WaitForExitStatus().ExitCode;
#else
        process.WaitForExit();
        return process.ExitCode;
#endif
    }
}
