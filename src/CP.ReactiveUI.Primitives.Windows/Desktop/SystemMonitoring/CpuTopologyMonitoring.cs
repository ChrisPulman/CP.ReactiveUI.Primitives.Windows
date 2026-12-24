// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using Windows.Win32.Foundation;
using Windows.Win32.System.SystemInformation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Explicitly captures Windows CPU-set topology without adding work to utilization polling.</summary>
public static class CpuTopologyMonitoring
{
    /// <summary>The number of reads permitted after the size query when the topology changes during capture.</summary>
    private const int MaximumAttempts = 4;

    /// <summary>Captures all system CPU sets, or an independent unavailable or failed result.</summary>
    /// <returns>The topology and capture status. Windows versions without CPU-set APIs are unavailable.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MonitoringResult<CpuTopologySnapshot> Capture() => Capture(QueryNative);

    /// <summary>Captures the CPU sets that a query reports.</summary>
    /// <param name="query">Reads the native records.</param>
    /// <returns>The topology and capture status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static MonitoringResult<CpuTopologySnapshot> Capture(CpuSetQuery query) =>
        MonitoringResult<CpuTopologySnapshot>.Capture(() => CaptureSupported(query));

    /// <summary>Parses native variable-length records, skipping unknown record types.</summary>
    /// <param name="buffer">The copied native records.</param>
    /// <returns>The copied read-only topology.</returns>
    /// <exception cref="InvalidDataException">A record is truncated or has an invalid size.</exception>
    internal static unsafe CpuTopologySnapshot Parse(ReadOnlySpan<byte> buffer)
    {
        const int headerSize = 8;
        var cpuSetSize = sizeof(SYSTEM_CPU_SET_INFORMATION);
        var sets = new List<CpuSetInfo>();
        var offset = 0;
        while (offset < buffer.Length)
        {
            var remaining = buffer.Length - offset;
            if (remaining < headerSize)
            {
                throw new InvalidDataException("The CPU-set record header is truncated.");
            }

            var size = BinaryPrimitives.ReadUInt32LittleEndian(buffer.Slice(offset));
            var type = MemoryMarshal.Read<CPU_SET_INFORMATION_TYPE>(buffer.Slice(offset + sizeof(uint)));
            if (size < headerSize || size > remaining)
            {
                throw new InvalidDataException("The CPU-set record size exceeds its buffer or header.");
            }

            if (type == CPU_SET_INFORMATION_TYPE.CpuSetInformation)
            {
                if (size < cpuSetSize)
                {
                    throw new InvalidDataException("The CPU-set record is truncated.");
                }

                var native = MemoryMarshal.Read<SYSTEM_CPU_SET_INFORMATION>(buffer.Slice(offset));
                var set = native.Anonymous.CpuSet;
                sets.Add(new CpuSetInfo
                {
                    Id = set.Id,
                    GroupNumber = set.Group,
                    LogicalProcessorIndex = set.LogicalProcessorIndex,
                    CoreIndex = set.CoreIndex,
                    LastLevelCacheIndex = set.LastLevelCacheIndex,
                    NumaNodeIndex = set.NumaNodeIndex,
                    EfficiencyClass = set.EfficiencyClass,
                    IsParked = set.Parked,
                });
            }

            offset += (int)size;
        }

        return new CpuTopologySnapshot { Timestamp = TimeProvider.System.GetUtcNow(), CpuSets = sets.AsReadOnly() };
    }

    /// <summary>Queries the CPU sets and reports a missing API as unsupported.</summary>
    /// <param name="query">Reads the native records.</param>
    /// <returns>The captured CPU sets.</returns>
    /// <exception cref="NotSupportedException">Windows does not expose CPU sets.</exception>
    private static CpuTopologySnapshot CaptureSupported(CpuSetQuery query)
    {
        try
        {
            return CaptureRecords(query);
        }
        catch (EntryPointNotFoundException error)
        {
            throw new NotSupportedException("This Windows version does not expose CPU sets.", error);
        }
        catch (DllNotFoundException error)
        {
            throw new NotSupportedException("Windows CPU-set APIs are unavailable.", error);
        }
    }

    /// <summary>Reads the variable-sized records, starting with a size query and growing the buffer when the topology changes.</summary>
    /// <param name="query">Reads the native records.</param>
    /// <returns>The copied CPU-set topology.</returns>
    /// <exception cref="InvalidDataException">The native buffer size is invalid.</exception>
    /// <exception cref="NotSupportedException">The native API is unsupported.</exception>
    /// <exception cref="NativeWin32Exception">The topology could not be captured.</exception>
    private static CpuTopologySnapshot CaptureRecords(CpuSetQuery query)
    {
        var buffer = Array.Empty<byte>();
        for (var attempt = 0; attempt <= MaximumAttempts; attempt++)
        {
            if (query(buffer, out var length, out var error))
            {
                return length <= buffer.Length
                    ? Parse(buffer.AsSpan(0, (int)length))
                    : throw new InvalidDataException("The CPU-set API returned an invalid buffer length.");
            }

            if (error != (int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER)
            {
                throw CreateNativeError(error);
            }

            if (length > int.MaxValue)
            {
                throw new InvalidDataException("The CPU-set buffer is too large.");
            }

            buffer = new byte[(int)length];
        }

        throw new NativeWin32Exception((int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER);
    }

    /// <summary>Classifies unsupported API results separately from native failures.</summary>
    /// <param name="error">The Windows error code.</param>
    /// <returns>The exception for the error code.</returns>
    private static Exception CreateNativeError(int error) =>
        error is (int)WIN32_ERROR.ERROR_NOT_SUPPORTED or (int)WIN32_ERROR.ERROR_CALL_NOT_IMPLEMENTED
            ? new NotSupportedException("Windows CPU-set information is unsupported.")
            : new NativeWin32Exception(error);

    /// <summary>Reads the CPU-set records of this computer.</summary>
    /// <param name="buffer">The destination, which is empty for a size query.</param>
    /// <param name="length">Receives the required or written length in bytes.</param>
    /// <param name="error">Receives the Windows error code of a failed call.</param>
    /// <returns><see langword="true"/> when the records fit into the buffer.</returns>
    private static unsafe bool QueryNative(Span<byte> buffer, out uint length, out int error)
    {
        uint returned = 0;
        fixed (byte* pointer = buffer)
        {
            var succeeded = Kernel32Api.QuerySystemCpuSets(pointer, (uint)buffer.Length, &returned);
            error = Marshal.GetLastWin32Error();
            length = returned;
            return succeeded;
        }
    }
}
