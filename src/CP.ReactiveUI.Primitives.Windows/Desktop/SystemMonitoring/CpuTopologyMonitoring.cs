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
    /// <summary>The number of attempts permitted when the topology changes during capture.</summary>
    private const int MaximumAttempts = 4;

    /// <summary>Captures all system CPU sets, or an independent unavailable or failed result.</summary>
    /// <returns>The topology and capture status. Windows versions without CPU-set APIs are unavailable.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MonitoringResult<CpuTopologySnapshot> Capture() => MonitoringResult<CpuTopologySnapshot>.Capture(CaptureNative);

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

    /// <summary>Queries the native API with bounded retries for concurrent topology changes.</summary>
    /// <returns>The captured CPU sets.</returns>
    /// <exception cref="NotSupportedException">Windows does not expose CPU sets.</exception>
    /// <exception cref="NativeWin32Exception">Windows fails to capture CPU sets.</exception>
    /// <exception cref="InvalidDataException">Windows returns an invalid buffer size.</exception>
    private static CpuTopologySnapshot CaptureNative()
    {
        try
        {
            return CaptureNativeCore();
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

    /// <summary>Reads the variable-sized native topology with bounded buffer retries.</summary>
    /// <returns>The copied CPU-set topology.</returns>
    /// <exception cref="InvalidDataException">The native buffer size is invalid.</exception>
    /// <exception cref="NativeWin32Exception">The topology could not be captured.</exception>
    private static unsafe CpuTopologySnapshot CaptureNativeCore()
    {
        uint required = 0;
        var success = Kernel32Api.QuerySystemCpuSets(null, 0, &required);
        var error = Marshal.GetLastWin32Error();
        if (!success && error != (int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER)
        {
            ThrowNativeError(error);
        }

        for (var attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            if (required > int.MaxValue)
            {
                throw new InvalidDataException("The CPU-set buffer is too large.");
            }

            var buffer = new byte[(int)required];
            uint returned = 0;
            fixed (byte* pointer = buffer)
            {
                success = Kernel32Api.QuerySystemCpuSets(pointer, required, &returned);
                error = Marshal.GetLastWin32Error();
            }

            if (success)
            {
                if (returned > buffer.Length)
                {
                    throw new InvalidDataException("The CPU-set API returned an invalid buffer length.");
                }

                return Parse(buffer.AsSpan(0, (int)returned));
            }

            if (error != (int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER)
            {
                ThrowNativeError(error);
            }

            required = returned;
        }

        throw new NativeWin32Exception((int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER);
    }

    /// <summary>Classifies unsupported API results separately from native failures.</summary>
    /// <param name="error">The Windows error code.</param>
    /// <exception cref="NotSupportedException">The native API is unsupported.</exception>
    /// <exception cref="NativeWin32Exception">The native API failed.</exception>
    private static void ThrowNativeError(int error)
    {
        if (error is (int)WIN32_ERROR.ERROR_NOT_SUPPORTED or (int)WIN32_ERROR.ERROR_CALL_NOT_IMPLEMENTED)
        {
            throw new NotSupportedException("Windows CPU-set information is unsupported.");
        }

        throw new NativeWin32Exception(error);
    }
}
