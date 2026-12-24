// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using WfApiNativeMethods = CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.NativeMethods;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the WFAPI library is found, loaded and called.</summary>
public sealed class CoverageFinalIntegrationNativeTests
{
    /// <summary>The ERROR_INVALID_HANDLE code.</summary>
    private const int InvalidHandleError = 6;

    /// <summary>A library that every process has loaded.</summary>
    private const string WindowsLibrary = "kernel32.dll";

    /// <summary>Verifies that the library name depends on the process architecture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LibraryNameMatchesTheProcessArchitectureAsync()
    {
        await Assert.That(WfApiNativeMethods.GetLibraryName(true)).IsEqualTo("WFAPI64.dll");
        await Assert.That(WfApiNativeMethods.GetLibraryName(false)).IsEqualTo("WFAPI.dll");
    }

#if !NETFRAMEWORK
    /// <summary>Verifies that every function comes from one module and passes its arguments and results unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FunctionsShareOneModuleAndPassTheirArgumentsAsync()
    {
        const uint FlushAndConnect = 0x80000008U;
        using var library = new FakeWfApiLibrary();
        foreach (var function in NativeWfApi.GetFunctions())
        {
            library.Functions.Add(function.Key, function.Value);
        }

        NativeWfApi.Calls.Clear();

        var queried = WfApiNativeMethods.WFQuerySessionInformation(new(One), -1, InfoClasses.SessionTime, out var buffer, out var length);
        var waited = WfApiNativeMethods.WFWaitSystemEvent(new(Two), unchecked((EventMask)FlushAndConnect), out var events);
        WfApiNativeMethods.WFFreeMemory(buffer);
        WfApiNativeMethods.WFFreeMemory(new(FortyThree));

        await Assert.That(queried).IsTrue();
        await Assert.That(buffer).IsEqualTo(new(FortyTwo));
        await Assert.That(length).IsEqualTo(Forty);
        await Assert.That(waited).IsTrue();
        await Assert.That(events).IsEqualTo(EventMask.Connect | EventMask.StateChange);
        await Assert.That(string.Join('|', NativeWfApi.Calls)).IsEqualTo("query 1 -1 27|wait 2 80000008|free 42|free 43");
        await Assert.That(string.Join('|', library.Requests)).IsEqualTo(
            $"load {WfApiNativeMethods.GetLibraryName(Environment.Is64BitProcess)}|WFQuerySessionInformationW|WFWaitSystemEvent|WFFreeMemory");
    }

#endif
    /// <summary>Verifies that a failed function keeps the error code of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedFunctionsKeepTheNativeErrorAsync()
    {
        using var library = new FakeWfApiLibrary();

        var queried = WfApiNativeMethods.WFQuerySessionInformation(IntPtr.Zero, 0, InfoClasses.Version, out _, out _);
        var queryError = Marshal.GetLastWin32Error();
        var error = await Assert.That(static () => WinFrame.WaitSystemEvent(EventMask.All)).Throws<Win32Exception>();

        await Assert.That(queried).IsFalse();
        await Assert.That(queryError).IsEqualTo(InvalidHandleError);
        await Assert.That(error.NativeErrorCode).IsEqualTo(InvalidHandleError);
    }

