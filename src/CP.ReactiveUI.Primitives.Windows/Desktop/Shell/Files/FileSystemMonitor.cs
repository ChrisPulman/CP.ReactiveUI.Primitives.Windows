// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Observes changes in folders and reports files that other programs have finished writing.</summary>
/// <remarks>
/// The streams need no window and no message loop, and they also work in a service. Values arrive one at a time, in order, on thread pool
/// threads. The first observer of a returned stream starts one watcher, and the last one stops it. An observer that joins later gets only the
/// values from then on. Each call returns a stream with its own watcher. When a watched folder itself is renamed, Windows goes on watching
/// it, and the paths of the changes keep the old name.
/// </remarks>
public static class FileSystemMonitor
{
    /// <summary>The time without a change after which a file is checked when the caller gives none.</summary>
    private static readonly TimeSpan DefaultQuietPeriod = TimeSpan.FromMilliseconds(500);

    /// <summary>Observes every file and folder directly in a folder.</summary>
    /// <param name="directory">The folder.</param>
    /// <returns>The changes from now on, as <see cref="ObserveChanges(FileSystemMonitorOptions)"/> describes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or consists only of white space.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<FileSystemChange> ObserveChanges(string directory) => ObserveChanges(new FileSystemMonitorOptions(directory));

    /// <summary>Observes the names in a folder that match one pattern, such as <c>*.json</c>.</summary>
    /// <param name="directory">The folder.</param>
    /// <param name="filter">The pattern, as <see cref="FileSystemMonitorOptions.WithFilters"/> describes.</param>
    /// <returns>The changes from now on, as <see cref="ObserveChanges(FileSystemMonitorOptions)"/> describes.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty or consists only of white space, or <paramref name="filter"/> contains a folder.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<FileSystemChange> ObserveChanges(string directory, string filter) =>
        ObserveChanges(new FileSystemMonitorOptions(directory).WithFilters(filter));

    /// <summary>Observes a folder with the given options.</summary>
    /// <param name="options">The folder, the filters and the settings of the watcher.</param>
    /// <returns>
    /// The changes from now on, without an initial value. The stream never completes. A folder that does not exist or cannot be opened at the
    /// start ends it with an <see cref="IOException"/>, for example a <see cref="DirectoryNotFoundException"/>, and a drive that does not
    /// report changes ends it with a <see cref="NativeWin32Exception"/>. When the folder is deleted or its computer disconnects later, the
    /// stream reports <see cref="FileSystemChangeKind.Unavailable"/>, tries again after each
    /// <see cref="FileSystemMonitorOptions.RetryInterval"/>, and reports <see cref="FileSystemChangeKind.Rescan"/> when it watches again. When
    /// too many changes arrive at once, some are lost and the stream reports <see cref="FileSystemChangeKind.Rescan"/> too.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// Windows can report one save of a file as several changes. When a folder with files moves into the watched folder, Windows reports only
    /// the folder.
    /// </remarks>
    public static IObservable<FileSystemChange> ObserveChanges(FileSystemMonitorOptions options)
    {
        Throw.IfNull(options, nameof(options));
        return ObserveChanges(options, CreateWatcher, TimeProvider.System);
    }

    /// <summary>Observes the files that match a pattern and that no program is writing anymore. Existing files are included.</summary>
    /// <param name="directory">The folder.</param>
    /// <param name="filter">The pattern, as <see cref="FileSystemMonitorOptions.WithFilters"/> describes.</param>
    /// <returns>
    /// The full paths of files that did not change for half a second, as <see cref="ObserveReadyFiles(FileSystemMonitorOptions, TimeSpan, ExistingFiles)"/>
    /// describes.
    /// </returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty or consists only of white space, or <paramref name="filter"/> contains a folder.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<string> ObserveReadyFiles(string directory, string filter) =>
        ObserveReadyFiles(new FileSystemMonitorOptions(directory).WithFilters(filter), DefaultQuietPeriod, ExistingFiles.Include);

