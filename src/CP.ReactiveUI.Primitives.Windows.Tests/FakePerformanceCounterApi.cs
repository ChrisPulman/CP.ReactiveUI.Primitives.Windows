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

/// <summary>Reports scripted counter values in the native PDH layout, and counts opened and closed queries.</summary>
internal sealed class FakePerformanceCounterApi : IPerformanceCounterApi, IDisposable
{
    /// <summary>The status for a buffer that is too small.</summary>
    internal const uint MoreData = 0x800007D2;

    /// <summary>The size of a formatted array item.</summary>
    private const int ItemSize = 24;

    /// <summary>The offset of the counter status in an array item.</summary>
    private const int ItemStatusOffset = 8;

    /// <summary>The offset of the number in an array item.</summary>
    private const int ItemValueOffset = 16;

    /// <summary>The offset of the number in a single value.</summary>
    private const int ValueOffset = 8;

    /// <summary>The native instance names.</summary>
    private readonly List<IntPtr> _names = [];

    /// <summary>Gets or sets the status of opening a query.</summary>
    internal uint OpenStatus { get; set; }

    /// <summary>Gets the status of adding each path. Every other path is added.</summary>
    internal Dictionary<string, uint> AddStatuses { get; init; } = [];

    /// <summary>Gets the status of collecting data.</summary>
    internal uint CollectStatus { get; init; }

    /// <summary>Gets the status of every read, except the size probe of an array.</summary>
    internal uint ReadStatus { get; init; }

    /// <summary>Gets the status of the size probe of an array.</summary>
    internal uint ProbeStatus { get; init; } = MoreData;

    /// <summary>Gets the number of array reads for which new instances make the buffer too small.</summary>
    internal int GrowingReads { get; init; }

    /// <summary>Gets the instances. A counter without wildcard uses the first one.</summary>
    internal (string? Name, uint Status, double Value)[] Items { get; init; } = [];

    /// <summary>Gets the number of attempts to open a query.</summary>
    internal int OpenCount { get; private set; }

    /// <summary>Gets the number of closed queries.</summary>
    internal int CloseCount { get; private set; }

    /// <summary>Gets the number of array reads that had a buffer.</summary>
    internal int ArrayReadCount { get; private set; }

    /// <inheritdoc />
    public uint OpenQuery(out IntPtr query)
    {
        OpenCount++;
        query = new(OpenCount);
        return OpenStatus;
    }

    /// <inheritdoc />
    public uint AddCounter(SafeHandle query, string path, out IntPtr counter)
    {
        counter = new(1);
        return AddStatuses.TryGetValue(path, out var status) ? status : 0;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Collect(SafeHandle query) => CollectStatus;

    /// <inheritdoc />
    public uint ReadValue(IntPtr counter, uint format, IntPtr value)
    {
        Marshal.WriteInt32(value, unchecked((int)Items[0].Status));
        Marshal.WriteInt64(value, ValueOffset, BitConverter.DoubleToInt64Bits(Items[0].Value));
        return ReadStatus;
    }

    /// <inheritdoc />
    public uint ReadArray(IntPtr counter, uint format, ref uint size, out uint count, IntPtr items)
    {
        size = checked((uint)(Items.Length * ItemSize));
        count = checked((uint)Items.Length);
        if (items == IntPtr.Zero)
        {
            return ProbeStatus;
        }

        ArrayReadCount++;
        if (ArrayReadCount <= GrowingReads)
        {
            return MoreData;
        }

        for (var index = 0; index < Items.Length; index++)
        {
            var (name, status, value) = Items[index];
            var item = IntPtr.Add(items, index * ItemSize);
            var text = Marshal.StringToHGlobalUni(name);
            _names.Add(text);
            Marshal.WriteIntPtr(item, text);
            Marshal.WriteInt32(item, ItemStatusOffset, unchecked((int)status));
            Marshal.WriteInt64(item, ItemValueOffset, BitConverter.DoubleToInt64Bits(value));
        }

        return ReadStatus;
    }

    /// <inheritdoc />
    public uint CloseQuery(IntPtr query)
    {
        CloseCount++;
        return 0;
    }

    /// <summary>Frees the native instance names.</summary>
    public void Dispose()
    {
        foreach (var name in _names)
        {
            Marshal.FreeHGlobal(name);
        }

        _names.Clear();
    }
}
