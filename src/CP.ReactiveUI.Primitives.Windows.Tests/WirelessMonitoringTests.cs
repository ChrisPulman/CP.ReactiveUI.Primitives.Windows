// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif
using Windows.Win32.NetworkManagement.WiFi;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the Wi-Fi functions of this computer, which often has no adapter, no Wi-Fi service, or not even the library.</summary>
#if NETFRAMEWORK
public sealed class WirelessMonitoringTests
#else
public sealed partial class WirelessMonitoringTests
#endif
{
    /// <summary>The name of a profile that does not exist.</summary>
    private const string Profile = "No such profile";

    /// <summary>The number of bytes that the test allocates.</summary>
    private const int MemorySize = 16;

    /// <summary>Verifies the adapters can be read once and at an interval.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_ThisComputer_IsReadAsync()
    {
        var (interfaces, error) = HardwareCall.Try(WirelessMonitoring.Capture);
        await Assert.That(interfaces is null).IsEqualTo(error is not null);
        await Assert.That(Array.TrueForAll<WirelessInterface>([.. interfaces ?? []], static item => item.Id != Guid.Empty)).IsTrue();

        var observer = new WaitingObserver<IReadOnlyList<WirelessInterface>>();
        using var subscription = WirelessMonitoring.Observe(TimeSpan.FromSeconds(1)).Subscribe(observer);

        await Assert.That(SpinWait.SpinUntil(() => observer.Values.Length > 0 || observer.Error is not null, TimeSpan.FromSeconds(Thirty))).IsTrue();
    }

    /// <summary>Verifies the changes can be observed, or the stream reports that there is no Wi-Fi service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChanges_ThisComputer_RegistersOrReportsAsync()
    {
        var observer = new WaitingObserver<WirelessChange>();

        using (WirelessMonitoring.ObserveChanges().Subscribe(observer))
        {
            await Assert.That(observer.Error is null or NotSupportedException or NativeWin32Exception).IsTrue();
        }
    }

    /// <summary>Verifies an unknown adapter is reported by every command, or the missing Wi-Fi service is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Commands_UnknownAdapter_ThrowAsync()
    {
        var id = Guid.NewGuid();
        Action[] commands =
        [
            () => WirelessMonitoring.GetNetworks(id),
            () => WirelessMonitoring.GetProfiles(id),
            () => WirelessMonitoring.Scan(id),
            () => WirelessMonitoring.Connect(id, Profile),
            () => WirelessMonitoring.Disconnect(id),
        ];

        foreach (var command in commands)
        {
            var error = await Assert.That(command).ThrowsException();
            TestLogging.Write($"{error!.GetType().Name}: {error.Message}");
            await Assert.That(error is NotSupportedException or NativeWin32Exception).IsTrue();
        }
    }

    /// <summary>Verifies the native functions reject a connection that is not open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeFunctions_ClosedConnection_ReportErrorsAsync()
    {
        var api = WindowsWirelessApi.Instance;
        Func<uint>[] functions =
        [
            () => api.Close(IntPtr.Zero),
            () => EnumerateInterfaces(api),
            () => QueryConnection(api),
            () => GetNetworks(api),
            () => GetProfiles(api),
            () => api.Scan(IntPtr.Zero, Guid.Empty),
            () => api.Connect(IntPtr.Zero, Guid.Empty, Profile),
            () => api.Disconnect(IntPtr.Zero, Guid.Empty),
            () => api.Register(IntPtr.Zero, IntPtr.Zero),
        ];

        await Assert.That(Array.TrueForAll(functions, static function => Run(function) != 0)).IsTrue();
    }

    /// <summary>Verifies the memory of the Wi-Fi functions is freed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Free_ReleasesMemoryAsync()
    {
        IntPtr memory = default;
        var allocated = Run(() =>
        {
            memory = NativeMethods.WlanAllocateMemory(MemorySize);
            return memory == default ? 1U : 0U;
        });
        var freed = Run(() => Free(memory));

        await Assert.That(allocated is null or 0).IsTrue();
        await Assert.That(freed).IsEqualTo(allocated);
    }

    /// <summary>Calls a function of the Wi-Fi library.</summary>
    /// <param name="function">The function.</param>
    /// <returns>The error code, or null when this installation of Windows does not have the library.</returns>
    private static uint? Run(Func<uint> function)
    {
        try
        {
            return function();
        }
        catch (DllNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Frees memory.</summary>
    /// <param name="memory">The memory.</param>
    /// <returns>Always zero, because the native function has no result.</returns>
    private static unsafe uint Free(IntPtr memory)
    {
        WindowsWirelessApi.Instance.Free((void*)memory);
        return 0;
    }

    /// <summary>Lists the adapters without a connection to the service.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <returns>The error code.</returns>
    private static unsafe uint EnumerateInterfaces(WindowsWirelessApi api)
    {
        WLAN_INTERFACE_INFO_LIST* list = null;
        return api.EnumerateInterfaces(IntPtr.Zero, &list);
    }

    /// <summary>Reads the network of an adapter without a connection to the service.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <returns>The error code.</returns>
    private static unsafe uint QueryConnection(WindowsWirelessApi api)
    {
        WLAN_CONNECTION_ATTRIBUTES* connection = null;
        return api.QueryConnection(IntPtr.Zero, Guid.Empty, &connection);
    }

    /// <summary>Lists the networks without a connection to the service.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <returns>The error code.</returns>
    private static unsafe uint GetNetworks(WindowsWirelessApi api)
    {
        WLAN_AVAILABLE_NETWORK_LIST* list = null;
        return api.GetNetworks(IntPtr.Zero, Guid.Empty, &list);
    }

    /// <summary>Lists the profiles without a connection to the service.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <returns>The error code.</returns>
    private static unsafe uint GetProfiles(WindowsWirelessApi api)
    {
        WLAN_PROFILE_INFO_LIST* list = null;
        return api.GetProfiles(IntPtr.Zero, Guid.Empty, &list);
    }

    /// <summary>Contains the native entry point that allocates memory of the Wi-Fi library.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Allocates memory.</summary>
        /// <param name="size">The size in bytes.</param>
        /// <returns>The memory, or zero.</returns>
#if NETFRAMEWORK
        [DllImport("wlanapi")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr WlanAllocateMemory(uint size);
#else
        [LibraryImport("wlanapi")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr WlanAllocateMemory(uint size);
#endif
    }
}
