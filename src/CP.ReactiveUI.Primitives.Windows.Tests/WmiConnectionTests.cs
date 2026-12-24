// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Wmi;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native WMI connection with read-only queries, methods, and events.</summary>
public sealed class WmiConnectionTests
{
    /// <summary>The registry provider class, whose methods read without changing the registry.</summary>
    private const string RegistryClass = "StdRegProv";

    /// <summary>The provider method that lists registry keys.</summary>
    private const string EnumKeyMethod = "EnumKey";

    /// <summary>A method and parameter name that no provider has.</summary>
    private const string MissingName = "CP_Nonexistent";

    /// <summary>The predefined local machine key.</summary>
    private const uint LocalMachine = 0x80000002U;

    /// <summary>A service that every Windows version has.</summary>
    private const string ServiceName = "EventLog";

    /// <summary>The longest wait for a native result, in seconds.</summary>
    private const int NativeSeconds = 60;

    /// <summary>The longest wait for a native result.</summary>
    private static readonly TimeSpan NativeTimeout = TimeSpan.FromSeconds(NativeSeconds);

    /// <summary>Verifies the documented CIM types of a native object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecuteQuery_OperatingSystem_ReturnsCimTypesAsync()
    {
        var result = WindowsManagement.Query(WindowsManagement.CimNamespace, "SELECT * FROM Win32_OperatingSystem");
        await Assert.That(result.Error).IsNull();
        var properties = result.Rows[0].Properties;
        await Assert.That(properties["Version"]).IsTypeOf<string>();
        await Assert.That(properties["ProductType"]).IsTypeOf<uint>();
        await Assert.That(properties["OSType"]).IsTypeOf<ushort>();
        await Assert.That(properties["CurrentTimeZone"]).IsTypeOf<short>();
        await Assert.That(properties["TotalVisibleMemorySize"]).IsTypeOf<ulong>();
        await Assert.That(result.Rows[0].Boolean("Primary") == true).IsTrue();
        await Assert.That(properties["MUILanguages"]).IsTypeOf<string?[]>();
        await Assert.That(WmiProjection.Date((string?)properties["LastBootUpTime"])).IsNotNull();
    }

