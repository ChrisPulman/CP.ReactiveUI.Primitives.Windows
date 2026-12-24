// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>
/// Finds the files that no program writes anymore. A change plans a check after a quiet period. One timer runs all checks one after the
/// other and also lists folders, so the source of the changes never waits.
/// </summary>
internal sealed class ReadyFileSession : IObserver<FileSystemChange>, IDisposable
{
    /// <summary>The longest time between two checks of a file that a program still writes, in milliseconds.</summary>
    private const double MaximumRetryMilliseconds = 30_000;

    /// <summary>The factor between two of these times.</summary>
    private const double RetryFactor = 2;

    /// <summary>Synchronizes the state. It is never held while a file is read or the observer is called.</summary>
    private readonly Lock _gate = new();

    /// <summary>The folder and the rules.</summary>
    private readonly ReadyFileRequest _request;

    /// <summary>Reads files and folders.</summary>
    private readonly IFileProbe _probe;

    /// <summary>Provides the time.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>The start of the time that the plans use.</summary>
    private readonly long _started;

    /// <summary>Receives the paths one at a time.</summary>
    private readonly IObserver<string> _observer;

    /// <summary>Selects the files.</summary>
    private readonly NameFilter _filter;

    /// <summary>The files that wait for a check.</summary>
    private readonly PendingFiles _files = new();

    /// <summary>The folders to list. A new path is in it too, because it can be a folder that moved here with its files.</summary>
    private readonly Queue<string> _folders = new();

    /// <summary>The versions that were reported, or that were there before the subscription and are not wanted.</summary>
    private readonly Dictionary<string, FileStamp> _known = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Runs the next check. It is set for one run at a time.</summary>
    private readonly ITimer _timer;

    /// <summary>The subscription to the changes.</summary>
    private readonly AssignmentSlot _subscription = new();

    /// <summary>Whether a thread runs the checks.</summary>
    private bool _isWorking;

    /// <summary>Whether the session has ended.</summary>
    private bool _hasEnded;

