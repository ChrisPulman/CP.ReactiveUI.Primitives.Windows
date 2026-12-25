// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Describes the folder that a <see cref="FileSystemMonitor"/> watches. An instance never changes; each With method returns a copy.</summary>
[DebuggerDisplay("{Directory,nq}")]
public sealed class FileSystemMonitorOptions
{
    /// <summary>The kinds of changes that new options have. They tell about every new, renamed, deleted and written file.</summary>
    internal const NotifyFilters DefaultNotifyFilters = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size;

    /// <summary>The smallest buffer that Windows documents.</summary>
    private const int MinimumBufferSize = 4096;

    /// <summary>The largest buffer that works for a folder on another computer.</summary>
    private const int MaximumBufferSize = 65_536;

    /// <summary>All kinds of changes that Windows can report.</summary>
    private const NotifyFilters AllNotifyFilters = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Attributes | NotifyFilters.Size
        | NotifyFilters.LastWrite | NotifyFilters.LastAccess | NotifyFilters.CreationTime | NotifyFilters.Security;

    /// <summary>The delay between two attempts when none is given.</summary>
    private static readonly TimeSpan DefaultRetryInterval = TimeSpan.FromSeconds(5);

    /// <summary>Initializes a new instance of the <see cref="FileSystemMonitorOptions"/> class that watches every file and folder directly in a folder.</summary>
    /// <param name="directory">The folder. A relative path starts at the current directory of this moment.</param>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or consists only of white space.</exception>
    public FileSystemMonitorOptions(string directory)
    {
        Throw.IfNullOrWhiteSpace(directory, nameof(directory));
        Directory = Path.GetFullPath(directory);
        Filters = [];
        NotifyFilters = DefaultNotifyFilters;
        BufferSize = MaximumBufferSize;
        RetryInterval = DefaultRetryInterval;
    }

    /// <summary>Initializes a new instance of the <see cref="FileSystemMonitorOptions"/> class as a copy.</summary>
    /// <param name="source">The options to copy.</param>
    private FileSystemMonitorOptions(FileSystemMonitorOptions source)
    {
        Directory = source.Directory;
        Filters = source.Filters;
        IncludesSubdirectories = source.IncludesSubdirectories;
        NotifyFilters = source.NotifyFilters;
        BufferSize = source.BufferSize;
        RetryInterval = source.RetryInterval;
    }

    /// <summary>Gets the full path of the watched folder.</summary>
    public string Directory { get; }

    /// <summary>Gets the name patterns. An empty list matches every name.</summary>
    public IReadOnlyList<string> Filters { get; private init; }

    /// <summary>Gets a value indicating whether subfolders are watched too.</summary>
    public bool IncludesSubdirectories { get; private init; }

    /// <summary>Gets the kinds of changes that Windows reports. New options have names, the last write and the size.</summary>
    public NotifyFilters NotifyFilters { get; private init; }

    /// <summary>Gets the size of the change buffer in bytes. New options have 65,536 bytes.</summary>
    public int BufferSize { get; private init; }

    /// <summary>Gets the delay between two attempts to watch a folder that became unavailable. New options have 5 seconds.</summary>
    public TimeSpan RetryInterval { get; private init; }

    /// <summary>Reports only names that match one of the patterns, such as <c>*.csv</c>. The new patterns replace the previous ones.</summary>
    /// <param name="patterns">
    /// The patterns for the name without the folder. <c>*</c> stands for any characters, also for none, and <c>?</c> for one character. Case is
    /// ignored. <c>*.*</c> matches every name, as everywhere in Windows. Without a pattern every name matches.
    /// </param>
    /// <returns>The changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="patterns"/> or one of the patterns is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">One of the patterns is empty, consists only of white space, or contains a folder.</exception>
    public FileSystemMonitorOptions WithFilters(params string[] patterns)
    {
        Throw.IfNull(patterns, nameof(patterns));
        foreach (var pattern in patterns)
        {
            Throw.IfNullOrWhiteSpace(pattern, nameof(patterns));
            if (NameFilter.ContainsFolder(pattern))
            {
                throw new ArgumentException($"The pattern '{pattern}' must not contain a folder. Use WithSubdirectories() to watch subfolders.", nameof(patterns));
            }
        }

        return new(this) { Filters = [.. patterns] };
    }

    /// <summary>Watches all subfolders too.</summary>
    /// <returns>The changed copy.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public FileSystemMonitorOptions WithSubdirectories() => new(this) { IncludesSubdirectories = true };

    /// <summary>Selects the kinds of changes that Windows reports.</summary>
    /// <param name="notifyFilters">The kinds. Without the names a new or deleted file is not reported.</param>
    /// <returns>The changed copy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="notifyFilters"/> is empty or contains an undefined value.</exception>
    public FileSystemMonitorOptions WithNotifyFilters(NotifyFilters notifyFilters) =>
        (notifyFilters & AllNotifyFilters) == notifyFilters && notifyFilters != 0
            ? new(this) { NotifyFilters = notifyFilters }
            : throw new ArgumentOutOfRangeException(nameof(notifyFilters), notifyFilters, "Select at least one defined kind of change.");

    /// <summary>
    /// Sets the size of the change buffer. Windows collects the changes in it while the previous ones are handed over. The largest size, which
    /// new options have, loses the fewest changes. A smaller one saves memory of the system that cannot be swapped out.
    /// </summary>
    /// <param name="bytes">The size, from 4,096 to 65,536 bytes.</param>
    /// <returns>The changed copy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bytes"/> is outside of the range.</exception>
    public FileSystemMonitorOptions WithBufferSize(int bytes) => bytes is >= MinimumBufferSize and <= MaximumBufferSize
        ? new(this) { BufferSize = bytes }
        : throw new ArgumentOutOfRangeException(nameof(bytes), bytes, "The buffer must have 4,096 to 65,536 bytes.");

    /// <summary>Sets the delay between two attempts to watch a folder that became unavailable.</summary>
    /// <param name="interval">The delay.</param>
    /// <returns>The changed copy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    public FileSystemMonitorOptions WithRetryInterval(TimeSpan interval)
    {
        SystemPolling.ValidateInterval(interval);
        return new(this) { RetryInterval = interval };
    }
}
