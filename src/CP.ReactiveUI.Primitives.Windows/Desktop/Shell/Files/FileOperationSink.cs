// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if !NETFRAMEWORK
using System.Runtime.InteropServices.Marshalling;
#endif

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Collects the outcome of each item of a file operation, forwards the progress, and cancels the operation when needed.</summary>
#if NETFRAMEWORK
[ComVisible(true)]
internal sealed class FileOperationSink : IFileOperationSink
#else
[GeneratedComClass]
internal sealed partial class FileOperationSink : IFileOperationSink
#endif
{
    /// <summary>The result of a call that lets the operation go on.</summary>
    private const int Ok = 0;

    /// <summary>The transfer flag of an item that goes to the Recycle Bin: <c>TSF_DELETE_RECYCLE_IF_POSSIBLE</c>.</summary>
    private const uint RecycleFlag = 0x80;

    /// <summary>The error for an item that cannot go to the Recycle Bin: <c>COPYENGINE_E_RECYCLE_BIN_NOT_FOUND</c>.</summary>
    private const int RecycleBinNotFound = unchecked((int)0x8027003A);

    /// <summary>Whether an item that cannot go to the Recycle Bin must not be deleted.</summary>
    private readonly bool _refusesPermanentDeletion;

    /// <summary>Receives the reports, or null when nobody observes the operation.</summary>
    private readonly IFileOperationMonitor? _monitor;

    /// <summary>Reads the path of a native shell item.</summary>
    private readonly Func<IntPtr, string?> _getPath;

    /// <summary>The outcomes in their order.</summary>
    private readonly List<ShellFileItemResult> _items = [];

    /// <summary>Whether an item was not deleted because it cannot go to the Recycle Bin.</summary>
    private bool _isRefused;

    /// <summary>The complete and the completed work in the last report.</summary>
    private (uint Total, uint Completed) _work;

    /// <summary>Initializes a new instance of the <see cref="FileOperationSink"/> class.</summary>
    /// <param name="refusesPermanentDeletion">Whether an item that cannot go to the Recycle Bin must not be deleted.</param>
    /// <param name="monitor">Receives the reports, or null when nobody observes the operation.</param>
    /// <param name="getPath">Reads the path of a native shell item, which can be zero.</param>
    internal FileOperationSink(bool refusesPermanentDeletion, IFileOperationMonitor? monitor, Func<IntPtr, string?> getPath)
    {
        _refusesPermanentDeletion = refusesPermanentDeletion;
        _monitor = monitor;
        _getPath = getPath;
    }

    /// <summary>Gets the outcome of each item so far.</summary>
    internal IReadOnlyList<ShellFileItemResult> Items => _items;

    /// <summary>Gets the completed share of the work, from 0 to 1.</summary>
    private double Fraction => Math.Min(1D, (double)_work.Completed / Math.Max(1, _work.Total));

    /// <summary>Gets the status that tells Windows to go on or to stop.</summary>
    private int Status => _isRefused || _monitor is { IsCancelled: true } ? ShellCancellation.Aborted : Ok;

    /// <inheritdoc />
    public int StartOperations()
    {
        _monitor?.Report(new() { Kind = ShellFileOperationProgressKind.Started });
        return Status;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int FinishOperations(int result) => Status;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PreRenameItem(uint flags, IntPtr item, IntPtr newName) => Status;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PostRenameItem(uint flags, IntPtr item, IntPtr newName, int result, IntPtr newItem) =>
        Complete(ShellFileAction.Rename, item, result, newItem);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PreMoveItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName) => Status;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PostMoveItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName, int result, IntPtr newItem) =>
        Complete(ShellFileAction.Move, item, result, newItem);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PreCopyItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName) => Status;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PostCopyItem(uint flags, IntPtr item, IntPtr destinationFolder, IntPtr newName, int result, IntPtr newItem) =>
        Complete(ShellFileAction.Copy, item, result, newItem);

    /// <inheritdoc />
    public int PreDeleteItem(uint flags, IntPtr item)
    {
        if (!_refusesPermanentDeletion || (flags & RecycleFlag) != 0)
        {
            return Status;
        }

        // Windows would delete this item permanently, and without questions nobody would notice.
        _isRefused = true;
        return Complete(ShellFileAction.Delete, item, RecycleBinNotFound, IntPtr.Zero);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PostDeleteItem(uint flags, IntPtr item, int result, IntPtr newItem) =>
        _isRefused ? Status : Complete(ShellFileAction.Delete, item, result, newItem);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PreNewItem(uint flags, IntPtr destinationFolder, IntPtr newName) => Status;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PostNewItem(uint flags, IntPtr destinationFolder, IntPtr newName, IntPtr templateName, uint fileAttributes, int result, IntPtr newItem) => Status;

    /// <inheritdoc />
    public int UpdateProgress(uint totalWork, uint completedWork)
    {
        if (_work != (totalWork, completedWork))
        {
            _work = (totalWork, completedWork);
            _monitor?.Report(new() { Kind = ShellFileOperationProgressKind.Progress, Fraction = Fraction });
        }

        return Status;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ResetTimer() => Ok;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int PauseTimer() => Ok;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ResumeTimer() => Ok;

    /// <summary>Records and reports the outcome of one item.</summary>
    /// <param name="action">The action.</param>
    /// <param name="item">The item before the action.</param>
    /// <param name="result">The result of the action.</param>
    /// <param name="newItem">The item after the action, or zero.</param>
    /// <returns>The status that tells Windows to go on or to stop.</returns>
    private int Complete(ShellFileAction action, IntPtr item, int result, IntPtr newItem)
    {
        var outcome = new ShellFileItemResult { Action = action, SourcePath = _getPath(item) ?? string.Empty, ResultPath = _getPath(newItem), ErrorCode = result };
        _items.Add(outcome);
        _monitor?.Report(new() { Kind = ShellFileOperationProgressKind.ItemCompleted, Fraction = Fraction, Item = outcome });
        return Status;
    }
}
