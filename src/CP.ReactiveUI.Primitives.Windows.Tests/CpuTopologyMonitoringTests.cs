// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies variable-length CPU-set records and topology identity.</summary>
public sealed class CpuTopologyMonitoringTests
{
#if !NETFRAMEWORK
    /// <summary>Captures the current system through the native size and data queries.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_ReturnsActiveSystemCpuSets()
    {
        var result = CpuTopologyMonitoring.Capture();

        await Assert.That(result.Status).IsEqualTo(MonitoringStatus.Available);
        await Assert.That(result.Value!.CpuSets.Count).IsGreaterThan(0);
    }
#endif

    /// <summary>Unknown and extended records retain correct offsets and group-relative identities.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Parse_SkipsUnknownAndPreservesExtendedRecords()
    {
        const int headerSize = 8;
        const int typeOffset = 4;
        const uint unknownType = 99;
        const int extendedSize = 40;
        const int nativeSize = 32;
        const int idOffset = 8;
        const int groupOffset = 12;
        const int logicalProcessorOffset = 14;
        const int coreOffset = 15;
        const int cacheOffset = 16;
        const int numaOffset = 17;
        const int efficiencyOffset = 18;
        const int flagsOffset = 19;
        const int expectedCount = 2;
        const uint firstId = 123;
        const uint secondId = 456;
        const byte firstGroup = 2;
        const byte secondGroup = 3;
        const byte logicalProcessor = 17;
        const byte core = 5;
        const byte cache = 4;
        const byte numa = 3;
        const byte efficiency = 8;
        const int firstOffset = headerSize;
        const int secondOffset = firstOffset + extendedSize;
        var buffer = new byte[secondOffset + nativeSize];
        Write(buffer, 0, headerSize);
        Write(buffer, typeOffset, unknownType);
        Write(buffer, firstOffset, extendedSize);
        Write(buffer, firstOffset + idOffset, firstId);
        buffer[firstOffset + groupOffset] = firstGroup;
        buffer[firstOffset + logicalProcessorOffset] = logicalProcessor;
        buffer[firstOffset + coreOffset] = core;
        buffer[firstOffset + cacheOffset] = cache;
        buffer[firstOffset + numaOffset] = numa;
        buffer[firstOffset + efficiencyOffset] = efficiency;
        buffer[firstOffset + flagsOffset] = 1;
        Write(buffer, secondOffset, nativeSize);
        Write(buffer, secondOffset + idOffset, secondId);
        buffer[secondOffset + groupOffset] = secondGroup;
        buffer[secondOffset + coreOffset] = core;
        var snapshot = CpuTopologyMonitoring.Parse(buffer);
        await Assert.That(snapshot.CpuSets.Count).IsEqualTo(expectedCount);
        var first = snapshot.CpuSets[0];
        await Assert.That(first.Id).IsEqualTo(firstId);
        await Assert.That(first.GroupNumber).IsEqualTo((ushort)firstGroup);
        await Assert.That(first.LogicalProcessorIndex).IsEqualTo(logicalProcessor);
        await Assert.That(first.CoreIndex).IsEqualTo(core);
        await Assert.That(first.LastLevelCacheIndex).IsEqualTo(cache);
        await Assert.That(first.NumaNodeIndex).IsEqualTo(numa);
        await Assert.That(first.EfficiencyClass).IsEqualTo(efficiency);
        await Assert.That(first.IsParked).IsTrue();
        await Assert.That(snapshot.CpuSets[1].GroupNumber).IsEqualTo((ushort)secondGroup);
        await Assert.That(snapshot.CpuSets[1].IsParked).IsFalse();
        await Assert.That(((ICollection<CpuSetInfo>)snapshot.CpuSets).IsReadOnly).IsTrue();
    }

    /// <summary>Malformed sizes cannot read past the buffer or cause an infinite loop.</summary>
    /// <param name="length">The buffer size.</param>
    /// <param name="recordSize">The claimed record size.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(4, 4U)]
    [Arguments(8, 0U)]
    [Arguments(8, 7U)]
    [Arguments(8, 9U)]
    [Arguments(24, 24U)]
    [Arguments(8, uint.MaxValue)]
    public async Task Parse_RejectsMalformedRecords(int length, uint recordSize)
    {
        var buffer = new byte[length];
        Write(buffer, 0, recordSize);
        await Assert.That(() => CpuTopologyMonitoring.Parse(buffer)).Throws<InvalidDataException>();
    }

    /// <summary>An empty native topology remains a valid empty snapshot.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Parse_EmptyBufferIsEmpty() =>
        await Assert.That(CpuTopologyMonitoring.Parse(Array.Empty<byte>()).CpuSets.Count).IsEqualTo(0);

    /// <summary>Writes a native little-endian DWORD.</summary>
    /// <param name="buffer">The native buffer.</param>
    /// <param name="offset">The destination offset.</param>
    /// <param name="value">The DWORD value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Write(byte[] buffer, int offset, uint value) =>
        Array.Copy(BitConverter.GetBytes(value), 0, buffer, offset, sizeof(uint));
}