    /// <summary>Initializes a new instance of the <see cref="ReadyFileSession"/> class.</summary>
    /// <param name="request">The folder and the rules.</param>
    /// <param name="probe">Reads files and folders.</param>
    /// <param name="timeProvider">Provides the time and the timer.</param>
    /// <param name="observer">Receives the paths.</param>
    internal ReadyFileSession(ReadyFileRequest request, IFileProbe probe, TimeProvider timeProvider, IObserver<string> observer)
    {
        _request = request;
        _probe = probe;
        _timeProvider = timeProvider;
        _started = timeProvider.GetTimestamp();
        _observer = observer;
        _filter = new(request.Options.Filters);
        _timer = timeProvider.CreateTimer(static state => ((ReadyFileSession)state!).Work(), this, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Gets the current time of the plans.</summary>
    private TimeSpan Now => _timeProvider.GetElapsedTime(_started);

    /// <inheritdoc />
    public void OnNext(FileSystemChange value)
    {
        lock (_gate)
        {
            if (_hasEnded)
            {
                return;
            }

            Record(value);
            SetTimer();
        }
    }

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        if (TryEnd())
        {
            _observer.OnError(error);
        }
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        if (TryEnd())
        {
            _observer.OnCompleted();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _ = TryEnd();

    /// <summary>Gets the time until the next check of a file that a program still writes.</summary>
    /// <param name="quietPeriod">The first time.</param>
    /// <param name="attempts">The number of checks before this one.</param>
    /// <returns>The time, which doubles with each check up to 30 seconds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static TimeSpan GetRetryDelay(TimeSpan quietPeriod, int attempts) =>
        TimeSpan.FromMilliseconds(Math.Min(MaximumRetryMilliseconds, quietPeriod.TotalMilliseconds * Math.Pow(RetryFactor, attempts)));

    /// <summary>Subscribes to the changes and plans the first look at the folder, so that nothing is lost between both.</summary>
    /// <param name="changes">The changes of every name in the folder.</param>
    internal void Start(IObservable<FileSystemChange> changes)
    {
        if (_request.ExistingFiles == ExistingFiles.Ignore)
        {
            // Files that change after this moment differ from what is remembered here, so the first look at the folder finds them.
            foreach (var (path, stamp) in EnumerateFiles(_request.Options.Directory))
            {
                _known[path] = stamp;
            }
        }

        _subscription.Create(changes.Subscribe(this));
        OnNext(new() { Kind = FileSystemChangeKind.Rescan, FullPath = _request.Options.Directory });
    }

    /// <summary>Lists the waiting folders and checks the files that are due. Only one thread does this at a time.</summary>
    internal void Work()
    {
        lock (_gate)
        {
            if (_isWorking)
            {
                return;
            }

            _isWorking = true;
        }

        try
        {
            while (TryTakeWork(out var folder, out var file))
            {
                if (folder is not null)
                {
                    List(folder);
                }
                else
                {
                    Check(file!);
                }
            }
        }
        catch (Exception exception)
        {
            OnError(exception);
        }
    }

    /// <summary>Lists the files that match the filters.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The files.</returns>
    private IEnumerable<(string Path, FileStamp Stamp)> EnumerateFiles(string folder)
    {
        foreach (var file in _probe.EnumerateFiles(folder, _request.Options.IncludesSubdirectories))
        {
            if (_filter.IsMatch(file.Path))
            {
                yield return file;
            }
        }
    }

    /// <summary>Records a change. The caller holds the gate.</summary>
    /// <param name="change">The change.</param>
    private void Record(FileSystemChange change)
    {
        switch (change.Kind)
        {
            case FileSystemChangeKind.Created:
            {
                PlanNew(change.FullPath);
                break;
            }

            case FileSystemChangeKind.Changed:
            {
                Plan(change.FullPath);
                break;
            }

            case FileSystemChangeKind.Renamed:
            {
                Forget(change.PreviousFullPath!);
                PlanNew(change.FullPath);
                break;
            }

            case FileSystemChangeKind.Deleted:
            {
                Forget(change.FullPath);
                break;
            }

            case FileSystemChangeKind.Rescan:
            {
                _folders.Enqueue(change.FullPath);
                break;
            }

            default:
            {
                // The folder is unavailable. A rescan follows when it is back.
                break;
            }
        }
    }

    /// <summary>Plans the check of a file after the quiet period. The caller holds the gate.</summary>
    /// <param name="path">The path.</param>
    private void Plan(string path)
    {
        if (_filter.IsMatch(path))
        {
            _files.Plan(path, Now + _request.QuietPeriod, 0);
        }
    }

    /// <summary>Plans the check of a new path, which can be a folder. The caller holds the gate.</summary>
    /// <param name="path">The path.</param>
    private void PlanNew(string path)
    {
        Plan(path);
        if (_request.Options.IncludesSubdirectories)
        {
            _folders.Enqueue(path);
        }
    }

    /// <summary>Forgets a path that no longer exists. The caller holds the gate.</summary>
    /// <param name="path">The path of a file, or of a folder whose files Windows does not report one by one.</param>
    private void Forget(string path)
    {
        var isFile = _files.Remove(path);
        isFile |= _known.Remove(path);
        if (isFile || !_request.Options.IncludesSubdirectories)
        {
            return;
        }

        var prefix = $"{path}\\";
        List<string> children = [];
        foreach (var known in _known.Keys)
        {
            if (known.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                children.Add(known);
            }
        }

        foreach (var child in children)
        {
            _ = _known.Remove(child);
        }
    }

    /// <summary>Sets the timer for the next work, unless a thread works, which sets it at its end. The caller holds the gate.</summary>
    private void SetTimer()
    {
        if (_isWorking)
        {
            return;
        }

        var delay = Timeout.InfiniteTimeSpan;
        if (_folders.Count != 0)
        {
            delay = TimeSpan.Zero;
        }
        else if (_files.Next is { } next)
        {
            delay = TimeSpan.FromTicks(Math.Max(0, (next.Due - Now).Ticks));
        }

        _ = _timer.Change(delay, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Takes the next folder or the next file that is due. Without work it sets the timer.</summary>
    /// <param name="folder">Receives the folder, or null for a file.</param>
    /// <param name="file">Receives the file, or null for a folder. Its plan stays until the check is complete.</param>
    /// <returns><see langword="false"/> without work.</returns>
    private bool TryTakeWork(out string? folder, out PendingFile? file)
    {
        folder = null;
        file = null;
        lock (_gate)
        {
            if (_hasEnded)
            {
                return false;
            }

            if (_folders.Count != 0)
            {
                folder = _folders.Dequeue();
                return true;
            }

            file = _files.Next;
            if (file is not null && file.Due <= Now)
            {
                return true;
            }

            _isWorking = false;
            SetTimer();
            return false;
        }
    }

    /// <summary>Plans the check of all files in a folder that differ from what was reported.</summary>
    /// <param name="folder">The folder.</param>
    private void List(string folder)
    {
        // Links can form a circle, and Windows does not report the changes behind one. Only the watched folder itself can be a link.
        if (folder != _request.Options.Directory && _probe.IsLink(folder))
        {
            return;
        }

        foreach (var (path, stamp) in EnumerateFiles(folder))
        {
            lock (_gate)
            {
                if (!IsKnown(path, stamp))
                {
                    Plan(path);
                }
            }
        }
    }

    /// <summary>Checks a file and reports it when it is ready and new.</summary>
    /// <param name="file">The file.</param>
    private void Check(PendingFile file)
    {
        var status = _probe.Probe(file.Path, out var stamp);
        lock (_gate)
        {
            // The file changed during the check, so a newer plan is there, or it was deleted.
            if (!_files.Complete(file))
            {
                return;
            }

            if (status == FileProbeStatus.Busy)
            {
                _files.Plan(file.Path, Now + GetRetryDelay(_request.QuietPeriod, file.Attempts), file.Attempts + 1);
                return;
            }

            if (status == FileProbeStatus.Missing || IsKnown(file.Path, stamp))
            {
                return;
            }

            _known[file.Path] = stamp;
        }

        _observer.OnNext(file.Path);
    }

    /// <summary>Decides whether a version of a file was already reported. The caller holds the gate.</summary>
    /// <param name="path">The path.</param>
    /// <param name="stamp">The version.</param>
    /// <returns><see langword="true"/> when the file must not be reported.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsKnown(string path, FileStamp stamp) => _known.TryGetValue(path, out var known) && known == stamp;

    /// <summary>Ends the session once.</summary>
    /// <returns><see langword="true"/> when this call ended it.</returns>
    private bool TryEnd()
    {
        lock (_gate)
        {
            if (_hasEnded)
            {
                return false;
            }

            _hasEnded = true;
        }

        _timer.Dispose();
        _subscription.Dispose();
        return true;
    }
}
