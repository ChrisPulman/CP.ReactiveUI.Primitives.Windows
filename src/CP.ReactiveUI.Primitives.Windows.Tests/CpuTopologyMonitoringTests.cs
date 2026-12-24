// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies variable-length CPU-set records and topology identity.</summary>
public sealed class CpuTopologyMonitoringTests
{
    /// <summary>The ERROR_INSUFFICIENT_BUFFER code.</summary>
    private const int InsufficientBuffer = 122;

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

    /// <summary>A topology that grows between the size query and the read is read again with the reported size.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_GrowingTopology_ReadsAgain()
    {
        const uint firstSize = 8;
        const uint finalSize = 32;
        var sizes = new List<int>();
        var result = CpuTopologyMonitoring.Capture((buffer, out length, out error) =>
        {
            sizes.Add(buffer.Length);
            length = sizes.Count == 1 ? firstSize : finalSize;
            error = InsufficientBuffer;
            if (buffer.Length < finalSize)
            {
                return false;
            }

            BitConverter.GetBytes(finalSize).CopyTo(buffer);
            return true;
        });

        await Assert.That(result.Status).IsEqualTo(MonitoringStatus.Available);
        await Assert.That(result.Value.CpuSets.Count).IsEqualTo(1);
        await Assert.That(sizes).IsEquivalentTo([0, (int)firstSize, (int)finalSize], CollectionOrdering.Matching);
    }

    /// <summary>A topology that changes on every read fails after a bounded number of reads.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_TopologyKeepsChanging_Fails()
    {
        const int expectedReads = 5;
        var reads = 0;
        var result = CpuTopologyMonitoring.Capture((_, out length, out error) =>
        {
            reads++;
            length = (uint)reads;
            error = InsufficientBuffer;
            return false;
        });

        await Assert.That(result.Status).IsEqualTo(MonitoringStatus.Failed);
        await Assert.That(result.Error).IsEqualTo(new NativeWin32Exception(InsufficientBuffer).Message);
        await Assert.That(reads).IsEqualTo(expectedReads);
    }

    /// <summary>A computer without CPU sets has an available and empty topology.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_NoCpuSets_IsEmpty()
    {
        var result = CpuTopologyMonitoring.Capture(static (_, out length, out error) =>
        {
            length = 0;
            error = 0;
            return true;
        });

        await Assert.That(result.Status).IsEqualTo(MonitoringStatus.Available);
        await Assert.That(result.Value.CpuSets.Count).IsEqualTo(0);
    }

    /// <summary>Windows errors keep unsupported, denied and failed captures apart.</summary>
    /// <param name="nativeError">The Windows error code.</param>
    /// <param name="expected">The expected status.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(50, MonitoringStatus.Unavailable)]
    [Arguments(120, MonitoringStatus.Unavailable)]
    [Arguments(5, MonitoringStatus.AccessDenied)]
    [Arguments(87, MonitoringStatus.Failed)]
    public async Task Capture_NativeError_IsClassified(int nativeError, MonitoringStatus expected)
    {
        var result = CpuTopologyMonitoring.Capture((_, out length, out error) =>
        {
            length = 0;
            error = nativeError;
            return false;
        });

        await Assert.That(result.Status).IsEqualTo(expected);
        await Assert.That(result.Value).IsNull();
    }

    /// <summary>A Windows version without the API is reported as unavailable.</summary>
    /// <param name="failureType">The failure to bind the API.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(typeof(EntryPointNotFoundException))]
    [Arguments(typeof(DllNotFoundException))]
    public async Task Capture_MissingApi_IsUnavailable(Type failureType)
    {
        var failure = (Exception)Activator.CreateInstance(failureType);
        var result = CpuTopologyMonitoring.Capture((_, out _, out _) => throw failure);
        await Assert.That(result.Status).IsEqualTo(MonitoringStatus.Unavailable);
    }

    /// <summary>A length that does not fit the buffer or an array is rejected.</summary>
    /// <param name="succeeds">Whether the query reports success.</param>
    /// <param name="message">The expected part of the failure description.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(true, "invalid buffer length")]
    [Arguments(false, "too large")]
    public async Task Capture_InvalidLength_Fails(bool succeeds, string message)
    {
        var result = CpuTopologyMonitoring.Capture((_, out length, out error) =>
        {
            length = uint.MaxValue;
            error = InsufficientBuffer;
            return succeeds;
        });

        await Assert.That(result.Status).IsEqualTo(MonitoringStatus.Failed);
        await Assert.That(result.Error).Contains(message);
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
