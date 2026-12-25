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
/// Watches one folder and hands the changes to an observer. The watcher only puts changes into a queue, so that a slow observer does not
/// cause an overflow. When the folder becomes unavailable, the session waits for it.
/// </summary>
internal sealed class FileSystemMonitorSession : IDirectoryWatcherSink, IDisposable
{
    /// <summary>The largest number of changes that wait for the observer.</summary>
    internal const int MaximumQueueLength = 65_536;

    /// <summary>The logger for the reason of a failure.</summary>
    private static readonly HostLogger Log = new(typeof(FileSystemMonitor));

    /// <summary>Synchronizes the state. It is never held while the observer or the watcher is called.</summary>
    private readonly Lock _gate = new();

    /// <summary>The folder and the filters.</summary>
    private readonly FileSystemMonitorOptions _options;

    /// <summary>Creates a watcher that reports to this session.</summary>
    private readonly Func<FileSystemMonitorOptions, IDirectoryWatcherSink, IDirectoryWatcher> _createWatcher;

    /// <summary>Receives the changes one at a time.</summary>
    private readonly IObserver<FileSystemChange> _observer;

    /// <summary>Selects the names to report.</summary>
    private readonly NameFilter _filter;

    /// <summary>The path of the folder with a separator at the end.</summary>
    private readonly string _prefix;

    /// <summary>The changes that wait for the observer.</summary>
    private readonly Queue<FileSystemChange> _queue = new();

    /// <summary>Starts the next attempt to watch an unavailable folder.</summary>
    private readonly ITimer _retryTimer;

    /// <summary>The active watcher, or null while the folder is unavailable and after the end.</summary>
    private IDirectoryWatcher? _watcher;

    /// <summary>Whether the folder was watched before. Without a success the session does not wait for the folder.</summary>
    private bool _wasWatched;

    /// <summary>The failure that the first watcher reported while it started, or null.</summary>
    private Exception? _startFailure;

    /// <summary>Whether the observer already knows that the folder is unavailable. A new attempt can fail like the previous one.</summary>
    private bool _isUnavailable;

    /// <summary>Whether a thread pool thread delivers the queue.</summary>
    private bool _isDelivering;