    /// <summary>Verifies the longest and shortest native queries stay inside their budget.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecuteQuery_ShortestBudget_TimesOutAsync()
    {
        var result = WindowsManagement.Query(WindowsManagement.CimNamespace, "SELECT * FROM Win32_Process", TimeSpan.FromTicks(1));
        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.TimedOut);
        await Assert.That(result.Error).IsNotNull();
    }

    /// <summary>Verifies a missing namespace and an invalid query are distinguished.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecuteQuery_InvalidRequests_ReportsStatusAsync()
    {
        var missing = WindowsManagement.Query(@"root\CP_NonexistentNamespace", "SELECT * FROM Win32_OperatingSystem");
        var invalid = WindowsManagement.Query(WindowsManagement.CimNamespace, "SELECT FROM WHERE");

        await Assert.That(missing.Status).IsEqualTo(WmiQueryStatus.Unavailable);
        await Assert.That(missing.Error).IsNotNull();
        await Assert.That(invalid.Status).IsEqualTo(WmiQueryStatus.Failed);
        await Assert.That(invalid.Error).IsNotNull();
    }

    /// <summary>Verifies a provider method receives its input and returns scalar and array output.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvokeMethod_RegistryProvider_ReturnsOutputAsync()
    {
        var output = Invoke(EnumKeyMethod, new() { ["hDefKey"] = LocalMachine, ["sSubKeyName"] = @"SOFTWARE\Microsoft\Windows NT" });

        await Assert.That(output.UInt32("ReturnValue")).IsEqualTo(0U);
        await Assert.That(output.TryGet<string?[]>("sNames", out var names)).IsTrue();
        await Assert.That(Array.Exists(names!, static name => string.Equals(name, "CurrentVersion", StringComparison.OrdinalIgnoreCase))).IsTrue();
    }

    /// <summary>Verifies missing methods and parameters are provider failures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvokeMethod_InvalidRequests_ThrowsAsync()
    {
        await Assert.That(static () => Invoke(MissingName, [])).Throws<WindowsManagementException>();
        await Assert.That(static () => Invoke(MissingName, new() { ["Name"] = string.Empty })).Throws<WindowsManagementException>();
        await Assert.That(static () => Invoke(EnumKeyMethod, new() { [MissingName] = string.Empty })).Throws<WindowsManagementException>();
    }

    /// <summary>Verifies a service method without input, and that unexpected input is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvokeProvider_InterrogateService_ReturnsCodeAsync()
    {
        const string method = "InterrogateService";
        await Assert.That(ServiceTarget.InvokeProvider(ServiceName, method, null, WmiConnection.Open)).IsNotNull();

        var exception = await Assert.That(static () => ServiceTarget.InvokeProvider(ServiceName, method, "Manual", WmiConnection.Open)).Throws<WindowsManagementException>();
        await Assert.That(exception!.HResult).IsEqualTo((int)WBEMSTATUS.WBEM_E_INVALID_METHOD_PARAMETERS);
    }

    /// <summary>Verifies a request for a missing service changes nothing and is not accepted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForName_MissingService_ReportsFailureAsync()
    {
        var result = ServiceTarget.ForName("CP_NonexistentService").Stop();
        await Assert.That(result.IsAccepted).IsFalse();
    }

    /// <summary>Verifies connections and readers tolerate a second disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_Twice_IsSafeAsync()
    {
        var status = WmiApartment.Run(static () =>
        {
            var connection = WmiConnection.Open(WindowsManagement.CimNamespace);
            var reader = connection.ExecuteQuery("SELECT Name FROM Win32_ComputerSystem");
            var read = reader.Read(NativeTimeout);
            reader.Dispose();
            connection.Dispose();
            reader.Dispose();
            connection.Dispose();
            return read.Status;
        });
        await Assert.That(status).IsEqualTo(WmiReadStatus.Row);
    }

    /// <summary>Verifies native events contain the detached instance that changed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserveChanges_LocalTime_EmitsEmbeddedInstanceAsync()
    {
        var observer = new FirstNotification();
        using var subscription = WindowsManagement
            .ObserveChanges(WindowsManagement.CimNamespace, "SELECT * FROM __InstanceModificationEvent WITHIN 1 WHERE TargetInstance ISA 'Win32_LocalTime'")
            .Subscribe(observer);
        var row = await TaskTimeout.WithinAsync(observer.Task, NativeTimeout);

        await Assert.That(row.TryGet<WmiRow>("TargetInstance", out var instance)).IsTrue();
        await Assert.That(instance!.UInt32("Year")).IsNotNull();
    }

    /// <summary>Verifies an unknown event class reaches the observer as a failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserveChanges_UnknownClass_ReportsErrorAsync()
    {
        var observer = new FirstNotification();
        using var subscription = WindowsManagement.ObserveChanges(WindowsManagement.CimNamespace, "SELECT * FROM CP_NonexistentEvent").Subscribe(observer);

        await Assert.That(() => TaskTimeout.WithinAsync(observer.Task, NativeTimeout)).Throws<WindowsManagementException>();
    }

    /// <summary>Verifies a method is only complete when the provider reported its final status.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckCompletion_EachOutcome_ReportsFailureAsync()
    {
        const string method = "Fixture";
        await Assert.That(static () => WmiConnection.CheckCompletion(method, new(0), 0)).ThrowsNothing();

        var pending = await Assert.That(static () => WmiConnection.CheckCompletion(method, new((int)WBEMSTATUS.WBEM_S_TIMEDOUT), 0)).Throws<WindowsManagementException>();
        await Assert.That(pending!.Status).IsEqualTo(WmiQueryStatus.TimedOut);

        var failed = await Assert.That(static () => WmiConnection.CheckCompletion(method, new(0), (int)WBEMSTATUS.WBEM_E_NOT_FOUND)).Throws<WindowsManagementException>();
        await Assert.That(failed!.Status).IsEqualTo(WmiQueryStatus.Unavailable);
    }

    /// <summary>Invokes a registry provider method.</summary>
    /// <param name="method">The method.</param>
    /// <param name="arguments">The input parameters.</param>
    /// <returns>The output parameters.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WmiRow Invoke(string method, Dictionary<string, object> arguments) =>
        WmiApartment.Run(() =>
        {
            using var connection = WmiConnection.Open(WindowsManagement.CimNamespace);
            return connection.InvokeMethod(RegistryClass, method, arguments, NativeTimeout);
        });

    /// <summary>Publishes the first event or failure.</summary>
    private sealed class FirstNotification : IObserver<WmiRow>
    {
        /// <summary>The first notification.</summary>
        private readonly TaskCompletionSource<WmiRow> _first = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the first event, or the failure that came before one.</summary>
        internal Task<WmiRow> Task => _first.Task;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => _first.TrySetCanceled();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => _first.TrySetException(error);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(WmiRow value) => _first.TrySetResult(value);
    }
}
