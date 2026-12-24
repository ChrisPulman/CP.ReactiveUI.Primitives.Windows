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

/// <summary>A Recycle Bin that never touches the real one.</summary>
/// <param name="contents">The contents that <see cref="Query"/> reports, one after the other. The last one stays.</param>
internal sealed class FakeRecycleBinApi(params (int Status, long Items, long Bytes)[] contents) : IRecycleBinApi
{
    /// <summary>The number of reads.</summary>
    private int _reads;

    /// <inheritdoc />
    public bool IsInteractive { get; init; } = true;

    /// <summary>Gets the native result of <see cref="Empty"/>.</summary>
    internal int EmptyStatus { get; init; }

    /// <summary>Gets the paths of all reads.</summary>
    internal List<string?> QueriedPaths { get; } = [];

    /// <summary>Gets the calls that delete everything.</summary>
    internal List<(IntPtr Owner, string? RootPath, uint Flags, ApartmentState Apartment)> Deletions { get; } = [];

    /// <inheritdoc />
    public int Query(string? rootPath, byte[] record)
    {
        var (status, items, bytes) = contents[Math.Min(_reads, contents.Length - 1)];
        _reads++;
        QueriedPaths.Add(rootPath);
        BitConverter.GetBytes(bytes).CopyTo(record, IntPtr.Size);
        BitConverter.GetBytes(items).CopyTo(record, IntPtr.Size + sizeof(long));
        return status;
    }

    /// <inheritdoc />
    public int Empty(IntPtr ownerHandle, string? rootPath, uint flags)
    {
        Deletions.Add((ownerHandle, rootPath, flags, Thread.CurrentThread.GetApartmentState()));
        return EmptyStatus;
    }
}