    /// <summary>Whether the session has ended.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="FileSystemMonitorSession"/> class.</summary>
    /// <param name="options">The folder and the filters.</param>
    /// <param name="createWatcher">Creates a watcher that reports to this session.</param>
    /// <param name="timeProvider">Provides the timer for the next attempt.</param>
    /// <param name="observer">Receives the changes.</param>
    internal FileSystemMonitorSession(
        FileSystemMonitorOptions options,
        Func<FileSystemMonitorOptions, IDirectoryWatcherSink, IDirectoryWatcher> createWatcher,
        TimeProvider timeProvider,
        IObserver<FileSystemChange> observer)
    {
        _options = options;
        _createWatcher = createWatcher;
        _observer = observer;
        _filter = new(options.Filters);
        _prefix = $"{options.Directory.TrimEnd('\\')}\\";
        _retryTimer = timeProvider.CreateTimer(
            static state => ((FileSystemMonitorSession)state!).Retry(),
            this,
            Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        IDirectoryWatcher? watcher;
        lock (_gate)
        {
            _isDisposed = true;
            _queue.Clear();
            watcher = _watcher;
            _watcher = null;
        }

        _retryTimer.Dispose();
        watcher?.Dispose();
    }

    /// <inheritdoc />
    public void OnChanged(FileSystemChangeKind kind, string? name)
    {
        if (_filter.IsMatch(name))
        {
            Publish(new() { Kind = kind, FullPath = _prefix + name });
        }
    }

    /// <inheritdoc />
    public void OnRenamed(string? previousName, string? name)
    {
        if (!_filter.IsMatch(name))
        {
            OnChanged(FileSystemChangeKind.Deleted, previousName);
            return;
        }

        Publish(_filter.IsMatch(previousName)
            ? new() { Kind = FileSystemChangeKind.Renamed, FullPath = _prefix + name, PreviousFullPath = _prefix + previousName }
            : new() { Kind = FileSystemChangeKind.Created, FullPath = _prefix + name });
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnOverflow() => PublishFolder(FileSystemChangeKind.Rescan);

    /// <inheritdoc />
    public void OnFailed(Exception error)
    {
        IDirectoryWatcher watcher;
        bool isKnown;
        lock (_gate)
        {
            if (_watcher is null)
            {
                return;
            }

            watcher = _watcher;
            _watcher = null;
            if (!_wasWatched)
            {
                // The thread that starts the watcher ends the stream.
                _startFailure = error;
                return;
            }

            isKnown = _isUnavailable;
            _isUnavailable = true;
        }

        // The open watcher would keep a deleted folder alive, so that nobody can create it again.
        watcher.Dispose();
        if (!isKnown)
        {
            Log.FolderUnavailable(error, _options.Directory);
            PublishFolder(FileSystemChangeKind.Unavailable);
        }

        ScheduleRetry();
    }

    /// <summary>Starts to watch. A folder that cannot be watched at the start is a wrong setting, so it ends the stream.</summary>
    internal void Start()
    {
        Exception? failure;
        try
        {
            failure = Watch() ? null : _startFailure;
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        if (failure is null)
        {
            return;
        }

        Dispose();
        _observer.OnError(failure);
    }

    /// <summary>Watches the folder with a new watcher.</summary>
    /// <returns><see langword="true"/> when the watcher runs, or <see langword="false"/> when it failed or the session ended meanwhile.</returns>
    private bool Watch()
    {
        var watcher = _createWatcher(_options, this);
        var isActive = false;
        lock (_gate)
        {
            // The watcher can fail while it starts, so it must be known before.
            _watcher = _isDisposed ? null : watcher;
        }

        try
        {
            watcher.Start();
            lock (_gate)
            {
                isActive = ReferenceEquals(_watcher, watcher);
                _wasWatched |= isActive;
                _isUnavailable &= !isActive;
            }
        }
        finally
        {
            if (!isActive)
            {
                watcher.Dispose();
            }
        }

        return isActive;
    }

    /// <summary>Tries to watch the folder again. After a success the observer must read the folder, because nobody watched it meanwhile.</summary>
    private void Retry()
    {
        try
        {
            if (Watch())
            {
                PublishFolder(FileSystemChangeKind.Rescan);
            }
        }
        catch (Exception)
        {
            // The first failure is in the log. The folder is still unavailable.
            ScheduleRetry();
        }
    }

    /// <summary>Plans the next attempt.</summary>
    private void ScheduleRetry()
    {
        lock (_gate)
        {
            if (!_isDisposed)
            {
                _ = _retryTimer.Change(_options.RetryInterval, Timeout.InfiniteTimeSpan);
            }
        }
    }

    /// <summary>Queues a change of the watched folder itself.</summary>
    /// <param name="kind">What happened.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void PublishFolder(FileSystemChangeKind kind) => Publish(new() { Kind = kind, FullPath = _options.Directory });

    /// <summary>Queues a change and starts the delivery.</summary>
    /// <param name="change">The change.</param>
    private void Publish(FileSystemChange change)
    {
        lock (_gate)
        {
            if (_isDisposed)
            {
                return;
            }

            if (_queue.Count == MaximumQueueLength)
            {
                // The observer is much too slow. Reading the folder again tells it more than the old changes.
                _queue.Clear();
                _queue.Enqueue(new() { Kind = FileSystemChangeKind.Rescan, FullPath = _options.Directory });
            }

            _queue.Enqueue(change);
            if (_isDelivering)
            {
                return;
            }

            _isDelivering = true;
        }

        _ = ThreadPool.UnsafeQueueUserWorkItem(static state => ((FileSystemMonitorSession)state!).Deliver(), this);
    }

    /// <summary>Delivers the queue until it is empty.</summary>
    private void Deliver()
    {
        while (Take() is { } change)
        {
            _observer.OnNext(change);
        }
    }

    /// <summary>Takes the oldest change.</summary>
    /// <returns>The change, or null when the queue is empty. The next change then starts a new delivery.</returns>
    private FileSystemChange? Take()
    {
        lock (_gate)
        {
            _isDelivering = _queue.Count != 0;
            return _isDelivering ? _queue.Dequeue() : null;
        }
    }
}
