// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Holds the files that wait for a check, in the order of their times. Each path is there once, and its case is ignored.</summary>
internal sealed class PendingFiles
{
    /// <summary>Compares the times, and then the order in which the files were planned.</summary>
    private static readonly Comparer<PendingFile> DueOrder =
        Comparer<PendingFile>.Create(static (left, right) => left.Due == right.Due ? left.Number.CompareTo(right.Number) : left.Due.CompareTo(right.Due));

    /// <summary>The files by path.</summary>
    private readonly Dictionary<string, PendingFile> _files = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The same files in the order of their times.</summary>
    private readonly SortedSet<PendingFile> _order = new(DueOrder);

    /// <summary>The number of plans.</summary>
    private long _count;

    /// <summary>Gets the file with the earliest time, or null without files.</summary>
    internal PendingFile? Next => _order.Min;

    /// <summary>Plans a check. An earlier plan for the same path ends.</summary>
    /// <param name="path">The full path.</param>
    /// <param name="due">The time of the check.</param>
    /// <param name="attempts">The number of checks in which a program still wrote the file.</param>
    internal void Plan(string path, TimeSpan due, int attempts)
    {
        _ = Remove(path);
        _count++;
        var file = new PendingFile(path, due, attempts, _count);
        _files.Add(path, file);
        _ = _order.Add(file);
    }

    /// <summary>Removes the plan of a path.</summary>
    /// <param name="path">The full path.</param>
    /// <returns><see langword="true"/> when there was a plan.</returns>
    internal bool Remove(string path)
    {
        if (!_files.TryGetValue(path, out var file))
        {
            return false;
        }

        _ = _files.Remove(path);
        return _order.Remove(file);
    }

    /// <summary>Removes a plan, unless a newer one replaced it.</summary>
    /// <param name="file">The plan.</param>
    /// <returns><see langword="true"/> when the plan was still valid.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Complete(PendingFile file) => _order.Contains(file) && Remove(file.Path);
}
