// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the buffers, access rights, and sizes that the Kernel32 and PSAPI wrappers pass to Windows.</summary>
public sealed class Kernel32BufferTests
{
    /// <summary>Defines the Win32 result for a buffer that is too small.</summary>
    private const int ErrorInsufficientBuffer = 122;

    /// <summary>Defines the Win32 result for an invalid handle.</summary>
    private const int ErrorInvalidHandle = 6;

    /// <summary>Defines the length of a path that needs a larger buffer.</summary>
    private const int LongPathLength = 600;

    /// <summary>Defines the capacity of the first path buffer.</summary>
    private const int FirstCapacity = 512;

    /// <summary>Defines the capacity of the second path buffer.</summary>
    private const int SecondCapacity = 4096;

    /// <summary>Defines the capacity of the largest path buffer.</summary>
    private const int LastCapacity = 32_768;

    /// <summary>Defines a package full name.</summary>
    private const string PackageFullName = "CP.Reactive.Windows_1.0.0.0_x64__0123456789abc";

    /// <summary>Defines a synthetic process handle.</summary>
    private static readonly IntPtr ProcessHandle = new(77);

    /// <summary>Verifies the retry that reads the path of an elevated process asks for limited rights.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProcessPath_FirstOpenDenied_RetriesWithLimitedRightsAsync()
    {
        const string ProcessPath = @"C:\Windows\elevated.exe";
        List<ProcessAccessRights> requestedRights = [];
        List<IntPtr> closedHandles = [];
        var operations = CreateOperations();
        operations.OpenProcess = (rights, _, _) =>
        {
            requestedRights.Add(rights);
            return rights == ProcessAccessRights.QueryLimitedInformation ? ProcessHandle : IntPtr.Zero;
        };
        operations.CloseHandle = handle =>
        {
            closedHandles.Add(handle);
            return true;
        };
        SetFullProcessPath(operations, ProcessPath, []);

        using var scope = Kernel32Api.OverrideOperationsForTesting(operations);
        var path = Kernel32Api.GetProcessPath(Ten);

        await Assert.That(path).IsEqualTo(ProcessPath);
        await Assert.That(requestedRights.Count).IsEqualTo(Two);
        await Assert.That(requestedRights[0]).IsEqualTo(ProcessAccessRights.VirtualMemoryRead | ProcessAccessRights.QueryInformation);
        await Assert.That(requestedRights[1]).IsEqualTo(ProcessAccessRights.QueryLimitedInformation);
        await Assert.That(closedHandles.Count).IsEqualTo(1);
        await Assert.That(closedHandles[0]).IsEqualTo(ProcessHandle);
    }

