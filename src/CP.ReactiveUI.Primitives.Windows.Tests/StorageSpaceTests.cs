// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the free space of one folder.</summary>
public sealed class StorageSpaceTests
{
    /// <summary>A folder that no test reads.</summary>
    private const string Folder = "Folder";

    /// <summary>The Windows error for a missing folder.</summary>
    private const int PathNotFound = 3;

    /// <summary>The number of values that the streams of the tests read.</summary>
    private const int ReadCount = 6;

    /// <summary>The shortest interval.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(One);

    /// <summary>Verifies the numbers of a real volume.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaptureSpace_RealFolder_ReportsVolumeAsync()
    {
        using var folder = new TemporaryFolder();
        var space = StorageMonitoring.CaptureSpace(folder.FullPath);

        await Assert.That(space.Directory).IsEqualTo(folder.FullPath);
        await Assert.That(space.TotalBytes).IsGreaterThan(0);
        await Assert.That(space.AvailableBytes).IsBetween(0, space.TotalBytes);
        await Assert.That(space.FreeBytes).IsGreaterThanOrEqualTo(space.AvailableBytes);
        await Assert.That(space.AvailableFraction).IsBetween(0D, 1D);
        await Assert.That(StorageMonitoring.CaptureSpace(Path.GetPathRoot(folder.FullPath)!).TotalBytes).IsEqualTo(space.TotalBytes);
    }

    /// <summary>Verifies a missing folder is a Windows error, and that a stream ends with it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingFolder_FailsAsync()
    {
        using var folder = new TemporaryFolder();
        var path = folder.GetPath("None");
        var failure = await Assert.That(() => StorageMonitoring.CaptureSpace(path)).ThrowsExactly<NativeWin32Exception>();
        var observer = new QueueObserver<StorageSpace>();
        using var subscription = StorageMonitoring.ObserveSpace(path, Interval).Subscribe(observer);
        var lowSpaceObserver = new QueueObserver<bool>();
        using var lowSpaceSubscription = StorageMonitoring.ObserveLowSpace(path, One, Interval).Subscribe(lowSpaceObserver);

        await Assert.That(failure!.NativeErrorCode).IsBetween(PathNotFound - One, PathNotFound);
        await Assert.That(await observer.GetErrorAsync()).IsTypeOf<NativeWin32Exception>();
        await Assert.That(await lowSpaceObserver.GetErrorAsync()).IsTypeOf<NativeWin32Exception>();
    }

    /// <summary>Verifies the path for Windows ends with one separator, because Windows does not find a network folder without it.</summary>
    /// <param name="directory">The folder.</param>
    /// <param name="path">The expected path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"\\Server\Share", @"\\Server\Share\")]
    [Arguments(@"C:\Data\", @"C:\Data\")]
    [Arguments(@"C:\", @"C:\")]
    public async Task AddSeparator_EndsPathOnceAsync(string directory, string path) =>
        await Assert.That(StorageSpaceReader.AddSeparator(directory)).IsEqualTo(path);

    /// <summary>Verifies the report limits very large numbers and has no share without a volume.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_LargeNumbers_AreLimitedAsync()
    {
        var space = StorageSpaceReader.Create(@"C:\", One, ulong.MaxValue, Four);

        await Assert.That(space).IsEqualTo(new() { Directory = @"C:\", AvailableBytes = One, TotalBytes = long.MaxValue, FreeBytes = Four });
        await Assert.That(new StorageSpace().AvailableFraction).IsEqualTo(0D);
        await Assert.That(StorageSpaceReader.Create(@"C:\", One, Four, Two).AvailableFraction).IsEqualTo(QuarterFloat);
    }

    /// <summary>Verifies the stream reports only changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveSpace_ReportsChangesAsync()
    {
        var values = await ReadAsync(static read => StorageMonitoring.ObserveSpace(read, Interval), [One, One, Two, Two, One, One]);

        await Assert.That(values.ConvertAll(static space => space.AvailableBytes)).IsEquivalentTo([(long)One, Two, One], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the warning starts below the limit and ends 10 percent above it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveLowSpace_ReportsWarningAsync()
    {
        const long Limit = 100;
        var values = await ReadAsync(static read => StorageMonitoring.ObserveLowSpace(read, Limit, Interval), [Limit, Limit - 1, Limit, Limit + Nine, Limit + Ten, Limit]);

        await Assert.That(values).IsEquivalentTo([false, true, false], CollectionOrdering.Matching);
    }

    /// <summary>Verifies the decision near the largest numbers.</summary>
    /// <param name="wasLow">The previous decision.</param>
    /// <param name="available">The available bytes.</param>
    /// <param name="minimum">The limit.</param>
    /// <param name="isLow">The expected decision.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, long.MaxValue, long.MaxValue, false)]
    [Arguments(true, long.MaxValue, long.MaxValue, true)]
    [Arguments(true, 0L, long.MaxValue, true)]
    [Arguments(true, 1L, 1L, false)]
    [Arguments(false, 0L, 1L, true)]
    public async Task IsLow_LargeNumbers_DoNotOverflowAsync(bool wasLow, long available, long minimum, bool isLow) =>
        await Assert.That(StorageMonitoring.IsLow(wasLow, available, minimum)).IsEqualTo(isLow);

    /// <summary>Verifies wrong arguments are rejected at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongArguments_ThrowAsync()
    {
        _ = await Assert.That(static () => StorageMonitoring.CaptureSpace(null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(static () => StorageMonitoring.ObserveSpace(" ", Interval)).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(static () => StorageMonitoring.ObserveSpace(Folder, TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(static () => StorageMonitoring.ObserveLowSpace(Folder, 0, Interval)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(static () => StorageMonitoring.ObserveLowSpace(Folder, One, TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Reads a stream whose source reports a list of numbers and then fails.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="observe">Creates the stream.</param>
    /// <param name="available">The available bytes of each read.</param>
    /// <returns>The values.</returns>
    private static async Task<List<T>> ReadAsync<T>(Func<Func<StorageSpace>, IObservable<T>> observe, long[] available)
    {
        var index = -1;
        var observer = new QueueObserver<T>();
        using var subscription = observe(() =>
        {
            index++;
            return index < ReadCount ? new() { AvailableBytes = available[index] } : throw new NativeWin32Exception(PathNotFound);
        }).Subscribe(observer);
        _ = await observer.GetErrorAsync();
        List<T> values = [];
        while (observer.Count != 0)
        {
            values.Add(await observer.NextAsync());
        }

        return values;
    }
}