    /// <summary>Observes the files that did not change for a quiet period and that no program is writing anymore.</summary>
    /// <param name="options">The folder, the filters and the settings of the watcher.</param>
    /// <param name="quietPeriod">
    /// The time without a change before a file is checked. A file that a program still has open for writing is checked again after the same
    /// time, and then after two, four and more times of it, but at least every 30 seconds.
    /// </param>
    /// <param name="existingFiles">Whether the files that are already in the folder are reported.</param>
    /// <returns>
    /// The full paths. A file is reported again after it was written again, renamed, or deleted and created again. The stream never completes,
    /// and it ends with the same errors as <see cref="ObserveChanges(FileSystemMonitorOptions)"/>. It reads the folder again when changes
    /// were lost and when a folder moves into the watched one.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="quietPeriod"/> is shorter than one millisecond or too long for a Windows timer, or <paramref name="existingFiles"/> is not a
    /// defined value.
    /// </exception>
    /// <remarks>
    /// To check a file the stream opens it for a moment, and other programs cannot write to it during this time. Another program can open the
    /// file between the report and your code, so be ready for an <see cref="IOException"/> when you open it. Empty files are reported like
    /// others. A file that you may not read is never reported. The stream remembers the size and the time of every reported file until the
    /// file is deleted. With <see cref="ExistingFiles.Ignore"/> the subscription first lists the folder on the calling thread. In subfolders,
    /// links to other folders are left out. The stream always asks Windows for the names, the last write and the size, also when
    /// <see cref="FileSystemMonitorOptions.NotifyFilters"/> does not contain them.
    /// </remarks>
    public static IObservable<string> ObserveReadyFiles(FileSystemMonitorOptions options, TimeSpan quietPeriod, ExistingFiles existingFiles)
    {
        Throw.IfNull(options, nameof(options));
        SystemPolling.ValidateInterval(quietPeriod);
        if (existingFiles is not (ExistingFiles.Include or ExistingFiles.Ignore))
        {
            throw new ArgumentOutOfRangeException(nameof(existingFiles), existingFiles, "The value is not defined.");
        }

        // The filters select files. The changes must contain every name, because a folder with matching files can have any name.
        var changes = options.WithFilters().WithNotifyFilters(options.NotifyFilters | FileSystemMonitorOptions.DefaultNotifyFilters);
        return ObserveReadyFiles(new(options, quietPeriod, existingFiles), ObserveChanges(changes), new FileProbe(), TimeProvider.System);
    }

    /// <summary>Observes a folder with replaceable parts.</summary>
    /// <param name="options">The folder, the filters and the settings of the watcher.</param>
    /// <param name="createWatcher">Creates a watcher that reports to the given sink.</param>
    /// <param name="timeProvider">Provides the timers.</param>
    /// <returns>The shared changes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<FileSystemChange> ObserveChanges(
        FileSystemMonitorOptions options,
        Func<FileSystemMonitorOptions, IDirectoryWatcherSink, IDirectoryWatcher> createWatcher,
        TimeProvider timeProvider) => new RestartableShare<FileSystemChange>(ReactiveSignal.Create<FileSystemChange>(observer =>
        {
            var session = new FileSystemMonitorSession(options, createWatcher, timeProvider, observer);
            session.Start();
            return session;
        }));

    /// <summary>Observes complete files with replaceable parts.</summary>
    /// <param name="request">The folder, the filters and the rules.</param>
    /// <param name="changes">The changes of every name in the folder.</param>
    /// <param name="probe">Reads files and folders.</param>
    /// <param name="timeProvider">Provides the time and the timers.</param>
    /// <returns>The shared paths.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<string> ObserveReadyFiles(
        ReadyFileRequest request,
        IObservable<FileSystemChange> changes,
        IFileProbe probe,
        TimeProvider timeProvider) => new RestartableShare<string>(ReactiveSignal.Create<string>(observer =>
        {
            var session = new ReadyFileSession(request, probe, timeProvider, observer);
            session.Start(changes);
            return session;
        }));

    /// <summary>Creates the watcher of this computer.</summary>
    /// <param name="options">The folder and the kinds of changes.</param>
    /// <param name="sink">Receives the changes.</param>
    /// <returns>The watcher.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static DirectoryWatcher CreateWatcher(FileSystemMonitorOptions options, IDirectoryWatcherSink sink) => new(options, sink);
}
