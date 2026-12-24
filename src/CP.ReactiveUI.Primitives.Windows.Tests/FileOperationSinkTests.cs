// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the object that Windows calls during a file operation.</summary>
public sealed class FileOperationSinkTests
{
    /// <summary>The result that stops an operation: <c>E_ABORT</c>.</summary>
    private const int Aborted = unchecked((int)0x80004004);

    /// <summary>The error of an item that cannot go to the Recycle Bin.</summary>
    private const int RecycleBinNotFound = unchecked((int)0x8027003A);

    /// <summary>A part of the work.</summary>
    private const double Quarter = 0.25;

    /// <summary>The transfer flag of an item that goes to the Recycle Bin.</summary>
    private const uint RecycleFlag = 0x80;

    /// <summary>A number for the item before an action.</summary>
    private static readonly IntPtr Item = new(One);

    /// <summary>A number for the item after an action.</summary>
    private static readonly IntPtr NewItem = new(Two);

    /// <summary>Verifies each action has its outcome, and that every call lets the operation go on.</summary>
    /// <param name="hasMonitor">Whether somebody observes the operation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Calls_CollectOutcomesAsync(bool hasMonitor)
    {
        var monitor = new RecordingMonitor();
        var sink = CreateSink(ShellDeleteMode.RecycleOnly, hasMonitor ? monitor : null);
        int[] results =
        [
            sink.StartOperations(),
            sink.PreRenameItem(0, Item, default),
            sink.PostRenameItem(0, Item, default, 0, NewItem),
            sink.PreMoveItem(0, Item, default, default),
            sink.PostMoveItem(0, Item, default, default, One, NewItem),
            sink.PreCopyItem(0, Item, default, default),
            sink.PostCopyItem(0, Item, default, default, Aborted, default),
            sink.PreDeleteItem(RecycleFlag, Item),
            sink.PostDeleteItem(RecycleFlag, default, 0, NewItem),
            sink.PreNewItem(0, default, default),
            sink.PostNewItem(0, default, default, default, 0, 0, NewItem),
            sink.UpdateProgress(0, 0),
            sink.UpdateProgress(Four, One),
            sink.UpdateProgress(Four, One),
            sink.UpdateProgress(Four, Five),
            sink.ResetTimer(),
            sink.PauseTimer(),
            sink.ResumeTimer(),
            sink.FinishOperations(0),
        ];

        await Assert.That(Array.TrueForAll(results, static result => result == 0)).IsTrue();
        await Assert.That(Describe(sink.Items)).IsEquivalentTo(["Rename 1 2 0", "Move 1 2 1", $"Copy 1  {Aborted}", "Delete  2 0"]);
        double[] expected = hasMonitor ? [0D, 0D, 0D, 0D, 0D, Quarter, 1D] : [];
        await Assert.That(monitor.Reports.ConvertAll(static report => report.Fraction)).IsEquivalentTo(expected);
        await Assert.That(monitor.Reports.FindAll(static report => report.Item is not null).Count).IsEqualTo(hasMonitor ? Four : 0);
    }

    /// <summary>Verifies an item that cannot go to the Recycle Bin is not deleted, and that the operation stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PreDeleteItem_RecycleOnly_RefusesPermanentDeletionAsync()
    {
        var sink = CreateSink(ShellDeleteMode.RecycleOnly, null);
        var status = sink.PreDeleteItem(0, Item);
        var statusAfterwards = sink.PostDeleteItem(0, Item, Aborted, default);

        await Assert.That(status).IsEqualTo(Aborted);
        await Assert.That(statusAfterwards).IsEqualTo(Aborted);
        await Assert.That(sink.PreCopyItem(0, Item, default, default)).IsEqualTo(Aborted);
        await Assert.That(Describe(sink.Items)).IsEquivalentTo([$"Delete 1  {RecycleBinNotFound}"]);
    }

    /// <summary>Verifies the other delete modes accept a permanent deletion.</summary>
    /// <param name="mode">The mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ShellDeleteMode.RecycleIfPossible)]
    [Arguments(ShellDeleteMode.Permanent)]
    public async Task PreDeleteItem_OtherModes_AcceptPermanentDeletionAsync(ShellDeleteMode mode)
    {
        var sink = CreateSink(mode, null);

        await Assert.That(sink.PreDeleteItem(0, Item)).IsEqualTo(0);
        await Assert.That(sink.PostDeleteItem(0, Item, 0, default)).IsEqualTo(0);
        await Assert.That(Describe(sink.Items)).IsEquivalentTo(["Delete 1  0"]);
    }

    /// <summary>Verifies a cancelled observer stops the operation with the next call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calls_CancelledMonitor_StopOperationAsync()
    {
        var sink = CreateSink(ShellDeleteMode.RecycleOnly, new RecordingMonitor { IsCancelled = true });

        await Assert.That(sink.StartOperations()).IsEqualTo(Aborted);
        await Assert.That(sink.PreCopyItem(0, Item, default, default)).IsEqualTo(Aborted);
        await Assert.That(sink.UpdateProgress(One, One)).IsEqualTo(Aborted);
    }

    /// <summary>Creates a sink whose items are numbers.</summary>
    /// <param name="mode">The delete mode.</param>
    /// <param name="monitor">The observer, or null.</param>
    /// <returns>The sink.</returns>
    private static FileOperationSink CreateSink(ShellDeleteMode mode, IFileOperationMonitor? monitor) =>
        new(mode, monitor, static item => item == IntPtr.Zero ? null : item.ToString());

    /// <summary>Describes outcomes.</summary>
    /// <param name="items">The outcomes.</param>
    /// <returns>The descriptions.</returns>
    private static List<string> Describe(IReadOnlyList<ShellFileItemResult> items)
    {
        List<string> texts = [];
        foreach (var item in items)
        {
            texts.Add($"{item.Action} {item.SourcePath} {item.ResultPath} {item.ErrorCode}");
        }

        return texts;
    }

    /// <summary>Records the reports.</summary>
    private sealed class RecordingMonitor : IFileOperationMonitor
    {
        /// <inheritdoc />
        public bool IsCancelled { get; init; }

        /// <summary>Gets the reports.</summary>
        internal List<ShellFileOperationProgress> Reports { get; } = [];

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Report(ShellFileOperationProgress progress) => Reports.Add(progress);
    }
}