    /// <summary>Verifies that a replaced library is loaded once and its functions requested again, and that a library is required.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplacedLibraryIsLoadedAgainAsync()
    {
        using var first = new FakeWfApiLibrary();
        WfApiNativeMethods.WFFreeMemory(IntPtr.Zero);
        using var second = new FakeWfApiLibrary();
        WfApiNativeMethods.WFFreeMemory(IntPtr.Zero);
        WfApiNativeMethods.WFFreeMemory(IntPtr.Zero);

        await Assert.That(first.Requests.Count).IsEqualTo(Two);
        await Assert.That(second.Requests.Count).IsEqualTo(Two);
        await Assert.That(static () => WfApiNativeMethods.ExchangeNativeLibrary(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the production adapter loads a library of the system directory, and reports one that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AdapterLoadsFromTheSystemDirectoryAsync()
    {
        var name = $"cp-{Guid.NewGuid():N}.dll";
        var adapter = WfApiNativeMethods.NativeLibraryAdapter.Instance;

        var module = adapter.Load(WindowsLibrary);
        var error = await Assert.That(() => adapter.Load(name)).Throws<DllNotFoundException>();

        await Assert.That(module).IsEqualTo(Kernel32Api.GetModuleHandle(WindowsLibrary));
        await Assert.That(adapter.GetExport(module, "GetCurrentProcess")).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(error.Message).Contains(name);
    }

    /// <summary>Verifies which folders are searched, and in which order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LibraryIsFoundInTheFirstFolderWithADriveAsync()
    {
        var name = $"cp-{Guid.NewGuid():N}.dll";
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"cp-wfapi-{Guid.NewGuid():N}")).FullName;
        var systemFolder = Directory.CreateDirectory(Path.Combine(root, "system")).FullName;
        var citrixFolder = Directory.CreateDirectory(Path.Combine(root, "Citrix folder")).FullName;
        var lastFolder = Directory.CreateDirectory(Path.Combine(root, "last")).FullName;
        try
        {
            CreateEmptyFile(Path.Combine(citrixFolder, name));
            CreateEmptyFile(Path.Combine(lastFolder, name));
            CreateEmptyFile(name);
            var expected = Path.Combine(citrixFolder, name);

            await Assert.That(WfApiNativeMethods.FindLibrary(name, systemFolder, null)).IsNull();
            await Assert.That(WfApiNativeMethods.FindLibrary(name, systemFolder, @";.;\;C:")).IsNull();
            await Assert.That(WfApiNativeMethods.FindLibrary(name, systemFolder, $".; \"{citrixFolder}\\\" ;{lastFolder}")).IsEqualTo(expected);
            await Assert.That(WfApiNativeMethods.FindLibrary(name, lastFolder, citrixFolder)).IsEqualTo(Path.Combine(lastFolder, name));
        }
        finally
        {
            File.Delete(name);
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Creates an empty file.</summary>
    /// <param name="path">The path of the file.</param>
    private static void CreateEmptyFile(string path)
    {
        using var file = File.Create(path);
        file.SetLength(0);
    }

#if !NETFRAMEWORK
    /// <summary>Implements the WFAPI functions with the types of their C declarations.</summary>
    private static unsafe class NativeWfApi
    {
        /// <summary>The events WF_EVENT_CONNECT and WF_EVENT_STATECHANGE.</summary>
        private const uint ConnectedEvents = 0x88U;

        /// <summary>Gets the calls with their arguments.</summary>
        internal static List<string> Calls { get; } = [];

        /// <summary>Gets the functions by the name of their export.</summary>
        /// <returns>The addresses of the functions.</returns>
        internal static Dictionary<string, IntPtr> GetFunctions() => new(StringComparer.Ordinal)
        {
            ["WFQuerySessionInformationW"] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, uint, int, IntPtr*, uint*, int>)&Query,
            ["WFWaitSystemEvent"] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, uint, uint*, int>)&Wait,
            ["WFFreeMemory"] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, void>)&Free,
        };

        /// <summary>Answers a query.</summary>
        /// <param name="server">The server handle.</param>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="infoClass">The information class.</param>
        /// <param name="buffer">Receives a fixed address.</param>
        /// <param name="length">Receives a fixed number of bytes.</param>
        /// <returns>A value other than zero for success.</returns>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Query(IntPtr server, uint sessionId, int infoClass, IntPtr* buffer, uint* length)
        {
            Calls.Add($"query {server} {unchecked((int)sessionId)} {infoClass}");
            *buffer = new(FortyTwo);
            *length = Forty;
            return FortyTwo;
        }

        /// <summary>Answers a wait.</summary>
        /// <param name="server">The server handle.</param>
        /// <param name="mask">The requested events.</param>
        /// <param name="events">Receives the events.</param>
        /// <returns>A value other than zero for success.</returns>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Wait(IntPtr server, uint mask, uint* events)
        {
            Calls.Add($"wait {server} {mask:X8}");
            *events = ConnectedEvents;
            return 1;
        }

        /// <summary>Records released memory.</summary>
        /// <param name="memory">The memory.</param>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static void Free(IntPtr memory) => Calls.Add($"free {memory}");
    }
#endif
    /// <summary>Plays the WFAPI library with functions of Windows or with other native functions.</summary>
    private sealed class FakeWfApiLibrary : WfApiNativeMethods.INativeLibrary, IDisposable
    {
        /// <summary>The replaced library.</summary>
        private readonly WfApiNativeMethods.INativeLibrary _previous;

        /// <summary>Initializes a new instance of the <see cref="FakeWfApiLibrary"/> class and uses it.</summary>
        internal FakeWfApiLibrary() => _previous = WfApiNativeMethods.ExchangeNativeLibrary(this);

        /// <summary>Gets the requested library and exports.</summary>
        internal List<string> Requests { get; } = [];

        /// <summary>Gets the native functions that are used instead of the functions of Windows.</summary>
        internal Dictionary<string, IntPtr> Functions { get; } = [with(StringComparer.Ordinal)];

        /// <inheritdoc />
        public void Dispose() => _ = WfApiNativeMethods.ExchangeNativeLibrary(_previous);

        /// <inheritdoc />
        public IntPtr Load(string libraryName)
        {
            Requests.Add($"load {libraryName}");
            return NativeLibrary.Load(WindowsLibrary);
        }

        /// <inheritdoc />
        /// <remarks>The functions of Windows have the same number of arguments with the same sizes. They refuse the handle zero, and LocalFree ignores it.</remarks>
        public IntPtr GetExport(IntPtr module, string exportName)
        {
            Requests.Add(exportName);
            return Functions.TryGetValue(exportName, out var function) ? function : NativeLibrary.GetExport(module, exportName switch
            {
                "WFQuerySessionInformationW" => "LockFile",
                "WFWaitSystemEvent" => "SetHandleInformation",
                "WFFreeMemory" => "LocalFree",
                _ => exportName,
            });
        }
    }
}