    /// <summary>Verifies a process that allows full queries is opened once and reports its module path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProcessPath_ReadableProcess_ReturnsModulePathAsync()
    {
        const string ProcessPath = @"C:\Windows\readable.exe";
        List<ProcessAccessRights> requestedRights = [];
        var operations = CreateOperations();
        operations.OpenProcess = (rights, _, _) =>
        {
            requestedRights.Add(rights);
            return ProcessHandle;
        };

        string path;
        using (Kernel32Api.OverrideOperationsForTesting(operations))
        using (OverrideFileNames(ProcessPath, []))
        {
            path = Kernel32Api.GetProcessPath(Ten);
        }

        await Assert.That(path).IsEqualTo(ProcessPath);
        await Assert.That(requestedRights.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a process path that does not fit the first buffer is read completely.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetProcessPath_LongImageName_RetriesWithLargerBufferAsync()
    {
        string longPath = new('p', LongPathLength);
        List<int> capacities = [];
        var operations = CreateOperations();
        operations.OpenProcess = static (rights, _, _) => rights == ProcessAccessRights.QueryLimitedInformation ? ProcessHandle : IntPtr.Zero;
        SetFullProcessPath(operations, longPath, capacities);

        using var scope = Kernel32Api.OverrideOperationsForTesting(operations);
        var path = Kernel32Api.GetProcessPath(Ten);

        await Assert.That(path).IsEqualTo(longPath);
        await Assert.That(string.Join(",", capacities)).IsEqualTo($"{FirstCapacity},{SecondCapacity}");
    }

    /// <summary>Verifies truncated module and image names are read again with a larger buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PsApi_LongFileNames_RetryWithLargerBufferAsync()
    {
        string longPath = new('m', LongPathLength);
        List<int> capacities = [];
        string modulePath;
        string imagePath;
        using (OverrideFileNames(longPath, capacities))
        {
            modulePath = PsApi.GetModuleFilename(ProcessHandle, IntPtr.Zero);
            imagePath = PsApi.GetProcessImageFileName(ProcessHandle);
        }

        await Assert.That(modulePath).IsEqualTo(longPath);
        await Assert.That(imagePath).IsEqualTo(longPath);
        await Assert.That(string.Join(",", capacities)).IsEqualTo($"{FirstCapacity},{SecondCapacity},{FirstCapacity},{SecondCapacity}");
    }

    /// <summary>Verifies the text reader retries only while the text is truncated and stops at the largest path size.</summary>
    /// <param name="length">The length of the native text.</param>
    /// <param name="error">The Win32 error of a failed read.</param>
    /// <param name="fails">Whether the native function fails instead of truncating.</param>
    /// <param name="expectedCalls">The expected number of reads.</param>
    /// <param name="returnsText">Whether the text is expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(510, 0, false, 1, true)]
    [Arguments(511, 0, false, 2, true)]
    [Arguments(600, 122, true, 2, true)]
    [Arguments(600, 5, true, 1, false)]
    [Arguments(5000, 0, false, 3, true)]
    [Arguments(40_000, 0, false, 3, false)]
    [Arguments(40_000, 122, true, 3, false)]
    [Arguments(0, 0, false, 1, false)]
    public async Task NativeTextBuffer_ReadGrowing_StopsAtExpectedCapacityAsync(int length, int error, bool fails, int expectedCalls, bool returnsText)
    {
        string text = new('t', length);
        List<int> capacities = [];
        var result = ReadGrowing(text, error, fails, capacities);

        await Assert.That(result).IsEqualTo(returnsText ? text : null);
        await Assert.That(capacities.Count).IsEqualTo(expectedCalls);
        await Assert.That(capacities[0]).IsEqualTo(FirstCapacity);
        await Assert.That(capacities[capacities.Count - 1]).IsLessThanOrEqualTo(LastCapacity);
    }

    /// <summary>Verifies text is read up to its terminating null.</summary>
    /// <param name="buffer">The buffer content.</param>
    /// <param name="expected">The expected text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("abc", "abc")]
    [Arguments("ab\0c", "ab")]
    [Arguments("\0", "")]
    public async Task NativeTextBuffer_ReadNullTerminated_StopsAtNullAsync(string buffer, string expected) =>
        await Assert.That(NativeTextBuffer.ReadNullTerminated(buffer.AsSpan())).IsEqualTo(expected);

    /// <summary>Verifies a device path maps only to the drive with exactly the same device name.</summary>
    /// <param name="imagePath">The native image path.</param>
    /// <param name="expected">The expected Win32 path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"\Device\HarddiskVolume1\app.exe", @"C:\app.exe")]
    [Arguments(@"\Device\HarddiskVolume10\app.exe", @"D:\app.exe")]
    [Arguments(@"\Device\HarddiskVolume1", null)]
    [Arguments(@"\Device\Mup\server\share\app.exe", null)]
    public async Task GetProcessPath_DosDevice_MapsWholeDeviceNameAsync(string imagePath, string expected)
    {
        var operations = CreateOperations();
        operations.GetLogicalDrives = static () => ["B:\\", "C:\\", "D:\\"];
        operations.OpenProcess = static (rights, _, _) => rights == ProcessAccessRights.QueryLimitedInformation ? ProcessHandle : IntPtr.Zero;
        SetDosDevices(operations);

        string path;
        using (Kernel32Api.OverrideOperationsForTesting(operations))
        using (OverrideFileNames(imagePath, []))
        {
            path = Kernel32Api.GetProcessPath(Ten);
        }

        await Assert.That(path).IsEqualTo(expected);
    }

    /// <summary>Verifies the package-name query never offers more characters than the builder holds.</summary>
    /// <param name="requestedLength">The length that the caller passes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1024)]
    [Arguments(-1)]
    public async Task GetPackageFullName_LengthAboveCapacity_IsLimitedAsync(int requestedLength)
    {
        var receivedLength = 0;
        var operations = CreateOperations();
        SetPackageName(operations, length => receivedLength = length);
        StringBuilder shortName = new();
        StringBuilder longName = new(PackageFullName.Length + 1);

        using var scope = Kernel32Api.OverrideOperationsForTesting(operations);
        var shortLength = requestedLength;
        var shortResult = Kernel32Api.GetPackageFullName(ProcessHandle, ref shortLength, shortName);

        await Assert.That(receivedLength).IsEqualTo(shortName.Capacity);
        await Assert.That(shortResult).IsEqualTo(ErrorInsufficientBuffer);
        await Assert.That(shortLength).IsEqualTo(PackageFullName.Length + 1);

        var longLength = longName.Capacity;
        var longResult = Kernel32Api.GetPackageFullName(ProcessHandle, ref longLength, longName);

        await Assert.That(longResult).IsEqualTo(0);
        await Assert.That(longName.ToString()).IsEqualTo(PackageFullName);
    }

    /// <summary>Verifies the current package name has no terminating null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentPackageFullName_ReturnsNameWithoutTerminatorAsync()
    {
        string name;
        using (OverrideCurrentPackage(ErrorInsufficientBuffer, PackageFullName.Length + 1, 0))
        {
            name = PackageInfo.CurrentPackageFullName;
        }

        await Assert.That(name).IsEqualTo(PackageFullName);
    }

    /// <summary>Verifies every failed package query means that there is no package name.</summary>
    /// <param name="sizingResult">The result of the sizing call.</param>
    /// <param name="length">The length that the sizing call reports.</param>
    /// <param name="readResult">The result of the reading call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(6, 47, 0)]
    [Arguments(15_700, 47, 0)]
    [Arguments(0, 47, 0)]
    [Arguments(122, 0, 0)]
    [Arguments(122, 47, 6)]
    public async Task CurrentPackageFullName_FailedQuery_ReturnsNullAsync(int sizingResult, int length, int readResult)
    {
        string name;
        bool isRunningOnUwp;
        using (OverrideCurrentPackage(sizingResult, length, readResult))
        {
            name = PackageInfo.CurrentPackageFullName;
            isRunningOnUwp = PackageInfo.IsRunningOnUwp;
        }

        await Assert.That(name).IsNull();
        await Assert.That(isRunningOnUwp).IsFalse();
    }

    /// <summary>Verifies the size of a global memory object is not truncated.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GlobalSize_LargeObject_IsReportedOrRejectedAsync()
    {
        const uint LargeSize = 3_221_225_472U;
        var operations = CreateOperations();
        operations.GlobalSize = static handle => handle == ProcessHandle ? LargeSize : (uint)Twelve;

        using var scope = Kernel32Api.OverrideOperationsForTesting(operations);

        await Assert.That(Kernel32Api.GlobalSizeNative(ProcessHandle)).IsEqualTo(LargeSize);
        await Assert.That(static () => Kernel32Api.GlobalSize(ProcessHandle)).Throws<OverflowException>();
        await Assert.That(Kernel32Api.GlobalSize(IntPtr.Zero)).IsEqualTo(Twelve);
    }

    /// <summary>Verifies the console and global memory calls forward their arguments and results.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FreeConsoleAndGlobalFree_ForwardToWindowsAsync()
    {
        var hasConsole = true;
        var operations = CreateOperations();
        operations.FreeConsole = () =>
        {
            var wasAttached = hasConsole;
            hasConsole = false;
            return wasAttached;
        };
        operations.GlobalFree = static handle => handle == ProcessHandle ? IntPtr.Zero : handle;

        using var scope = Kernel32Api.OverrideOperationsForTesting(operations);

        await Assert.That(Kernel32Api.FreeConsole()).IsTrue();
        await Assert.That(Kernel32Api.FreeConsole()).IsFalse();
        await Assert.That(Kernel32Api.GlobalFree(ProcessHandle)).IsEqualTo(IntPtr.Zero);
        await Assert.That(Kernel32Api.GlobalFree(new(ErrorInvalidHandle))).IsEqualTo(new(ErrorInvalidHandle));
    }

    /// <summary>Verifies the native global memory functions on Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GlobalMemory_AllocateMeasureAndFree_Async()
    {
        const int Bytes = 4096;
        var handle = Kernel32Api.GlobalAlloc(GlobalMemorySettings.Movable, new(Bytes));
        var size = Kernel32Api.GlobalSize(handle);
        var nativeSize = Kernel32Api.GlobalSizeNative(handle);
        var freed = Kernel32Api.GlobalFree(handle);

        await Assert.That(handle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(size).IsGreaterThanOrEqualTo(Bytes);
        await Assert.That((int)nativeSize).IsEqualTo(size);
        await Assert.That(freed).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Creates operations for a process that cannot be opened.</summary>
    /// <returns>The operations.</returns>
    private static unsafe Kernel32Operations CreateOperations() => new()
    {
        SetDefaultDllDirectories = static _ => true,
        SetDllDirectory = static _ => true,
        AllocConsole = static () => true,
        AttachConsole = static _ => true,
        CloseHandle = static _ => true,
        OpenProcess = static (_, _, _) => IntPtr.Zero,
        QueryDosDevice = static (_, _, _) => 0,
        QueryFullProcessImageName = static (IntPtr _, uint _, char* _, ref int _) => false,
        GetVersionEx = static _ => false,
        GetPackageFullName = static (IntPtr _, ref int _, char* _) => ErrorInvalidHandle,
        GetLastError = static () => 0,
    };

    /// <summary>Configures the full image name of a process.</summary>
    /// <param name="operations">The operations to configure.</param>
    /// <param name="path">The image name.</param>
    /// <param name="capacities">Receives the capacity of every buffer.</param>
    private static unsafe void SetFullProcessPath(Kernel32Operations operations, string path, List<int> capacities)
    {
        operations.GetLastError = static () => ErrorInsufficientBuffer;
        operations.QueryFullProcessImageName = (IntPtr _, uint _, char* buffer, ref int size) =>
        {
            capacities.Add(size);
            if (size <= path.Length)
            {
                return false;
            }

            size = Copy(path, buffer, size);
            return true;
        };
    }

    /// <summary>Configures the device names of three drives, of which the first has no device.</summary>
    /// <param name="operations">The operations to configure.</param>
    private static void SetDosDevices(Kernel32Operations operations)
    {
        unsafe
        {
            operations.QueryDosDevice = static (deviceName, buffer, size) => deviceName switch
            {
                "C:" => Copy("\\Device\\HarddiskVolume1\0\\Device\\Previous\0\0", buffer, size),
                "D:" => Copy("\\Device\\HarddiskVolume10\0\0", buffer, size),
                _ => 0,
            };
        }
    }

    /// <summary>Configures the package name of a process.</summary>
    /// <param name="operations">The operations to configure.</param>
    /// <param name="onLength">Called with the length that the native function receives.</param>
    private static unsafe void SetPackageName(Kernel32Operations operations, Action<int> onLength) =>
        operations.GetPackageFullName = (IntPtr _, ref int length, char* buffer) =>
        {
            onLength(length);
            var fits = length > PackageFullName.Length;
            length = fits ? Copy(PackageFullName + '\0', buffer, length) : PackageFullName.Length + 1;
            return fits ? 0 : ErrorInsufficientBuffer;
        };

    /// <summary>Overrides the PSAPI file names with functions that truncate to the buffer.</summary>
    /// <param name="path">The file name.</param>
    /// <param name="capacities">Receives the capacity of every buffer.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    private static IDisposable OverrideFileNames(string path, List<int> capacities)
    {
        unsafe
        {
            return PsApi.OverrideOperationsForTesting(
                static _ => 0,
                (_, _, buffer, size) =>
                {
                    capacities.Add(size);
                    return Copy(path, buffer, size - 1);
                },
                (_, buffer, size) =>
                {
                    capacities.Add(size);
                    return Copy(path, buffer, size - 1);
                });
        }
    }

    /// <summary>Overrides the package identity of the current process.</summary>
    /// <param name="sizingResult">The result of the sizing call.</param>
    /// <param name="length">The length that the sizing call reports.</param>
    /// <param name="readResult">The result of the reading call.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe IDisposable OverrideCurrentPackage(int sizingResult, int length, int readResult) =>
        PackageInfo.OverrideOperationsForTesting(
            static (_, _, _, _) => true,
            (ref int nameLength, char* buffer) =>
            {
                if (buffer is null)
                {
                    nameLength = length;
                    return sizingResult;
                }

                nameLength = Copy(PackageFullName + '\0', buffer, nameLength);
                return readResult;
            });

    /// <summary>Reads text through a function that truncates or fails when the buffer is too small.</summary>
    /// <param name="text">The native text.</param>
    /// <param name="error">The Win32 error of a failed read.</param>
    /// <param name="fails">Whether the function fails instead of truncating.</param>
    /// <param name="capacities">Receives the capacity of every buffer.</param>
    /// <returns>The text, or null.</returns>
    private static string ReadGrowing(string text, int error, bool fails, List<int> capacities)
    {
        unsafe
        {
            return NativeTextBuffer.ReadGrowing(
                (buffer, capacity) =>
                {
                    capacities.Add(capacity);
                    return fails && text.Length >= capacity ? 0 : Copy(text, buffer, capacity - 1);
                },
                () => error);
        }
    }

    /// <summary>Copies as much text as a native buffer can hold.</summary>
    /// <param name="value">The text.</param>
    /// <param name="buffer">The native buffer.</param>
    /// <param name="capacity">The buffer capacity.</param>
    /// <returns>The number of copied characters.</returns>
    private static unsafe int Copy(string value, char* buffer, int capacity)
    {
        var length = Math.Min(value.Length, capacity);
        value.AsSpan(0, length).CopyTo(new(buffer, length));
        return length;
    }
}
