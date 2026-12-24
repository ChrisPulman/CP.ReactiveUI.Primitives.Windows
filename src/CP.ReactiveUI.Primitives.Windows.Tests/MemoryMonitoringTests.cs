// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies memory page conversion and real Windows capture.</summary>
public sealed class MemoryMonitoringTests
{
    /// <summary>Page count used by the conversion fixture.</summary>
    private const ulong PageCount = 3;

    /// <summary>Page size used by the conversion fixture.</summary>
    private const ulong PageSize = 4096;

    /// <summary>Expected bytes for the conversion fixture.</summary>
    private const ulong ExpectedBytes = 12_288;

    /// <summary>Multiplier that overflows the largest page count.</summary>
    private const ulong OverflowingPageSize = 2;

    /// <summary>Total physical memory in the calculated sample.</summary>
    private const ulong TotalPhysicalBytes = 400;

    /// <summary>Available physical memory in the calculated sample.</summary>
    private const ulong AvailablePhysicalBytes = 100;

    /// <summary>Expected used physical memory in the calculated sample.</summary>
    private const ulong ExpectedUsedPhysicalBytes = 300;

    /// <summary>Expected load percentage in the calculated sample.</summary>
    private const double ExpectedMemoryLoadPercent = 75D;

    /// <summary>Page counts are converted using the reported page size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PagesToBytes_UsesPageSize() =>
        await Assert.That(MemorySampler.PagesToBytes(PageCount, PageSize)).IsEqualTo(ExpectedBytes);

    /// <summary>Impossible page byte counts fail explicitly rather than wrapping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PagesToBytes_RejectsOverflow() =>
        await Assert.That(static () => MemorySampler.PagesToBytes(ulong.MaxValue, OverflowingPageSize)).Throws<OverflowException>();

    /// <summary>Physical usage and percentage are calculated from the same snapshot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MemorySample_ComputesUsage()
    {
        var sample = new MemorySample { TotalPhysicalBytes = TotalPhysicalBytes, AvailablePhysicalBytes = AvailablePhysicalBytes };
        await Assert.That(sample.UsedPhysicalBytes).IsEqualTo(ExpectedUsedPhysicalBytes);
        await Assert.That(sample.MemoryLoadPercent).IsEqualTo(ExpectedMemoryLoadPercent);
        await Assert.That(new MemorySample().MemoryLoadPercent).IsEqualTo(0D);
    }

    /// <summary>More available than total memory reports no usage rather than wrapping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MemorySample_AvailableAboveTotal_HasNoUsage()
    {
        var sample = new MemorySample { TotalPhysicalBytes = AvailablePhysicalBytes, AvailablePhysicalBytes = TotalPhysicalBytes };
        await Assert.That(sample.UsedPhysicalBytes).IsEqualTo(0UL);
        await Assert.That(sample.MemoryLoadPercent).IsEqualTo(0D);
    }

    /// <summary>A failed native call and a structure of another size are not reported as a sample.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_InvalidNativeResult_Throws()
    {
        const uint size = 104;
        await Assert.That(static () => MemorySampler.Check(0, size, size)).Throws<NativeWin32Exception>();
        await Assert.That(static () => MemorySampler.Check(1, size - 1, size)).Throws<InvalidOperationException>();
        await Assert.That(static () => MemorySampler.Check(1, size, size)).ThrowsNothing();
    }

    /// <summary>The real Windows API reports plausible physical memory and process counts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_ReportsSystemMemory()
    {
        var sample = MemoryMonitoring.Capture();
        await Assert.That(sample.TotalPhysicalBytes != 0).IsTrue();
        await Assert.That(sample.AvailablePhysicalBytes <= sample.TotalPhysicalBytes).IsTrue();
        await Assert.That(sample.PageSizeBytes != 0).IsTrue();
        await Assert.That(sample.CommitTotalBytes <= sample.CommitLimitBytes).IsTrue();
        await Assert.That(sample.ProcessCount != 0).IsTrue();
        await Assert.That(sample.ThreadCount >= sample.ProcessCount).IsTrue();
    }
}
