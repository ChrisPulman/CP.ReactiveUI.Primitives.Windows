// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Globalization;
using Windows.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Writes a dump of this process when an unhandled exception ends it, and deletes the oldest dumps of this program.</summary>
internal sealed class UnhandledExceptionDump : IDisposable
{
    /// <summary>The time in a file name, which sorts the files by their age.</summary>
    private const string TimeFormat = "yyyyMMdd-HHmmss";

    /// <summary>The end of a file name.</summary>
    private const string FileExtension = ".dmp";

    /// <summary>The logger for dumps that failed.</summary>
    private static readonly HostLogger Log = new(typeof(CrashDump));

    /// <summary>The directory of the dumps.</summary>
    private readonly DirectoryInfo _directory;

    /// <summary>The native flags for the content.</summary>
    private readonly uint _flags;

    /// <summary>The number of dumps to keep.</summary>
    private readonly int _maximumFileCount;

    /// <summary>The clock for the file names.</summary>
    private readonly TimeProvider _time;

    /// <summary>The longest time to wait for a dump.</summary>
    private readonly TimeSpan _timeLimit;

    /// <summary>The name of this process.</summary>
    private readonly string _processName;

    /// <summary>Initializes a new instance of the <see cref="UnhandledExceptionDump" /> class and waits for an unhandled exception.</summary>
    /// <param name="directory">The directory of the dumps.</param>
    /// <param name="flags">The native flags for the content.</param>
    /// <param name="maximumFileCount">The number of dumps to keep.</param>
    /// <param name="time">The clock for the file names.</param>
    /// <param name="timeLimit">The longest time to wait for a dump.</param>
    internal UnhandledExceptionDump(DirectoryInfo directory, uint flags, int maximumFileCount, TimeProvider time, TimeSpan timeLimit)
    {
        _directory = directory;
        _flags = flags;
        _maximumFileCount = maximumFileCount;
        _time = time;
        _timeLimit = timeLimit;
        using var process = Process.GetCurrentProcess();
        _processName = process.ProcessName;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    /// <summary>Stops waiting for an unhandled exception.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;

    /// <summary>Reads the native form of the current exception.</summary>
    /// <param name="read">Reads it from the runtime.</param>
    /// <returns>The address, or zero when the runtime does not offer it.</returns>
    internal static long ReadExceptionAddress(Func<IntPtr> read)
    {
        try
        {
            return read().ToInt64();
        }
        catch (PlatformNotSupportedException)
        {
            // Native AOT does not offer it. The dump still has the thread with the exception.
            return 0;
        }
    }

    /// <summary>Writes the dump. The end of the process follows, so an error is only logged.</summary>
    /// <param name="sender">The application domain.</param>
    /// <param name="arguments">The exception.</param>
    internal void OnUnhandledException(object sender, UnhandledExceptionEventArgs arguments)
    {
        try
        {
            var processId = Kernel32Api.GetCurrentProcessId();
            var time = _time.GetUtcNow().ToString(TimeFormat, CultureInfo.InvariantCulture);
            var path = Path.Combine(_directory.FullName, $"{_processName}-{time}-{processId.ToString(CultureInfo.InvariantCulture)}{FileExtension}");

            // The native exception belongs to this thread, so it is read before the thread for the dump starts.
            var request = new CrashDumpRequest(processId, path, _flags, PInvoke.GetCurrentThreadId(), ReadExceptionAddress(Marshal.GetExceptionPointers));
            CrashDump.Run(
                () =>
                {
                    DeleteOldest();
                    CrashDump.Write(request);
                },
                _timeLimit);
        }
        catch (Exception exception)
        {
            Log.CrashDumpFailed(exception);
        }
    }

    /// <summary>Deletes a dump. One that is in use stays, and the new dump is still written.</summary>
    /// <param name="dump">The dump.</param>
    private static void Delete(FileInfo dump)
    {
        try
        {
            dump.Delete();
        }
        catch (Exception exception)
        {
            Log.CrashDumpFailed(exception);
        }
    }

    /// <summary>Deletes the oldest dumps of this program, so that there is space for a new one. The names have the time, so they sort by age.</summary>
    private void DeleteOldest()
    {
        _directory.Create();
        var dumps = Array.FindAll(_directory.GetFiles($"{_processName}-*"), file => IsDump(file.Name));
        Array.Sort(dumps, static (left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        for (var index = 0; index <= dumps.Length - _maximumFileCount; index++)
        {
            Delete(dumps[index]);
        }
    }

    /// <summary>
    /// Checks that a file has a name that this class gives to its dumps. A search pattern is not enough: on .NET Framework,
    /// <c>*.dmp</c> also finds a file that the user renamed to <c>.dmp_old</c>.
    /// </summary>
    /// <param name="name">The name of a file that starts with the name of this process and a hyphen.</param>
    /// <returns><see langword="true" /> for a dump of this program.</returns>
    private bool IsDump(string name)
    {
        var start = _processName.Length + 1;
        var end = start + TimeFormat.Length;
        return name.EndsWith(FileExtension, StringComparison.OrdinalIgnoreCase)
            && name.Length > end
            && name[end] == '-'
            && DateTime.TryParseExact(name.Substring(start, TimeFormat.Length), TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }
}
